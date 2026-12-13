namespace Drangit.Web.Repositories;

/// <summary>
/// Ce que l'on sait de l'historique d'un dépôt, pour <c>git log -1</c> (ADR-0016).
/// </summary>
/// <remarks>
/// Trois cas, et non un commit éventuellement nul : un dépôt vide et un GitHub muet ne se
/// disent pas de la même façon.
/// </remarks>
public abstract record CommitHistory
{
    private CommitHistory()
    {
    }

    /// <summary>Le dernier commit du dépôt.</summary>
    public sealed record Latest(Commit Commit) : CommitHistory;

    /// <summary>Le dépôt n'a aucun commit.</summary>
    public sealed record Empty : CommitHistory;

    /// <summary>GitHub n'a pas répondu : l'historique est inconnu pour l'instant.</summary>
    public sealed record Unavailable : CommitHistory;
}
