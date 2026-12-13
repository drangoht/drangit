using Microsoft.Playwright;
using Shouldly;

namespace Drangit.Tests.Browser;

/// <summary>
/// Les gestes du prompt, dans un vrai navigateur : ce que le script ajoute au formulaire, et
/// surtout ce qu'il doit laisser passer (ADR-0008, ADR-0014).
/// </summary>
[Trait("Category", "Browser")]
public sealed class PromptTests(BrowserSite site) : IClassFixture<BrowserSite>
{
    [Fact]
    public async Task UneCommandeLocale_RepondSansQuitterLaPage()
    {
        var page = await site.OpenAsync();
        var commandesEnvoyees = new List<string>();
        page.Request += (_, requete) =>
        {
            if (requete.Url.Contains("c=", StringComparison.Ordinal))
            {
                commandesEnvoyees.Add(requete.Url);
            }
        };

        await TaperAsync(page, "uname -a");

        await Assertions.Expect(page.Locator(".cli__log")).ToContainTextAsync("GNU/Linux");
        commandesEnvoyees.ShouldBeEmpty();
        page.Url.ShouldEndWith("/fr/");
    }

    [Fact]
    public async Task UneCommandeDeFiltre_PartAuServeurEtSEmpile()
    {
        // Le geste le plus important : le script ne connaît pas les filtres, il les envoie.
        var page = await site.OpenAsync();

        await TaperAsync(page, "ls --demo");

        await Assertions.Expect(page).ToHaveURLAsync(new Uri(site.Home, "/fr/?demo=true").ToString());
        await Assertions.Expect(page.Locator(".cli__log .listing__name")).ToHaveTextAsync(["Algorithme-de-Huffman"]);
        // Empilée, pas rechargée : l'accueil est toujours au-dessus.
        await Assertions.Expect(page.Locator(".cli__initial")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task cd_ChangeLInvite_EtSesFichiersSeLisent()
    {
        var page = await site.OpenAsync();

        await TaperAsync(page, "cd huffman");
        await Assertions.Expect(page.Locator(".cli__form .cli__cwd")).ToHaveTextAsync("~/repos/Algorithme-de-Huffman");

        await TaperAsync(page, "cat README.md");

        await Assertions.Expect(page.Locator(".cli__log")).ToContainTextAsync("Le codage de Huffman, dans le navigateur");
        page.Url.ShouldEndWith("/fr/?cwd=algorithme-de-huffman");
    }

    [Fact]
    public async Task DansUnDossier_lsla_EtGitLog_RepondentSurPlace()
    {
        // ADR-0016 : après un cd chargé sans recharger, les sorties sont celles du dossier.
        var page = await site.OpenAsync();
        await TaperAsync(page, "cd huffman");
        await Assertions.Expect(page.Locator(".cli__form .cli__cwd")).ToHaveTextAsync("~/repos/Algorithme-de-Huffman");
        var commandesEnvoyees = new List<string>();
        page.Request += (_, requete) =>
        {
            if (requete.Url.Contains("c=", StringComparison.Ordinal))
            {
                commandesEnvoyees.Add(requete.Url);
            }
        };

        await TaperAsync(page, "ls -la");
        await TaperAsync(page, "git log -1");

        await Assertions.Expect(page.Locator(".cli__log")).ToContainTextAsync("drwxr-xr-x");
        await Assertions.Expect(page.Locator(".cli__log")).ToContainTextAsync("commit 6b85ce59b0dc1f68f9b4c66755db55b354749cbf");
        commandesEnvoyees.ShouldBeEmpty();
    }

    [Fact]
    public async Task exit_FermeLaFenetre_EtReconnecterLaRouvre()
    {
        var page = await site.OpenAsync();

        await TaperAsync(page, "exit");

        await Assertions.Expect(page.Locator(".cli__form")).ToBeHiddenAsync();
        await page.Locator(".cli__log .cli__reconnect").ClickAsync();
        await Assertions.Expect(page.Locator(".cli__form")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task cd_LeTitreDeLOngletSuitLeDossier()
    {
        var page = await site.OpenAsync();

        await TaperAsync(page, "cd huffman");

        await Assertions.Expect(page).ToHaveTitleAsync("drangoht@drangit: ~/repos/Algorithme-de-Huffman");
    }

    [Fact]
    public async Task more_PagineUneLongueSortie_Etq_RendLaMain()
    {
        var page = await site.OpenAsync();
        await page.SetViewportSizeAsync(900, 420);

        await TaperAsync(page, "man ls | more");

        var pagineur = page.Locator(".cli__log .cli__pager");
        await Assertions.Expect(pagineur).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".cli__form")).ToBeHiddenAsync();

        await page.Keyboard.PressAsync("q");

        await Assertions.Expect(pagineur).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".cli__form")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task UnMotInconnu_RepondSansToucherALAdresse()
    {
        var page = await site.OpenAsync();

        await TaperAsync(page, "emacs");

        await Assertions.Expect(page.Locator(".cli__log")).ToContainTextAsync("bash: emacs : commande introuvable");
        page.Url.ShouldEndWith("/fr/");
    }

    [Fact]
    public async Task Tab_CompleteMotParMot()
    {
        var page = await site.OpenAsync();
        var champ = page.Locator("#c");

        await champ.PressSequentiallyAsync("man hi");
        await champ.PressAsync("Tab");

        await Assertions.Expect(champ).ToHaveValueAsync("man history ");
    }

    [Fact]
    public async Task PointsDExclamation_RelancentLaDerniereCommande()
    {
        var page = await site.OpenAsync();

        await TaperAsync(page, "hostname");
        await TaperAsync(page, "!!");

        // Comme bash : la ligne tapée, puis ce qu'elle développe, puis sa sortie.
        await Assertions.Expect(page.Locator(".cli__log .cli__echo").Last).ToContainTextAsync("$ !!");
        await Assertions.Expect(page.Locator(".cli__log").GetByText("drangit", new() { Exact = true })).ToHaveCountAsync(2);
    }

    [Fact]
    public async Task CtrlL_EffaceLEcran()
    {
        var page = await site.OpenAsync();

        await TaperAsync(page, "hostname");
        await page.Locator("#c").PressAsync("Control+l");

        await Assertions.Expect(page.Locator(".cli__initial")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".cli__log")).ToBeEmptyAsync();
    }

    private static async Task TaperAsync(IPage page, string ligne)
    {
        var champ = page.Locator("#c");

        await champ.PressSequentiallyAsync(ligne);
        await champ.PressAsync("Enter");
    }
}
