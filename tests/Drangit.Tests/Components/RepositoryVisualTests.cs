using Drangit.Tests.Builders;
using Drangit.Web.Components;
using Shouldly;

namespace Drangit.Tests.Components;

public sealed class RepositoryVisualTests
{
    [Fact]
    public void AccentOf_ReprendLaCouleurDuLangage()
    {
        RepositoryVisual.AccentOf("C#").ShouldBe("#178600");
        RepositoryVisual.AccentOf("c#").ShouldBe("#178600");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Brainfuck")]
    public void AccentOf_QuandLeLangageEstInconnuOuAbsent_RetombeSurLaTeinteNeutre(string? langage)
    {
        // Un langage hors table n'est pas un bug : un dépôt vide n'en a aucun.
        RepositoryVisual.AccentOf(langage).ShouldBe("#8b96a8");
    }

    [Fact]
    public void InkOf_QuandLaTeinteDuLangageSeLitDansLeTerminal_LaConserve()
    {
        // Le terminal est sombre : une teinte assez claire y sert telle quelle, à l'écrit
        // comme à la pastille.
        RepositoryVisual.InkOf("C#").ShouldBe("#178600");
        RepositoryVisual.InkOf("Go").ShouldBe("#00ADD8");
    }

    [Theory]
    [InlineData("PowerShell", "#8091aa")]
    [InlineData("Lua", "#7f7fbf")]
    [InlineData("C", "#aaaaaa")]
    public void InkOf_QuandLaTeinteEstTropSombrePourLeTerminal_LEclaircit(string langage, string attendu)
    {
        // #012456 sur un fond presque noir ne se voit pas : le prompt disparaît et la
        // pastille du langage avec lui. La teinte garde sa dominante, éclaircie de moitié.
        RepositoryVisual.InkOf(langage).ShouldBe(attendu);
    }

    [Fact]
    public void InkOf_EclairciAssezPourResterLisible()
    {
        // Le pire cas possible : la teinte la plus sombre qui soit.
        RepositoryVisual.InkOf("Lua").ShouldNotBe(RepositoryVisual.AccentOf("Lua"));
    }
}
