using Drangit.Tests.Builders;
using Drangit.Web.Components;
using Shouldly;

namespace Drangit.Tests.Components;

public sealed class TerminalTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ManualPageOf_EncadreLeCorpsDeLEnTeteEtDuPiedDeMan()
    {
        // Comme man dans un terminal de 80 colonnes : la page et sa section aux deux bords, le
        // titre de la section au centre ; en pied, la source à gauche et la page à droite.
        var page = Terminal.ManualPageOf("ls", "User Commands", "NAME\n       ls - list", "drangit");

        var lignes = page.Split('\n');

        lignes[0].ShouldBe("LS(1)" + new string(' ', 28) + "User Commands" + new string(' ', 27) + "LS(1)");
        lignes[0].Length.ShouldBe(Terminal.ManualWidth);
        lignes[2].ShouldBe("NAME");
        lignes[^1].ShouldBe("drangit" + new string(' ', Terminal.ManualWidth - 12) + "LS(1)");
    }

    [Fact]
    public void ManualHeaderOf_UneAutreSection_LaPorteAuxDeuxBords()
    {
        // La fiche d'un dépôt est une page de la section 7, celle des sujets divers.
        var entete = Terminal.ManualHeaderOf("drangit", 7, "Dépôts");

        entete.ShouldStartWith("DRANGIT(7)");
        entete.ShouldEndWith("DRANGIT(7)");
        entete.ShouldContain(" Dépôts ");
        entete.Length.ShouldBe(Terminal.ManualWidth);
    }

    [Fact]
    public void ManualHeaderOf_UnNomTropLong_GardeDeuxEspacesAutourDuTitre()
    {
        var nom = new string('a', 40);

        var entete = Terminal.ManualHeaderOf(nom, 7, "Dépôts");

        entete.ShouldBe($"{nom.ToUpperInvariant()}(7)  Dépôts  {nom.ToUpperInvariant()}(7)");
    }

    [Fact]
    public void ManualFooterOf_PorteLaSourceAGaucheEtLaPageADroite()
    {
        var pied = Terminal.ManualFooterOf("drangit", 7, "drangit");

        pied.ShouldBe("drangit" + new string(' ', Terminal.ManualWidth - 17) + "DRANGIT(7)");
    }

    [Fact]
    public void GitLogOf_EcritLeCommitCommeGitLog()
    {
        var commit = new Drangit.Web.Repositories.Commit(
            "6b85ce59b0dc1f68f9b4c66755db55b354749cbf",
            "drangoht",
            new DateTimeOffset(2026, 12, 3, 10, 2, 14, TimeSpan.Zero),
            "Retirer la vignette\n\nLe détail du commit.");

        var sortie = Terminal.GitLogOf(commit);

        // Le format par défaut de git : l'empreinte, l'auteur, la date sans zéro devant le
        // jour, puis le message en retrait de quatre espaces.
        sortie.ShouldBe(
            "commit 6b85ce59b0dc1f68f9b4c66755db55b354749cbf\n"
            + "Author: drangoht\n"
            + "Date:   Thu Dec 3 10:02:14 2026 +0000\n"
            + "\n"
            + "    Retirer la vignette\n"
            + "\n"
            + "    Le détail du commit.");
    }

    [Fact]
    public void GitLogOf_GardeLeDecalageHoraireDeLAuteur()
    {
        var commit = new Drangit.Web.Repositories.Commit(
            "abc", "drangoht", new DateTimeOffset(2026, 12, 13, 11, 2, 14, TimeSpan.FromHours(1)), "x");

        Terminal.GitLogOf(commit).ShouldContain("Date:   Sun Dec 13 11:02:14 2026 +0100");
    }

    [Fact]
    public void ModeOf_UnDepotOrdinaire_EstUnDossier()
    {
        var depot = new RepositoryBuilder().Build();

        Terminal.ModeOf(depot).ShouldBe("drwxr-xr-x");
    }

    [Fact]
    public void ModeOf_UnDepotArchive_EstUnDossierEnLectureSeule()
    {
        // Archivé, un dépôt ne reçoit plus d'écriture : c'est ce que dit un dossier sans « w ».
        var depot = new RepositoryBuilder().Archived().Build();

        Terminal.ModeOf(depot).ShouldBe("dr-xr-xr-x");
    }

    [Fact]
    public void ModeOf_UnDepotAvecDemo_EstUnLienSymbolique()
    {
        // La démo est une autre adresse du même projet : un lien qui pointe ailleurs. Le lien
        // l'emporte sur l'archivage, comme « ls » montre toujours un lien en lrwxrwxrwx.
        var depot = new RepositoryBuilder().WithDemo("https://demo.example/").Archived().Build();

        Terminal.ModeOf(depot).ShouldBe("lrwxrwxrwx");
    }

    [Fact]
    public void SizeOf_UnDossier_PeseUnBloc()
    {
        var depot = new RepositoryBuilder().Build();

        Terminal.SizeOf(depot).ShouldBe(4096);
    }

    [Fact]
    public void SizeOf_UnLien_PeseLaLongueurDeSaCible()
    {
        // C'est ce que « ls -l » affiche pour un lien symbolique : la taille du chemin pointé.
        var depot = new RepositoryBuilder().WithDemo("https://demo.example/").Build();

        Terminal.SizeOf(depot).ShouldBe("https://demo.example/".Length);
    }

    [Fact]
    public void IsRecent_MoinsDeSixMois_EstRecent()
    {
        Terminal.IsRecent(Maintenant.AddDays(-30), Maintenant).ShouldBeTrue();
    }

    [Fact]
    public void IsRecent_PlusDeSixMois_NeLEstPlus()
    {
        // GNU ls écrit l'année à la place de l'heure au-delà d'un demi-an grégorien.
        Terminal.IsRecent(Maintenant.AddDays(-200), Maintenant).ShouldBeFalse();
    }

    [Fact]
    public void IsRecent_UneDateFuture_NEstPasRecente()
    {
        // Une horloge décalée ne doit pas faire passer une date à venir pour d'hier.
        Terminal.IsRecent(Maintenant.AddDays(2), Maintenant).ShouldBeFalse();
    }

    [Fact]
    public void LastLoginOf_ReprendLeDernierPushDuCatalogue()
    {
        var ancien = new RepositoryBuilder().WithPushedAt(new DateTimeOffset(2025, 3, 1, 8, 0, 0, TimeSpan.Zero)).Build();
        var recent = new RepositoryBuilder().WithPushedAt(new DateTimeOffset(2026, 12, 2, 21, 4, 17, TimeSpan.Zero)).Build();

        // Le format d'asctime, jour aligné sur deux caractères, comme l'écrit sshd.
        Terminal.LastLoginOf([ancien, recent]).ShouldBe("Wed Dec  2 21:04:17 2026");
    }

    [Fact]
    public void UptimeOf_EcritLaLigneDUptime()
    {
        var depuis = new DateTimeOffset(2023, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var maintenant = new DateTimeOffset(2026, 12, 13, 10, 2, 0, TimeSpan.Zero);

        // La machine tourne depuis le premier dépôt du compte.
        Terminal.UptimeOf(depuis, maintenant)
            .ShouldBe(" 10:02:00 up 1442 days, 10:02,  1 user,  load average: 0.08, 0.03, 0.01");
    }

    [Fact]
    public void UptimeOf_MoinsDUnJour_NEcritPasLesJours()
    {
        var depuis = new DateTimeOffset(2026, 12, 13, 7, 0, 0, TimeSpan.Zero);

        Terminal.UptimeOf(depuis, Maintenant)
            .ShouldBe(" 10:00:00 up  3:00,  1 user,  load average: 0.08, 0.03, 0.01");
    }

    [Fact]
    public void DurationOf_EcritLaDureeCommeNeofetch()
    {
        var depuis = new DateTimeOffset(2023, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var maintenant = new DateTimeOffset(2026, 12, 13, 10, 2, 0, TimeSpan.Zero);

        Terminal.DurationOf(depuis, maintenant).ShouldBe("1442 days, 10 hours, 2 mins");
    }

    [Fact]
    public void LastLoginOf_SansAucunPush_NeDitRien()
    {
        var depot = new RepositoryBuilder().WithPushedAt(null).Build();

        Terminal.LastLoginOf([depot]).ShouldBeNull();
    }

    [Theory]
    [InlineData("man ls | less", "man ls")]
    [InlineData("man ls|more", "man ls")]
    [InlineData("ls | grep x | less", "ls | grep x")]
    [InlineData("less README.md", "cat README.md")]
    [InlineData("more readme.md", "cat readme.md")]
    [InlineData("help", "help")]
    [InlineData("less", "less")]
    public void UnpagedOf_RetireLePagineur(string ligne, string attendu)
    {
        // Le pagineur ne change pas ce qu'on lit, seulement comment on le lit : la sortie est
        // celle de la commande sans lui (sans script, la page défile, et c'est tout).
        Terminal.UnpagedOf(ligne).ShouldBe(attendu);
    }
}
