namespace Drangit.Web.Repositories;

/// <summary>
/// Ce que les tubes après « ls » font de la liste : la trier, la couper, la compter (ADR-0017).
/// </summary>
/// <remarks>
/// <c>grep</c> n'y figure pas : il ajoute un terme à la recherche, et vit donc dans le
/// <see cref="RepositoryFilter"/>. Ce qui reste ici ne choisit aucun dépôt, il les présente.
/// </remarks>
public sealed record ListingPipe
{
    /// <summary>Nombre de lignes que « head » garde sans « -n ».</summary>
    public const int DefaultHead = 10;

    /// <summary>Aucun tube : la liste telle que « ls » l'écrit.</summary>
    public static ListingPipe None { get; } = new();

    /// <summary>L'ordre demandé par « sort ».</summary>
    public ListingOrder Order { get; init; }

    /// <summary>Le nombre de lignes que « head » garde, ou rien.</summary>
    public int? Head { get; init; }

    /// <summary>« wc -l » : écrire le nombre de lignes au lieu de la liste.</summary>
    public bool CountLines { get; init; }

    /// <summary>Les dépôts dans l'ordre demandé ; sans « sort », dans l'ordre reçu.</summary>
    public IReadOnlyList<Repository> Sorted(IReadOnlyList<Repository> repositories)
    {
        ArgumentNullException.ThrowIfNull(repositories);

        return Order switch
        {
            ListingOrder.Name => [.. repositories.OrderBy(repository => repository.Name, StringComparer.OrdinalIgnoreCase)],
            ListingOrder.NameDescending => [.. repositories.OrderByDescending(repository => repository.Name, StringComparer.OrdinalIgnoreCase)],
            _ => repositories,
        };
    }

    /// <summary>
    /// Les étages, tels qu'on les retaperait après « ls » — dans l'ordre canonique, comme
    /// <see cref="RepositoryFilter.ToCommandLine"/> réécrit les drapeaux.
    /// </summary>
    public string ToCommandLine()
    {
        var stages = new List<string>(3);

        if (Order != ListingOrder.Recent)
        {
            stages.Add(Order == ListingOrder.Name ? "sort" : "sort -r");
        }

        if (Head is { } head)
        {
            stages.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"head -n {head}"));
        }

        if (CountLines)
        {
            stages.Add("wc -l");
        }

        return string.Concat(stages.Select(stage => " | " + stage));
    }
}
