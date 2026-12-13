namespace Drangit.Web.Repositories;

/// <summary>
/// Un commit, tel que <c>git log</c> l'écrit (ADR-0016).
/// </summary>
/// <param name="Sha">L'empreinte complète.</param>
/// <param name="Author">Le nom de l'auteur — jamais son adresse ni son compte.</param>
/// <param name="Date">La date d'auteur.</param>
/// <param name="Message">Le message entier, titre et corps.</param>
public sealed record Commit(string Sha, string Author, DateTimeOffset Date, string Message);
