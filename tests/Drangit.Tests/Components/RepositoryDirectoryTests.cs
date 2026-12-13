using System.Globalization;
using System.Text;
using Drangit.Tests.Builders;
using Drangit.Web.Components;
using Drangit.Web.Repositories;
using Shouldly;

namespace Drangit.Tests.Components;

public sealed class RepositoryDirectoryTests
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr");

    private static readonly Repository Complet = new RepositoryBuilder()
        .WithName("Algorithme-de-Huffman")
        .WithTopics("algorithms", "web")
        .WithLicense("MIT")
        .WithDemo("https://huffman.example/")
        .WithDescription(new LocalizedText("Huffman coding, in the browser", "Le codage de Huffman, dans le navigateur"))
        .WithScreenshots("https://exemple.test/captures/huffman.png")
        .Build();

    private static readonly Repository Depouille = new RepositoryBuilder().WithName("vide").Build();

    [Fact]
    public void EntriesOf_UnDepotComplet_ListeCeQueLeSiteEnSait()
    {
        // L'ordre de « ls -la » sous une locale Debian : « . » et « .. » d'abord, puis sans
        // tenir compte des points de tête ni de la casse.
        RepositoryDirectory.EntriesOf(Complet, Francais).Select(entry => entry.Name)
            .ShouldBe([".", "..", "demo", ".git", "LICENSE", "README.md", "screenshots"]);
    }

    [Fact]
    public void EntriesOf_UnDepotDepouille_NeGardeQueLIndispensable()
    {
        RepositoryDirectory.EntriesOf(Depouille, Francais).Select(entry => entry.Name)
            .ShouldBe([".", "..", ".git", "README.md"]);
    }

    [Fact]
    public void EntriesOf_LaDemoEstUnLienVersSonAdresse()
    {
        var demo = RepositoryDirectory.EntriesOf(Complet, Francais).Single(entry => entry.Name == "demo");

        demo.Kind.ShouldBe(DirectoryEntryKind.Symlink);
        demo.Target.ShouldBe("https://huffman.example/");
        demo.Size.ShouldBe("https://huffman.example/".Length);
    }

    [Fact]
    public void EntriesOf_UnFichierPeseSonContenu()
    {
        // La taille affichée est celle de ce que « cat » écrira, fin de ligne comprise.
        var readme = RepositoryDirectory.EntriesOf(Complet, Francais).Single(entry => entry.Name == "README.md");

        readme.Kind.ShouldBe(DirectoryEntryKind.File);
        readme.Size.ShouldBe(Encoding.UTF8.GetByteCount(RepositoryDirectory.ReadmeOf(Complet, Francais) + "\n"));
    }

    [Fact]
    public void ReadmeOf_EcritLeNomLaDescriptionDansLaLangueEtLesSujets()
    {
        RepositoryDirectory.ReadmeOf(Complet, Francais).ShouldBe(
            "# Algorithme-de-Huffman\n\nLe codage de Huffman, dans le navigateur\n\n#algorithms #web");
    }

    [Fact]
    public void ReadmeOf_SansDescriptionNiSujet_NEcritQueLeTitre()
    {
        RepositoryDirectory.ReadmeOf(Depouille, Francais).ShouldBe("# vide");
    }

    [Fact]
    public void LicenseOf_EcritLIdentifiantSpdx()
    {
        RepositoryDirectory.LicenseOf(Complet).ShouldBe("SPDX-License-Identifier: MIT");
        RepositoryDirectory.LicenseOf(Depouille).ShouldBeNull();
    }

    [Fact]
    public void GitConfigOf_DonneLAdresseDeClone()
    {
        RepositoryDirectory.GitConfigOf(Complet)
            .ShouldContain("\turl = https://github.com/drangoht/Algorithme-de-Huffman.git");
    }

    [Fact]
    public void TreeOf_DessineLArborescenceCommeTree()
    {
        // « tree » ignore les fichiers cachés et compte un lien parmi les fichiers.
        RepositoryDirectory.TreeOf(Complet, Francais).ShouldBe(
            """
            .
            ├── demo -> https://huffman.example/
            ├── LICENSE
            ├── README.md
            └── screenshots
                └── huffman.png

            1 directory, 4 files
            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void TreeOf_UnDepotDepouille_AccordeAuSingulier()
    {
        RepositoryDirectory.TreeOf(Depouille, Francais).ShouldBe(
            """
            .
            └── README.md

            0 directories, 1 file
            """.ReplaceLineEndings("\n"));
    }
}
