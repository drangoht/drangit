namespace Drangit.Web.Repositories;

/// <summary>Pages du site qu'une commande peut demander.</summary>
public enum SitePage
{
    /// <summary>La liste des dépôts.</summary>
    Home,

    /// <summary>La page de présentation du site.</summary>
    About,
}

/// <summary>
/// Ce qu'une ligne saisie dans le prompt demande au site.
/// </summary>
/// <remarks>
/// <para>
/// Chaque commande aboutit à une page que le visiteur aurait pu atteindre en cliquant (ADR
/// 0008) : filtrer la liste, ouvrir une fiche, changer de page ou de dossier. Ce qui n'est pas
/// une commande est introuvable, comme dans bash (ADR 0013) — et la ligne reste disponible
/// pour suggérer la recherche qu'elle aurait été.
/// </para>
/// <para>
/// Le type ne connaît aucune adresse. Le préfixe de langue vit dans le chemin (ADR 0006) et
/// c'est la page qui compose le lien ; ici, on ne dit que l'intention.
/// </para>
/// </remarks>
public abstract record RepositoryCommand
{
    private RepositoryCommand()
    {
    }

    /// <summary>Filtrer la liste des dépôts.</summary>
    public sealed record Filter(RepositoryFilter Value) : RepositoryCommand
    {
        /// <summary>Ce que les tubes font de la liste filtrée (ADR-0017).</summary>
        public ListingPipe Pipe { get; init; } = ListingPipe.None;
    }

    /// <summary>Ouvrir la fiche d'un dépôt désigné sans ambiguïté.</summary>
    public sealed record Open(RepositorySlug Slug) : RepositoryCommand;

    /// <summary>Aller sur une page du site.</summary>
    public sealed record GoToPage(SitePage Page) : RepositoryCommand;

    /// <summary>Entrer dans le dossier virtuel d'un dépôt, ou le lister quand on y est (ADR-0012).</summary>
    public sealed record ChangeDirectory(RepositorySlug Slug) : RepositoryCommand;

    /// <summary>Une ligne dont le premier mot n'est pas une commande (ADR-0013).</summary>
    /// <param name="Command">Le mot introuvable, tel que bash le cite.</param>
    /// <param name="Line">La ligne entière, telle qu'une recherche la reprendrait.</param>
    public sealed record NotFound(string Command, string Line) : RepositoryCommand;

    /// <summary>
    /// Un « cd » vers un nom qui ne désigne aucun dépôt, inconnu ou ambigu (ADR-0016).
    /// </summary>
    /// <param name="Target">La cible telle que tapée, telle que bash la cite.</param>
    public sealed record NoSuchDirectory(string Target) : RepositoryCommand
    {
        /// <summary>Le nom cherché, sans le « ../ » qui mène chez un voisin.</summary>
        public string Name => NameOf(Target);
    }

    /// <summary>
    /// Un étage de tube connu, mais sous une forme que la liste ne sait pas rendre (ADR-0017).
    /// </summary>
    /// <param name="Stage">L'étage tel que tapé.</param>
    public sealed record UnsupportedPipe(string Stage) : RepositoryCommand;

    /// <summary>
    /// Un « man » dont la page n'existe pas, ou qui n'en demande aucune quand
    /// <paramref name="Topic"/> est vide. Les pages qui existent sont des sorties de l'accueil,
    /// résolues avant le parseur : ce qui arrive ici est ce qu'elles n'ont pas couvert.
    /// </summary>
    /// <param name="Topic">La page demandée, ou rien.</param>
    public sealed record MissingManual(string? Topic) : RepositoryCommand;

    /// <summary>
    /// Lit une ligne saisie depuis <c>~/repos</c> et en déduit ce qu'elle demande.
    /// </summary>
    /// <param name="line">Ligne telle que saisie, drapeaux compris.</param>
    /// <param name="catalogue">
    /// Dépôts connus, nécessaires pour résoudre le nom donné à <c>open</c> ou à <c>cd</c>.
    /// </param>
    public static RepositoryCommand Parse(string? line, IReadOnlyList<Repository> catalogue) =>
        Parse(line, catalogue, workingDirectory: null);

    /// <summary>
    /// Lit une ligne saisie depuis un dossier, et en déduit ce qu'elle demande.
    /// </summary>
    /// <param name="line">Ligne telle que saisie, drapeaux compris.</param>
    /// <param name="catalogue">Dépôts connus.</param>
    /// <param name="workingDirectory">
    /// Le dépôt dont on est dans le dossier, ou rien quand on est dans <c>~/repos</c>. Il
    /// change le sens de <c>ls</c> sans critère, de <c>cd .</c> et d'<c>open</c> sans cible.
    /// </param>
    public static RepositoryCommand Parse(string? line, IReadOnlyList<Repository> catalogue, RepositorySlug? workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(catalogue);

        var stages = SplitPipeline(line);
        var command = ParseSimple(stages[0], catalogue, workingDirectory);

        // Seule la liste des dépôts se passe à un tube (ADR-0017) ; une introuvable le reste.
        return stages.Count > 1 && command is Filter filter
            ? Piped(filter, stages.Skip(1), line ?? string.Empty)
            : command;
    }

    private static RepositoryCommand ParseSimple(string line, IReadOnlyList<Repository> catalogue, RepositorySlug? workingDirectory)
    {
        var tokens = Tokenize(line);

        if (tokens.Count == 0)
        {
            return new Filter(RepositoryFilter.Empty);
        }

        var verb = tokens[0];
        var arguments = tokens.Skip(1).ToList();

        return verb.ToLowerInvariant() switch
        {
            // « repos » et « ls » sont le verbe par défaut : les drapeaux qui suivent sont
            // les mêmes que sans eux.
            "repos" or "ls" or "ll" or "dir" => List(ToFilter(arguments), workingDirectory),
            "find" or "search" => new Filter(new RepositoryFilter { SearchTerm = Join(arguments) }),
            "open" or "xdg-open" or "cat" or "less" or "more" => OpenTarget(arguments, catalogue, workingDirectory),
            "cd" => ChangeDirectoryTo(Join(arguments), catalogue, workingDirectory),
            "clear" => new GoToPage(SitePage.Home),
            "man" => new MissingManual(arguments.Count > 0 ? Join(arguments) : null),
            _ => new NotFound(verb, Join(tokens)),
        };
    }

    /// <summary>
    /// Ajoute les étages à la liste : un terme pour grep, un ordre, une coupe, un compte.
    /// </summary>
    /// <remarks>
    /// L'ordre des étages est ramené à grep, sort, head, wc : l'adresse ne garde pas de suite
    /// d'étages, pour un cas qu'on ne tape presque jamais (ADR-0017).
    /// </remarks>
    private static RepositoryCommand Piped(Filter filter, IEnumerable<string> stages, string line)
    {
        var criteria = filter.Value;
        var pipe = filter.Pipe;

        foreach (var stage in stages)
        {
            var tokens = Tokenize(stage);
            var text = stage.Trim();

            if (tokens.Count == 0)
            {
                return new UnsupportedPipe(text);
            }

            var arguments = tokens.Skip(1).ToList();

            switch (tokens[0].ToLowerInvariant())
            {
                case "grep" when TermOf(arguments) is { } term:
                    criteria = criteria with
                    {
                        SearchTerm = string.IsNullOrWhiteSpace(criteria.SearchTerm) ? term : criteria.SearchTerm + " " + term,
                    };
                    break;

                case "sort" when arguments is [] or ["-r"]:
                    pipe = pipe with { Order = arguments.Count == 0 ? ListingOrder.Name : ListingOrder.NameDescending };
                    break;

                case "head" when HeadOf(arguments) is { } head:
                    pipe = pipe with { Head = head };
                    break;

                case "wc" when arguments is ["-l"]:
                    pipe = pipe with { CountLines = true };
                    break;

                // Un pagineur ne change pas la liste : la page défile, le script pagine.
                case "less" or "more" when arguments is []:
                    break;

                case "grep" or "sort" or "head" or "wc":
                    return new UnsupportedPipe(text);

                default:
                    return new NotFound(tokens[0], Join(Tokenize(line)));
            }
        }

        return new Filter(criteria) { Pipe = pipe };
    }

    /// <summary>Le motif de grep, entre guillemets s'il en avait ; « -i » est implicite.</summary>
    private static string? TermOf(List<string> arguments)
    {
        var words = arguments.Where(argument => argument != "-i").ToList();

        if (words is not [var word] || word.StartsWith('-'))
        {
            return null;
        }

        return word.Contains(' ', StringComparison.Ordinal) ? "\"" + word + "\"" : word;
    }

    /// <summary>Le nombre de lignes de head : « head », « head -n N », « head -nN », « head -N ».</summary>
    private static int? HeadOf(List<string> arguments)
    {
        var count = arguments switch
        {
            [] => ListingPipe.DefaultHead.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["-n", var value] => value,
            [var flag] when flag.StartsWith("-n", StringComparison.Ordinal) => flag[2..],
            [var flag] when flag.StartsWith('-') => flag[1..],
            _ => null,
        };

        return int.TryParse(count, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var lines)
            && lines > 0
                ? lines
                : null;
    }

    /// <summary>
    /// Dans un dossier, « ls » sans critère le liste ; un critère porte sur les dépôts, et
    /// ramène donc à leur liste.
    /// </summary>
    private static RepositoryCommand List(RepositoryFilter filter, RepositorySlug? workingDirectory) =>
        workingDirectory is { } directory && !filter.IsActive
            ? new ChangeDirectory(directory)
            : new Filter(filter);

    /// <summary>
    /// Ouvre le dépôt désigné, ou cherche le terme quand il n'en désigne pas exactement un.
    /// Sans cible, ou avec « . », c'est le dossier courant qu'on ouvre.
    /// </summary>
    private static RepositoryCommand OpenTarget(
        List<string> arguments, IReadOnlyList<Repository> catalogue, RepositorySlug? workingDirectory)
    {
        var name = Join(arguments);

        if (workingDirectory is { } directory && name is "" or ".")
        {
            return new Open(directory);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return new Filter(RepositoryFilter.Empty);
        }

        return Designated(name, catalogue) is { } repository
            ? new Open(repository.Slug)
            : new Filter(new RepositoryFilter { SearchTerm = name });
    }

    private static RepositoryCommand ChangeDirectoryTo(
        string target, IReadOnlyList<Repository> catalogue, RepositorySlug? workingDirectory)
    {
        if (target == "." && workingDirectory is { } current)
        {
            return new ChangeDirectory(current);
        }

        // « ../voisin » : depuis un dossier de dépôt, le voisin est un autre dépôt.
        var name = NameOf(target);

        if (name is "" or "." or "/" or "~" or ".." or "../")
        {
            return new GoToPage(SitePage.Home);
        }

        if (IsAboutPage(name))
        {
            return new GoToPage(SitePage.About);
        }

        // Inconnu ou ambigu, le nom ne désigne aucun dossier : bash le dit (ADR-0016), et la
        // page propose la recherche que la ligne aurait été.
        return Designated(name, catalogue) is { } repository
            ? new ChangeDirectory(repository.Slug)
            : new NoSuchDirectory(target);
    }

    private static string NameOf(string target) =>
        target.StartsWith("../", StringComparison.Ordinal) ? target[3..] : target;

    /// <summary>
    /// Le dépôt qu'un nom désigne sans ambiguïté : le nom exact, ou le seul qui le contienne.
    /// </summary>
    /// <remarks>
    /// Un nom ambigu — « huffman », que deux dépôts portent — ne désigne rien, et ne produit
    /// pas d'erreur pour autant : la recherche montre les candidats, et le visiteur choisit
    /// dans la liste, ce qu'il aurait fait de toute façon.
    /// </remarks>
    private static Repository? Designated(string name, IReadOnlyList<Repository> catalogue)
    {
        var exact = catalogue.FirstOrDefault(
            repository => string.Equals(repository.Name, name, StringComparison.OrdinalIgnoreCase));

        if (exact is not null)
        {
            return exact;
        }

        var matches = catalogue
            .Where(repository => repository.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();

        return matches.Count == 1 ? matches[0] : null;
    }

    private static bool IsAboutPage(string target) =>
        target.Equals("about", StringComparison.OrdinalIgnoreCase)
        || target.Equals("a-propos", StringComparison.OrdinalIgnoreCase);

    /// <summary>Traduit une suite de jetons en critères, l'inverse de <see cref="RepositoryFilter.ToCommandLine"/>.</summary>
    private static RepositoryFilter ToFilter(List<string> tokens)
    {
        string? topic = null;
        string? language = null;
        var withDemo = false;
        var hideArchived = false;
        var terms = new List<string>();

        foreach (var token in tokens)
        {
            if (ValueOf(token, "--topic=") is { } topicValue)
            {
                topic = topicValue;
            }
            else if (ValueOf(token, "--lang=") is { } languageValue)
            {
                language = languageValue;
            }
            else if (token.Equals("--demo", StringComparison.OrdinalIgnoreCase))
            {
                withDemo = true;
            }
            else if (token.Equals("--no-archived", StringComparison.OrdinalIgnoreCase)
                || token.Equals("--active", StringComparison.OrdinalIgnoreCase))
            {
                hideArchived = true;
            }
            else if (!token.StartsWith('-'))
            {
                // Tout ce qui n'est pas un drapeau est un terme de recherche : « --list » et
                // les drapeaux inconnus sont ignorés plutôt que cherchés, sans quoi une faute
                // de frappe sur un drapeau renverrait zéro dépôt sans dire pourquoi.
                terms.Add(token);
            }
        }

        return new RepositoryFilter
        {
            Topic = topic,
            Language = language,
            SearchTerm = terms.Count > 0 ? string.Join(' ', terms) : null,
            WithDemo = withDemo,
            HideArchived = hideArchived,
        };
    }

    private static string? ValueOf(string token, string flag) =>
        token.StartsWith(flag, StringComparison.OrdinalIgnoreCase) && token.Length > flag.Length
            ? token[flag.Length..]
            : null;

    private static string Join(List<string> arguments) => string.Join(' ', arguments);

    /// <summary>
    /// Découpe la ligne en jetons, en gardant d'un seul tenant ce qui est entre guillemets.
    /// </summary>
    /// <remarks>
    /// Sans cela, <c>"game dev"</c> deviendrait deux termes combinés par ET, et la ligne
    /// affichée au-dessus de la barre de filtres ne serait plus celle qu'on peut retaper.
    /// </remarks>
    private static List<string> Tokenize(string? line)
    {
        var tokens = new List<string>();

        if (string.IsNullOrWhiteSpace(line))
        {
            return tokens;
        }

        var current = new System.Text.StringBuilder();
        var quoted = false;

        foreach (var character in line)
        {
            if (character == '"')
            {
                quoted = !quoted;
            }
            else if (char.IsWhiteSpace(character) && !quoted)
            {
                Flush(tokens, current);
            }
            else
            {
                current.Append(character);
            }
        }

        Flush(tokens, current);

        return tokens;
    }

    /// <summary>Coupe la ligne aux « | » qui ne sont pas entre guillemets.</summary>
    private static List<string> SplitPipeline(string? line)
    {
        var stages = new List<string>();
        var current = new System.Text.StringBuilder();
        var quoted = false;

        foreach (var character in line ?? string.Empty)
        {
            if (character == '"')
            {
                quoted = !quoted;
            }

            if (character == '|' && !quoted)
            {
                stages.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }

        stages.Add(current.ToString());

        return stages;
    }

    private static void Flush(List<string> tokens, System.Text.StringBuilder current)
    {
        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
            current.Clear();
        }
    }
}
