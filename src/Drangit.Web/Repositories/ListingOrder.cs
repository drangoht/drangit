namespace Drangit.Web.Repositories;

/// <summary>L'ordre de la liste des dépôts.</summary>
public enum ListingOrder
{
    /// <summary>Les derniers modifiés d'abord : l'ordre du catalogue.</summary>
    Recent,

    /// <summary>Par nom, comme « sort ».</summary>
    Name,

    /// <summary>Par nom, à l'envers, comme « sort -r ».</summary>
    NameDescending,
}
