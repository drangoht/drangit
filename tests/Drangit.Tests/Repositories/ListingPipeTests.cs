using Drangit.Tests.Builders;
using Drangit.Web.Repositories;
using Shouldly;

namespace Drangit.Tests.Repositories;

public sealed class ListingPipeTests
{
    private static readonly IReadOnlyList<Repository> Depots =
    [
        new RepositoryBuilder().WithName("katas").Build(),
        new RepositoryBuilder().WithName("Algorithme-de-Huffman").Build(),
        new RepositoryBuilder().WithName("drangit").Build(),
    ];

    [Fact]
    public void Sorted_SansTri_GardeLOrdreRecu()
    {
        ListingPipe.None.Sorted(Depots).ShouldBe(Depots);
    }

    [Fact]
    public void Sorted_sort_TrieParNomSansTenirCompteDeLaCasse()
    {
        var tube = new ListingPipe { Order = ListingOrder.Name };

        tube.Sorted(Depots).Select(depot => depot.Name).ShouldBe(["Algorithme-de-Huffman", "drangit", "katas"]);
    }

    [Fact]
    public void Sorted_sortr_TrieDansLOrdreInverse()
    {
        var tube = new ListingPipe { Order = ListingOrder.NameDescending };

        tube.Sorted(Depots).Select(depot => depot.Name).ShouldBe(["katas", "drangit", "Algorithme-de-Huffman"]);
    }

    [Theory]
    [InlineData(null, null, false, "")]
    [InlineData(ListingOrder.Name, null, false, " | sort")]
    [InlineData(ListingOrder.NameDescending, 3, false, " | sort -r | head -n 3")]
    [InlineData(null, 5, true, " | head -n 5 | wc -l")]
    [InlineData(null, null, true, " | wc -l")]
    public void ToCommandLine_EcritLesEtagesDansLOrdreCanonique(
        ListingOrder? ordre, int? coupe, bool compte, string attendu)
    {
        var tube = new ListingPipe { Order = ordre ?? ListingOrder.Recent, Head = coupe, CountLines = compte };

        tube.ToCommandLine().ShouldBe(attendu);
    }
}
