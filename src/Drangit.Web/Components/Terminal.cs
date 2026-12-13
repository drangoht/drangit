using System.Globalization;
using System.Text.RegularExpressions;
using Drangit.Web.Repositories;

namespace Drangit.Web.Components;

/// <summary>
/// Ce qu'un vrai shell Debian écrirait d'un dépôt, lu comme un dossier du compte.
/// </summary>
/// <remarks>
/// L'accueil imite une session bash sur une Debian : la liste est un <c>ls -l</c>, l'en-tête
/// un message de connexion. Les colonnes n'y sont pas décoratives — chacune traduit un état
/// du dépôt dans le vocabulaire qu'un habitué lit sans légende.
/// </remarks>
public static partial class Terminal
{
    /// <summary>Taille d'un dossier sur ext4, celle que « ls -l » affiche presque toujours.</summary>
    private const int DirectorySize = 4096;

    /// <summary>
    /// Le demi-an grégorien de GNU ls : au-delà, la date s'écrit avec l'année plutôt que l'heure.
    /// </summary>
    private static readonly TimeSpan RecentWindow = TimeSpan.FromSeconds(31_556_952 / 2);

    /// <summary>Le compte dont la session est ouverte.</summary>
    public const string User = "drangoht";

    /// <summary>Le nom de la machine : celui du site en minuscules, comme un hostname.</summary>
    public static string HostOf(string siteName)
    {
        ArgumentNullException.ThrowIfNull(siteName);

        return siteName.ToLowerInvariant();
    }

    /// <summary>Le <c>utilisateur@hôte</c> de l'invite et de la barre de titre.</summary>
    public static string UserHostOf(string siteName) => $"{User}@{HostOf(siteName)}";

    /// <summary>
    /// Un commit tel que <c>git log -1</c> l'écrit : empreinte, auteur, date, puis le message
    /// en retrait de quatre espaces (ADR-0016).
    /// </summary>
    public static string GitLogOf(Commit commit)
    {
        ArgumentNullException.ThrowIfNull(commit);

        var date = commit.Date;
        var offset = date.Offset;
        var zone = string.Create(
            CultureInfo.InvariantCulture,
            $"{(offset < TimeSpan.Zero ? '-' : '+')}{Math.Abs(offset.Hours):00}{Math.Abs(offset.Minutes):00}");
        var message = commit.Message
            .ReplaceLineEndings("\n")
            .TrimEnd('\n')
            .Split('\n')
            .Select(line => line.Length > 0 ? "    " + line : line);

        return $"commit {commit.Sha}\n"
            + $"Author: {commit.Author}\n"
            + $"Date:   {date.ToString("ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture)} {zone}\n"
            + "\n"
            + string.Join('\n', message);
    }

    /// <summary>
    /// La ligne sans son pagineur : <c>cmd | less</c> se lit comme <c>cmd</c>, <c>less
    /// FICHIER</c> comme <c>cat FICHIER</c>.
    /// </summary>
    /// <remarks>
    /// Le pagineur change la façon de lire, pas ce qu'on lit. Le serveur rend donc la sortie
    /// entière ; le script, s'il est là, la découpe en écrans (<c>pagerOf</c> dans
    /// <c>console-core.js</c>, qui réduit la ligne de la même façon).
    /// </remarks>
    public static string UnpagedOf(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var piped = PipedPager().Match(line);

        if (piped.Success && !string.IsNullOrWhiteSpace(piped.Groups[1].Value))
        {
            return piped.Groups[1].Value.Trim();
        }

        var reader = Reader().Match(line);

        return reader.Success ? "cat " + reader.Groups[2].Value.Trim() : line;
    }

    [GeneratedRegex(@"^(.*?)\s*\|\s*(less|more)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PipedPager();

    [GeneratedRegex(@"^\s*(less|more)\s+(\S.*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reader();

    /// <summary>La largeur où man aligne ses en-têtes : celle d'un terminal de 80 colonnes.</summary>
    public const int ManualWidth = 78;

    /// <summary>
    /// Une page de manuel telle que man l'affiche : l'en-tête, le corps, puis le pied.
    /// </summary>
    /// <param name="topic">La commande documentée, en section 1.</param>
    /// <param name="title">Le titre de la section, au centre de l'en-tête.</param>
    /// <param name="body">Le corps de la page, déjà mis en forme.</param>
    /// <param name="source">D'où vient la page, à gauche du pied.</param>
    public static string ManualPageOf(string topic, string title, string body, string source)
    {
        return ManualHeaderOf(topic, 1, title) + "\n\n" + body + "\n\n" + ManualFooterOf(source, 1, topic);
    }

    /// <summary>
    /// L'en-tête d'une page de manuel : la page et sa section aux deux bords, le titre au centre.
    /// </summary>
    public static string ManualHeaderOf(string topic, int section, string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var reference = ReferenceOf(topic, section);
        var gap = Math.Max(4, ManualWidth - (2 * reference.Length) - title.Length);

        return reference + new string(' ', (gap + 1) / 2) + title + new string(' ', gap / 2) + reference;
    }

    /// <summary>Le pied d'une page de manuel : sa source à gauche, la page à droite.</summary>
    public static string ManualFooterOf(string source, int section, string topic)
    {
        ArgumentNullException.ThrowIfNull(source);

        var reference = ReferenceOf(topic, section);

        return source + new string(' ', Math.Max(2, ManualWidth - source.Length - reference.Length)) + reference;
    }

    private static string ReferenceOf(string topic, int section)
    {
        ArgumentNullException.ThrowIfNull(topic);

        return string.Create(CultureInfo.InvariantCulture, $"{topic.ToUpperInvariant()}({section})");
    }

    /// <summary>Les droits d'un dépôt, tels que « ls -l » les écrit en tête de ligne.</summary>
    /// <remarks>
    /// Un dépôt avec démo est un lien — il pointe vers une autre adresse du même projet ; un
    /// dépôt archivé est un dossier en lecture seule — on n'y écrit plus.
    /// </remarks>
    public static string ModeOf(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        return repository switch
        {
            { HasDemo: true } => "lrwxrwxrwx",
            { IsArchived: true } => "dr-xr-xr-x",
            _ => "drwxr-xr-x",
        };
    }

    /// <summary>La colonne de taille : un bloc pour un dossier, la longueur de la cible pour un lien.</summary>
    public static int SizeOf(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        return repository.HomepageUrl is { } target ? target.OriginalString.Length : DirectorySize;
    }

    /// <summary>Dit si « ls » écrirait l'heure de cette date plutôt que son année.</summary>
    public static bool IsRecent(DateTimeOffset date, DateTimeOffset now) =>
        date <= now && now - date < RecentWindow;

    /// <summary>
    /// La ligne qu'écrit <c>uptime</c>, la machine tournant depuis <paramref name="since"/>.
    /// </summary>
    /// <remarks>
    /// Un seul utilisateur, une charge au repos : ce sont les seules valeurs qu'aucune donnée
    /// du site ne saurait remplir, et un serveur de pages statiques ne fait guère plus.
    /// </remarks>
    public static string UptimeOf(DateTimeOffset since, DateTimeOffset now)
    {
        var elapsed = Elapsed(since, now);
        var days = elapsed.Days > 0 ? $"{elapsed.Days} days, " : string.Empty;

        return string.Create(
            CultureInfo.InvariantCulture,
            $" {now:HH:mm:ss} up {days}{elapsed.Hours,2}:{elapsed.Minutes:00},  1 user,  load average: 0.08, 0.03, 0.01");
    }

    /// <summary>La même durée, écrite comme la ligne « Uptime » de neofetch.</summary>
    public static string DurationOf(DateTimeOffset since, DateTimeOffset now)
    {
        var elapsed = Elapsed(since, now);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{elapsed.Days} days, {elapsed.Hours} hours, {elapsed.Minutes} mins");
    }

    private static TimeSpan Elapsed(DateTimeOffset since, DateTimeOffset now) =>
        now > since ? now - since : TimeSpan.Zero;

    /// <summary>
    /// La date de la dernière connexion, au format d'asctime qu'écrit sshd : le dernier push
    /// du catalogue, ou rien si aucun dépôt n'en a.
    /// </summary>
    public static string? LastLoginOf(IEnumerable<Repository> repositories)
    {
        ArgumentNullException.ThrowIfNull(repositories);

        var last = repositories.Max(repository => repository.PushedAt);

        if (last is not { } date)
        {
            return null;
        }

        var invariant = CultureInfo.InvariantCulture;

        return string.Create(
            invariant,
            $"{date.ToString("ddd MMM", invariant)} {date.Day,2} {date.ToString("HH:mm:ss yyyy", invariant)}");
    }
}
