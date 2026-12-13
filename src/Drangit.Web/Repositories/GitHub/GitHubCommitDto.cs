namespace Drangit.Web.Repositories.GitHub;

/// <summary>
/// Un commit tel que <c>GET /repos/{owner}/{repo}/commits</c> le décrit.
/// </summary>
/// <remarks>
/// On ne désérialise que l'empreinte et le détail du commit. Le compte GitHub de l'auteur, que
/// la réponse porte aussi, est ignoré (ADR-0016).
/// </remarks>
internal sealed record GitHubCommitDto
{
    public string? Sha { get; init; }

    public GitHubCommitDetailsDto? Commit { get; init; }
}

/// <summary>Le détail git du commit : son auteur et son message.</summary>
internal sealed record GitHubCommitDetailsDto
{
    public GitHubCommitAuthorDto? Author { get; init; }

    public string? Message { get; init; }
}

/// <summary>L'auteur git, sans son adresse : on ne lit que le nom et la date.</summary>
internal sealed record GitHubCommitAuthorDto
{
    public string? Name { get; init; }

    public DateTimeOffset? Date { get; init; }
}
