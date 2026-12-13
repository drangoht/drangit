using Drangit.Tests.Builders;
using Drangit.Web.Repositories;
using Shouldly;

namespace Drangit.Tests.Repositories;

public sealed class RepositoryCommandTests
{
    private static readonly IReadOnlyList<Repository> Catalogue =
    [
        new RepositoryBuilder().WithName("Algorithme-de-Huffman").WithLanguage("C#").Build(),
        new RepositoryBuilder().WithName("huffman-algorithm-flutter").WithLanguage("Dart").Build(),
        new RepositoryBuilder().WithName("ASM-Gameboy-FirstProg").WithLanguage("Assembly").Build(),
    ];

    private static RepositoryCommand Parse(string ligne) => RepositoryCommand.Parse(ligne, Catalogue);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ls")]
    [InlineData("repos --list")]
    public void Parse_SansCritere_RendLeCatalogueEntier(string ligne)
    {
        var commande = Parse(ligne).ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Parse_UnDrapeauParCritere_LesCombineTous()
    {
        var commande = Parse("ls --topic=unity --lang=C# --demo --no-archived")
            .ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.Topic.ShouldBe("unity");
        commande.Value.Language.ShouldBe("C#");
        commande.Value.WithDemo.ShouldBeTrue();
        commande.Value.HideArchived.ShouldBeTrue();
    }

    [Theory]
    [InlineData("tetris", "tetris")]
    [InlineData("emacs README.md", "emacs")]
    [InlineData("--demo", "--demo")]
    public void Parse_UnMotQuiNEstPasUneCommande_EstIntrouvable(string ligne, string attendu)
    {
        // ADR-0013 : comme bash, c'est le premier mot qui est introuvable, et la ligne entière
        // reste disponible pour suggérer la recherche qu'elle aurait été.
        var commande = Parse(ligne).ShouldBeOfType<RepositoryCommand.NotFound>();

        commande.Command.ShouldBe(attendu);
        commande.Line.ShouldBe(ligne);
    }

    [Theory]
    [InlineData("man", null)]
    [InlineData("man emacs", "emacs")]
    public void Parse_man_QuandLaPageNeLAPasEncoreRendu_EstSansPage(string ligne, string? attendu)
    {
        // Les pages connues sont des sorties de la page, résolues avant le parseur : ce qui lui
        // parvient est une page qui n'existe pas, ou pas de page du tout.
        Parse(ligne).ShouldBe(new RepositoryCommand.MissingManual(attendu));
    }

    [Fact]
    public void Parse_clear_RevientALAccueil()
    {
        // Le script l'efface sur place ; sans lui, « clear » ne doit pas être introuvable.
        Parse("clear").ShouldBe(new RepositoryCommand.GoToPage(SitePage.Home));
    }

    [Fact]
    public void Parse_find_ChercheToutCeQuiSuit()
    {
        var commande = Parse("find codage de huffman").ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.SearchTerm.ShouldBe("codage de huffman");
    }

    [Fact]
    public void Parse_UnTermeEntreGuillemets_LeReconstitueEnUnSeulCritere()
    {
        var commande = Parse("ls \"game dev\"").ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.SearchTerm.ShouldBe("game dev");
    }

    [Fact]
    public void Parse_open_QuandLeNomNeDesigneQuUnDepot_OuvreSaFiche()
    {
        var commande = Parse("open asm").ShouldBeOfType<RepositoryCommand.Open>();

        commande.Slug.Value.ShouldBe("asm-gameboy-firstprog");
    }

    [Fact]
    public void Parse_open_QuandLeNomEstExact_LEmporteSurUneCorrespondancePartielle()
    {
        // « huffman-algorithm-flutter » contient aussi le terme : sans cette règle, un nom
        // écrit en entier resterait ambigu.
        var commande = Parse("open huffman-algorithm-flutter").ShouldBeOfType<RepositoryCommand.Open>();

        commande.Slug.Value.ShouldBe("huffman-algorithm-flutter");
    }

    [Fact]
    public void Parse_open_QuandLeNomDesignePlusieursDepots_BasculeEnRecherche()
    {
        // Deux dépôts portent « huffman ». Plutôt qu'une erreur, on montre les candidats :
        // le visiteur choisit dans la liste, ce qu'il aurait fait de toute façon.
        var commande = Parse("open huffman").ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.SearchTerm.ShouldBe("huffman");
    }

    [Fact]
    public void Parse_open_QuandAucunDepotNeCorrespond_BasculeEnRecherche()
    {
        var commande = Parse("open inexistant").ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.SearchTerm.ShouldBe("inexistant");
    }

    [Theory]
    [InlineData("cd about")]
    [InlineData("cd a-propos")]
    public void Parse_cd_VersLaPageAPropos_YEnvoie(string ligne)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.GoToPage>().Page.ShouldBe(SitePage.About);
    }

    [Theory]
    [InlineData("cd /")]
    [InlineData("cd ~")]
    [InlineData("cd ..")]
    public void Parse_cd_VersLaRacine_RevientALAccueil(string ligne)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.GoToPage>().Page.ShouldBe(SitePage.Home);
    }

    [Fact]
    public void Parse_cd_VersUnDepot_EntreDansSonDossier()
    {
        // ADR-0012 : « cd » change de dossier sans quitter le terminal ; la fiche reste à « open ».
        Parse("cd asm").ShouldBeOfType<RepositoryCommand.ChangeDirectory>()
            .Slug.Value.ShouldBe("asm-gameboy-firstprog");
    }

    [Theory]
    [InlineData("cd emacs", "emacs")]
    [InlineData("cd huffman", "huffman")]
    [InlineData("cd ../emacs", "../emacs")]
    public void Parse_cd_VersUnNomQuiNeDesigneAucunDepot_EchoueCommeBash(string ligne, string cible)
    {
        // ADR-0016 : inconnu ou ambigu, le nom ne désigne aucun dossier ; bash le dit, et la
        // page propose la recherche, comme pour une commande introuvable.
        Parse(ligne).ShouldBeOfType<RepositoryCommand.NoSuchDirectory>().Target.ShouldBe(cible);
    }

    [Theory]
    [InlineData("xdg-open asm")]
    [InlineData("open asm")]
    public void Parse_open_HorsDUnDossier_OuvreLaFiche(string ligne)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.Open>().Slug.Value.ShouldBe("asm-gameboy-firstprog");
    }

    private static readonly RepositorySlug DossierHuffman = RepositorySlug.FromName("Algorithme-de-Huffman", 1);

    private static RepositoryCommand ParseDans(string ligne) =>
        RepositoryCommand.Parse(ligne, Catalogue, DossierHuffman);

    [Theory]
    [InlineData("ls")]
    [InlineData("ls -la")]
    [InlineData("ll")]
    [InlineData("cd .")]
    public void Parse_DansUnDossier_lsSansCritere_ListeLeDossier(string ligne)
    {
        ParseDans(ligne).ShouldBeOfType<RepositoryCommand.ChangeDirectory>().Slug.ShouldBe(DossierHuffman);
    }

    [Fact]
    public void Parse_DansUnDossier_lsAvecUnCritere_FiltreLesDepots()
    {
        // Un critère porte sur la liste des dépôts : la commande ramène à ~/repos.
        ParseDans("ls --demo").ShouldBeOfType<RepositoryCommand.Filter>().Value.WithDemo.ShouldBeTrue();
    }

    [Theory]
    [InlineData("cd")]
    [InlineData("cd ..")]
    [InlineData("cd ~")]
    [InlineData("cd /")]
    public void Parse_DansUnDossier_cdVersLeHaut_RevientALaListe(string ligne)
    {
        ParseDans(ligne).ShouldBeOfType<RepositoryCommand.GoToPage>().Page.ShouldBe(SitePage.Home);
    }

    [Fact]
    public void Parse_DansUnDossier_cdVersUnVoisin_PasseAuDepotVoisin()
    {
        ParseDans("cd ../asm").ShouldBeOfType<RepositoryCommand.ChangeDirectory>()
            .Slug.Value.ShouldBe("asm-gameboy-firstprog");
    }

    [Theory]
    [InlineData("open")]
    [InlineData("open .")]
    [InlineData("xdg-open .")]
    public void Parse_DansUnDossier_openSansCible_OuvreLaFicheDuDossier(string ligne)
    {
        ParseDans(ligne).ShouldBeOfType<RepositoryCommand.Open>().Slug.ShouldBe(DossierHuffman);
    }

    [Fact]
    public void Parse_EstLInverseDeToCommandLine()
    {
        // Les deux sens doivent rester d'accord : la ligne affichée au-dessus de la barre de
        // filtres est exactement celle qu'on pourrait retaper.
        var filtre = new RepositoryFilter
        {
            Topic = "unity",
            Language = "C#",
            SearchTerm = "game dev",
            WithDemo = true,
            HideArchived = true,
        };

        var relu = RepositoryCommand.Parse("ls " + filtre.ToCommandLine(), Catalogue)
            .ShouldBeOfType<RepositoryCommand.Filter>();

        relu.Value.ShouldBe(filtre);
    }

    [Theory]
    [InlineData("ls | grep huffman", "huffman")]
    [InlineData("ls | grep -i huffman", "huffman")]
    [InlineData("find algo | grep huffman", "algo huffman")]
    [InlineData("ls | grep \"game dev\"", "\"game dev\"")]
    public void Parse_UnTubeVersGrep_AjouteUnTerme(string ligne, string attendu)
    {
        // ADR-0017 : la recherche combine ses termes par ET, comme des grep enchaînés.
        var commande = Parse(ligne).ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.SearchTerm.ShouldBe(attendu);
        commande.Pipe.ShouldBe(ListingPipe.None);
    }

    [Theory]
    [InlineData("ls | head", 10)]
    [InlineData("ls | head -n 3", 3)]
    [InlineData("ls | head -3", 3)]
    [InlineData("ls | head -n3", 3)]
    public void Parse_UnTubeVersHead_CoupeLaListe(string ligne, int attendu)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.Filter>().Pipe.Head.ShouldBe(attendu);
    }

    [Fact]
    public void Parse_PlusieursEtages_LesCombineTous()
    {
        var commande = Parse("ls --demo | sort -r | grep kata | head -n 2 | wc -l")
            .ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.WithDemo.ShouldBeTrue();
        commande.Value.SearchTerm.ShouldBe("kata");
        commande.Pipe.ShouldBe(new ListingPipe { Order = ListingOrder.NameDescending, Head = 2, CountLines = true });
    }

    [Theory]
    [InlineData("ls | sort", ListingOrder.Name)]
    [InlineData("ls | sort -r", ListingOrder.NameDescending)]
    public void Parse_UnTubeVersSort_TrieParNom(string ligne, ListingOrder attendu)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.Filter>().Pipe.Order.ShouldBe(attendu);
    }

    [Fact]
    public void Parse_UnTubeVerswcl_CompteLesLignes()
    {
        Parse("ls | wc -l").ShouldBeOfType<RepositoryCommand.Filter>().Pipe.CountLines.ShouldBeTrue();
    }

    [Fact]
    public void Parse_UnTubeVersUneCommandeInconnue_EstIntrouvable()
    {
        var commande = Parse("ls | awk").ShouldBeOfType<RepositoryCommand.NotFound>();

        commande.Command.ShouldBe("awk");
    }

    [Theory]
    [InlineData("ls | grep -v kata", "grep -v kata")]
    [InlineData("ls | grep", "grep")]
    [InlineData("ls | wc", "wc")]
    [InlineData("ls | wc -c", "wc -c")]
    [InlineData("ls | head -n x", "head -n x")]
    [InlineData("ls | head -n 0", "head -n 0")]
    [InlineData("ls | sort -k2", "sort -k2")]
    [InlineData("ls |", "")]
    public void Parse_UneFormeNonPriseEnCharge_LeDit(string ligne, string attendu)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.UnsupportedPipe>().Stage.ShouldBe(attendu);
    }

    [Fact]
    public void Parse_UnTubeEntreGuillemets_EstUnTerme()
    {
        var commande = Parse("find \"a|b\"").ShouldBeOfType<RepositoryCommand.Filter>();

        commande.Value.SearchTerm.ShouldBe("a|b");
    }

    [Theory]
    [InlineData("ls | less")]
    [InlineData("find huffman | more")]
    public void Parse_UnTubeVersUnPagineur_NeChangeRienALaListe(string ligne)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.Filter>().Pipe.ShouldBe(ListingPipe.None);
    }

    [Theory]
    [InlineData("less ASM-Gameboy-FirstProg")]
    [InlineData("more ASM-Gameboy-FirstProg")]
    public void Parse_lessOumore_LitCommecat(string ligne)
    {
        Parse(ligne).ShouldBeOfType<RepositoryCommand.Open>().Slug.Value.ShouldBe("asm-gameboy-firstprog");
    }
}
