using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Drangit.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class SiteTests : IClassFixture<SiteFactoryFixture>
{
    private readonly SiteFactory _factory;

    public SiteTests(SiteFactoryFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _factory = fixture.Factory;
    }

    private HttpClient CreateClient(string acceptLanguage = "en")
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(acceptLanguage);
        return client;
    }

    [Fact]
    public async Task Accueil_ListeLesDepotsDuCatalogue()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        html.ShouldContain("ASM-Gameboy-FirstProg");
        html.ShouldContain("href=\"repos/asm-gameboy-firstprog\"");
    }

    [Fact]
    public async Task Accueil_EstUneSeuleFenetreDeTerminal()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // La page entière tient dans le cadre : barre de titre, écran, prompt.
        html.ShouldContain("class=\"window\"");
        html.ShouldContain("class=\"window__bar\"");
        html.ShouldContain("class=\"window__screen\"");
    }

    [Fact]
    public async Task Accueil_NOffreNiBarreDeFiltresNiVitrine()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Tout passe par le prompt (ADR 0010) : plus de critères cliquables au-dessus de la
        // liste, plus de bloc de vitrine avant elle.
        html.ShouldNotContain("class=\"filters\"");
        html.ShouldNotContain("class=\"chip");
        html.ShouldNotContain("hero__title");
    }

    [Fact]
    public async Task Accueil_PlaceLeDepotDesigneEnTeteDeListe()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // La vitrine a disparu, pas la désignation : le dépôt mis en avant par le fichier
        // éditorial ouvre la liste.
        var designe = html.IndexOf("Algorithme-de-Huffman", StringComparison.Ordinal);
        var autre = html.IndexOf("ASM-Gameboy-FirstProg", StringComparison.Ordinal);

        designe.ShouldBeGreaterThan(-1);
        autre.ShouldBeGreaterThan(designe);
    }

    [Fact]
    public async Task Accueil_NAfficheJamaisLaCarteDeGitHub()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // La carte que produit GitHub réécrit le nom, la description et les compteurs, tous
        // affichés juste en dessous. Quarante-cinq d'entre elles font un mur de rectangles
        // clairs identiques, et chacune coûte une requête vers un tiers. La vignette est
        // donc dessinée ici, à partir du langage et du nom.
        html.ShouldNotContain("opengraph.githubassets.com");
    }

    [Fact]
    public async Task Accueil_SAnnonceParLaBanniereDuSite()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // La bannière tient lieu de titre d'affichage : la peau n'a pas de fonte
        // d'affichage, c'est le dessin en caractères qui en fait office.
        html.ShouldContain("class=\"cli__banner\"");
        html.ShouldContain("aria-label=\"Drangit\"");
    }

    [Fact]
    public async Task Accueil_EcritChaqueSectionCommeUneCommandeSaisie()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // C'est une ligne de commande décorative : elle annonce ce que la liste affiche,
        // comme la sortie d'un programme le ferait, et reflète les critères posés.
        html.ShouldContain("class=\"cli__line\"");
        html.ShouldContain("</span> ls -l");
    }

    [Fact]
    public async Task Accueil_EcritLePromptDuBashrcDeDebian()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Le PS1 du .bashrc livré par Debian : utilisateur@hôte, deux-points, dossier, dollar.
        // Chaque moitié a sa couleur, d'où une balise pour chacune.
        html.ShouldContain("<span class=\"cli__userhost\">drangoht@drangit</span>:<span class=\"cli__cwd\">~/repos</span>$");
    }

    [Fact]
    public async Task Accueil_TitreLaFenetreCommeLeFaitBash()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Le titre que bash écrit dans la barre de l'émulateur : utilisateur@hôte: dossier.
        html.ShouldContain("class=\"window__name\">drangoht@drangit: ~/repos</span>");
    }

    [Fact]
    public async Task Accueil_NEcritRienDansLaLigneDeSaisie()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Un terminal n'a pas de texte indicatif : la ligne est vide, le curseur attend.
        html.ShouldNotContain("placeholder=");
    }

    [Fact]
    public async Task Accueil_SOuvreSurLeMessageDeConnexionDeDebian()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        html.ShouldContain("class=\"cli__motd\"");
        html.ShouldContain("Linux drangit ");
        html.ShouldContain("Debian GNU/Linux comes with ABSOLUTELY NO WARRANTY");
        // La dernière connexion est le dernier push : c'est la dernière fois que le compte
        // est passé par là.
        html.ShouldContain("Last login: Mon Jan  1 00:00:00 2024 from github.com");
    }

    [Fact]
    public async Task Accueil_ListeLesDepotsCommeLsL()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Pas d'en-têtes de colonnes : « ls -l » n'en écrit pas.
        html.ShouldNotContain("listing__head");
        html.ShouldContain("dr-xr-xr-x");
        html.ShouldContain("lrwxrwxrwx");
        html.ShouldContain("-&gt; https://huffman.example/");
    }

    [Fact]
    public async Task Accueil_ListeLesDepotsEnColonnesEtNonEnVignettes()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Quarante-sept dépôts se lisent en colonnes alignées, pas en mur de tuiles.
        html.ShouldContain("class=\"listing\"");
        html.ShouldNotContain("class=\"grid\"");
    }

    [Fact]
    public async Task Prompt_UneCommandeDeFiltre_MeneAuMemeEndroitQueLeLienCorrespondant()
    {
        // La condition posée par l'ADR 0008 : sans JavaScript, taper la commande et cliquer
        // le critère aboutissent à la même adresse, partageable.
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=ls%20--topic%3Dalgorithms", UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/?topic=algorithms");
    }

    [Fact]
    public async Task Prompt_UnTube_DevientUneAdressePartageable()
    {
        // ADR-0017 : sort, head et wc vivent dans l'adresse, comme les autres critères.
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString("ls | grep huffman | sort -r | head -n 1 | wc -l"), UriKind.Relative),
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/?q=huffman&sort=name-r&head=1&wc=l");
    }

    [Fact]
    public async Task Accueil_TrieEtCoupe_NEcritQueLeDebutDeLaListeTriee()
    {
        var html = await CreateClient().GetStringAsync("/en/?sort=name-r&head=1", CancellationToken.None);

        var ecran = ScreenfulOf(html);
        ecran.ShouldContain("ls -l | sort -r | head -n 1");
        ecran.ShouldContain("ASM-Gameboy-FirstProg");
        ecran.ShouldNotContain("Algorithme-de-Huffman");
    }

    [Fact]
    public async Task Accueil_wcl_EcritLeNombreDeLignes()
    {
        var html = await CreateClient().GetStringAsync("/en/?wc=l", CancellationToken.None);

        var ecran = ScreenfulOf(html);
        ecran.ShouldContain("ls -l | wc -l");
        ecran.ShouldContain("<pre class=\"cli__count\">2</pre>");
        ecran.ShouldNotContain("Algorithme-de-Huffman");
    }

    [Fact]
    public async Task Prompt_UnTubeNonPrisEnCharge_LeDitSansQuitterLaPage()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString("ls | grep -v kata"), UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);
        html.ShouldContain("bash: grep -v kata: not supported after a pipe here");
    }

    [Fact]
    public async Task Prompt_UnTubeVersUneCommandeInconnue_EstIntrouvable()
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?c=" + Uri.EscapeDataString("ls | awk"), CancellationToken.None);

        html.ShouldContain("bash: awk: command not found");
    }

    [Fact]
    public async Task Prompt_find_DevientLeCritereDeRecherche()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=find%20huffman", UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/?q=huffman");
    }

    [Fact]
    public async Task Prompt_UnMotInconnu_RepondCommandNotFoundSurPlace()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=emacs", UriKind.Relative), CancellationToken.None);

        // ADR-0013 : une réponse, pas une adresse — rien à rediriger.
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldContain("bash: emacs: command not found");
        html.ShouldNotContain("class=\"listing\"");
    }

    [Fact]
    public async Task Prompt_UnMotInconnu_EnFrancais_ParleCommeBashEnFrancais()
    {
        var html = await CreateClient().GetStringAsync("/fr/?c=emacs", CancellationToken.None);

        html.ShouldContain("bash: emacs : commande introuvable");
    }

    [Fact]
    public async Task Prompt_UnMotInconnuQuiTrouveDesDepots_SuggereLaRecherche()
    {
        var html = await CreateClient().GetStringAsync("/en/?c=huffman", CancellationToken.None);

        // La recherche implicite d'avant n'est pas perdue : elle est nommée, et à un clic.
        html.ShouldContain("bash: huffman: command not found");
        html.ShouldContain("href=\".?q=huffman\"");
        html.ShouldContain(">find huffman</a>");
    }

    [Theory]
    [InlineData("man ls", "LS(1)")]
    [InlineData("man find", "FIND(1)")]
    [InlineData("man man", "MAN(1)")]
    [InlineData("ls --help", "Usage: ls [OPTION]...")]
    [InlineData("find --help", "Usage: find PATTERN...")]
    [InlineData("cd --help", "cd: cd [DIR]")]
    public async Task Prompt_manEtHelp_RepondentSansJavaScript(string commande, string attendu)
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString(commande), UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldContain(attendu);
    }

    [Theory]
    [InlineData("/en/?c=man%20emacs", "No manual entry for emacs")]
    [InlineData("/fr/?c=man%20emacs", "Il n&#x27;y a pas de page de manuel pour emacs.")]
    [InlineData("/en/?c=man", "What manual page do you want?")]
    public async Task Prompt_manSansPage_RepondCommeManDb(string adresse, string attendu)
    {
        var reponse = await CreateClient().GetAsync(new Uri(adresse, UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldContain(attendu);
    }

    [Fact]
    public async Task Prompt_UnMotInconnuQuiNeTrouveRien_NeSuggereRien()
    {
        var html = await CreateClient().GetStringAsync("/en/?c=emacs", CancellationToken.None);

        html.ShouldNotContain(">find emacs</a>");
    }

    [Fact]
    public async Task Prompt_open_MeneALaFicheDuDepot()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=open%20ASM-Gameboy-FirstProg", UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/repos/asm-gameboy-firstprog");
    }

    [Fact]
    public async Task Prompt_cd_about_MeneALaPageAPropos()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=cd%20about", UriKind.Relative), CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/about");
    }

    [Fact]
    public async Task Prompt_UneCommandeVide_RevientALAccueilSansCritere()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=", UriKind.Relative), CancellationToken.None);

        // Valider un prompt vide ne doit pas boucler ni laisser « c= » dans l'adresse.
        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/");
    }

    [Fact]
    public async Task Prompt_SansJavaScript_UneCommandeDInformationEstRendueParLeServeur()
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=topics", UriKind.Relative), CancellationToken.None);

        // Les critères cliquables ayant disparu (ADR 0010), « topics » est le seul endroit où
        // l'on découvre les sujets : il doit répondre sans JavaScript, donc sans redirection.
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldNotContain("class=\"cli__outputs\" hidden");
        html.ShouldContain("algorithms");
    }

    [Theory]
    [InlineData("uname -a", "x86_64 GNU/Linux")]
    [InlineData("cat /etc/os-release", "PRETTY_NAME=&quot;Debian GNU/Linux 13 (trixie)&quot;")]
    [InlineData("apt install cowsay", "are you root?")]
    [InlineData("apt moo", "Have you mooed today?")]
    [InlineData("sudo rm -rf /", "is not in the sudoers file")]
    [InlineData("neofetch", "Debian GNU/Linux 13 (trixie) x86_64")]
    [InlineData("pwd", "/home/drangoht/repos")]
    public async Task Prompt_SansJavaScript_UneCommandeSystemeEstRendueParLeServeur(string commande, string attendu)
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString(commande), UriKind.Relative), CancellationToken.None);

        // Une commande système répond comme Debian, arguments compris, sans être prise pour
        // une recherche : « cat /etc/os-release » n'est pas « open /etc/os-release ».
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldNotContain("class=\"cli__outputs\" hidden");
        html.ShouldContain(attendu);
    }

    [Fact]
    public async Task Prompt_cdVersUnDepot_EntreDansSonDossier()
    {
        using var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString("cd asm-gameboy"), UriKind.Relative), CancellationToken.None);

        // ADR-0012 : le dossier courant voyage dans l'adresse de l'accueil.
        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/?cwd=asm-gameboy-firstprog");
    }

    [Fact]
    public async Task Prompt_cdVersUnNomInconnu_EchoueCommeBashSansQuitterLaPage()
    {
        using var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString("cd emacs"), UriKind.Relative), CancellationToken.None);

        // ADR-0016 : une réponse sur place, comme une commande introuvable.
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldContain("bash: cd: emacs: No such file or directory");
        html.ShouldNotContain(">find emacs</a>");
    }

    [Fact]
    public async Task Prompt_cdVersUnNomAmbigu_SuggereLaRecherche()
    {
        // « g » est dans le nom des deux dépôts du faux catalogue : il n'en désigne aucun.
        var html = await CreateClient().GetStringAsync(
            "/en/?c=" + Uri.EscapeDataString("cd g"), CancellationToken.None);

        html.ShouldContain("bash: cd: g: No such file or directory");
        html.ShouldContain(">find g</a>");
    }

    [Fact]
    public async Task Accueil_DansLeDossierDUnDepot_ListeSesFichiers()
    {
        var html = await CreateClient().GetStringAsync("/en/?cwd=algorithme-de-huffman", CancellationToken.None);

        html.ShouldContain("<span class=\"cli__cwd\">~/repos/Algorithme-de-Huffman</span>$");
        html.ShouldContain("class=\"window__name\">drangoht@drangit: ~/repos/Algorithme-de-Huffman</span>");
        html.ShouldContain("README.md");
        html.ShouldContain("LICENSE");
        html.ShouldContain("-&gt; https://huffman.example/");
        // Le formulaire renvoie le dossier courant : la commande suivante s'y lit.
        html.ShouldContain("name=\"cwd\" value=\"algorithme-de-huffman\"");
    }

    [Fact]
    public async Task Accueil_DansUnDossier_lsNEcritQueLesNomsVisibles()
    {
        var html = await CreateClient().GetStringAsync("/en/?cwd=algorithme-de-huffman", CancellationToken.None);

        // ADR-0016 : ce qu'on voit en entrant est « ls », pas « ls -la » : les noms, en
        // colonnes, sans fichiers cachés ni droits.
        var ecran = ScreenfulOf(html);
        ecran.ShouldMatch(@"\$</span>\s*ls\s*</p>");
        ecran.ShouldContain("class=\"ls-names\"");
        ecran.ShouldContain(">README.md<");
        ecran.ShouldNotContain(">.git<");
        ecran.ShouldNotContain("-rw-r--r--");
    }

    [Theory]
    [InlineData("ls -l", "-rw-r--r--", ">.git<")]
    [InlineData("ls -a", ">.git<", "-rw-r--r--")]
    public async Task Prompt_DansUnDossier_LesOptionsDelsChangentLaSortie(string commande, string attendu, string absent)
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString(commande), CancellationToken.None);

        var sortie = OutputOf(html, commande);
        sortie.ShouldContain(attendu);
        sortie.ShouldNotContain(absent);
    }

    [Theory]
    [InlineData("ls -la")]
    [InlineData("ls -al")]
    public async Task Prompt_DansUnDossier_lsla_MontreToutEnFormatLong(string commande)
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString(commande), CancellationToken.None);

        var sortie = OutputOf(html, commande);
        sortie.ShouldContain(">.git<");
        sortie.ShouldContain("drwxr-xr-x");
        sortie.ShouldContain("total ");
    }

    [Fact]
    public async Task Prompt_DansUnDossier_gitLog1_EcritLeDernierCommit()
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString("git log -1"), CancellationToken.None);

        // ADR-0016 : le vrai dernier commit, demandé à GitHub et mis en cache.
        var sortie = OutputOf(html, "git log -1");
        sortie.ShouldContain("commit 6b85ce59b0dc1f68f9b4c66755db55b354749cbf");
        sortie.ShouldContain("Author: drangoht");
        sortie.ShouldContain("    Coder l&#x27;arbre de Huffman");
    }

    [Fact]
    public async Task Prompt_DansUnDepotSansCommit_gitLog1_LeDit()
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?cwd=asm-gameboy-firstprog&c=" + Uri.EscapeDataString("git log -1"), CancellationToken.None);

        OutputOf(html, "git log -1").ShouldContain("fatal: bad default revision &#x27;HEAD&#x27;");
    }

    [Fact]
    public async Task Prompt_HorsDUnDepot_gitLog1_NEstPasUnDepotGit()
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?c=" + Uri.EscapeDataString("git log -1"), CancellationToken.None);

        OutputOf(html, "git log -1").ShouldContain("fatal: not a git repository (or any of the parent directories): .git");
    }

    [Fact]
    public async Task Prompt_whoami_NEcritQueLeNomDeLUtilisateur()
    {
        var html = await CreateClient().GetStringAsync("/en/?c=whoami", CancellationToken.None);

        OutputOf(html, "whoami").ShouldContain("<pre>drangoht</pre>");
    }

    [Fact]
    public async Task Prompt_id_EcritLUtilisateurEtSesGroupes()
    {
        var html = await CreateClient().GetStringAsync("/en/?c=id", CancellationToken.None);

        OutputOf(html, "id").ShouldContain("uid=1000(drangoht) gid=1000(drangoht) groups=1000(drangoht),27(sudo),100(users)");
    }

    [Fact]
    public async Task Prompt_exit_FermeLaSessionEtProposeDeSeReconnecter()
    {
        var html = await CreateClient().GetStringAsync("/en/?c=exit", CancellationToken.None);

        var sortie = OutputOf(html, "exit");
        sortie.ShouldContain("Connection to drangit closed.");
        sortie.ShouldContain("class=\"cli__reconnect\" href=\".\"");
        // La session est close : plus d'invite où taper.
        html.ShouldNotContain("class=\"cli__form\"");
    }

    [Fact]
    public async Task Prompt_UneSortieSuivieDUnPagineur_EstLaSortieElleMeme()
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?c=" + Uri.EscapeDataString("man ls | less"), CancellationToken.None);

        OutputOf(html, "man ls").ShouldContain("SYNOPSIS");
        html.ShouldContain("data-message=\"more\"");
    }

    [Fact]
    public async Task Prompt_DansUnDossier_less_LitLeFichierCommecat()
    {
        var html = await CreateClient().GetStringAsync(
            "/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString("less README.md"), CancellationToken.None);

        OutputOf(html, "cat readme.md").ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Accueil_DansUnDossier_LeTitreDeLOngletSuitLeDossier()
    {
        var html = await CreateClient().GetStringAsync("/en/?cwd=algorithme-de-huffman", CancellationToken.None);

        html.ShouldContain("<title>drangoht@drangit: ~/repos/Algorithme-de-Huffman</title>");
    }

    /// <summary>Le bloc « .cli__screenful » : ce que la commande en cours a écrit.</summary>
    private static string ScreenfulOf(string html)
    {
        var debut = html.IndexOf("class=\"cli__screenful\"", StringComparison.Ordinal);
        var fin = html.IndexOf("class=\"cli__outputs\"", StringComparison.Ordinal);
        debut.ShouldBeGreaterThan(-1);

        return fin > debut ? html[debut..fin] : html[debut..];
    }

    /// <summary>Le bloc de sortie d'une commande, qui doit être affiché.</summary>
    private static string OutputOf(string html, string commande)
    {
        var marque = "data-output=\"" + commande + "\">";
        var debut = html.IndexOf(marque, StringComparison.Ordinal);
        debut.ShouldBeGreaterThan(-1, $"la sortie « {commande} » n'est pas affichée");
        var fin = html.IndexOf("data-output=", debut + marque.Length, StringComparison.Ordinal);

        return fin > debut ? html[debut..fin] : html[debut..];
    }

    [Fact]
    public async Task Accueil_DansUnDossier_SesFichiersSOuvrentParUnLien()
    {
        var html = await CreateClient().GetStringAsync("/en/?cwd=algorithme-de-huffman", CancellationToken.None);

        // Sans JavaScript, un clic sur un fichier vaut « cat » : le dossier se parcourt aussi
        // à la souris.
        html.ShouldContain("href=\".?cwd=algorithme-de-huffman&amp;c=cat%20README.md\"");
    }

    [Theory]
    [InlineData("cat README.md", "Huffman coding, in the browser")]
    [InlineData("cat LICENSE", "SPDX-License-Identifier: MIT")]
    [InlineData("cat .git/config", "url = https://github.com/drangoht/Algorithme-de-Huffman.git")]
    [InlineData("tree", "1 directory, 4 files")]
    [InlineData("pwd", "/home/drangoht/repos/Algorithme-de-Huffman")]
    public async Task Prompt_DansUnDossier_SesFichiersSeLisentSansJavaScript(string commande, string attendu)
    {
        var reponse = await CreateClient().GetAsync(
            new Uri("/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString(commande), UriKind.Relative),
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = await reponse.Content.ReadAsStringAsync(CancellationToken.None);

        html.ShouldNotContain("class=\"cli__outputs\" hidden");
        html.ShouldContain(attendu);
    }

    [Fact]
    public async Task Prompt_DansUnDossier_cdPointPoint_RevientALaListe()
    {
        using var reponse = await CreateClient().GetAsync(
            new Uri("/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString("cd .."), UriKind.Relative),
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/");
    }

    [Fact]
    public async Task Prompt_DansUnDossier_openPoint_OuvreLaFiche()
    {
        using var reponse = await CreateClient().GetAsync(
            new Uri("/en/?cwd=algorithme-de-huffman&c=" + Uri.EscapeDataString("open ."), UriKind.Relative),
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/repos/algorithme-de-huffman");
    }

    [Fact]
    public async Task Accueil_AvecUnDossierInconnu_RevientALaListe()
    {
        using var reponse = await CreateClient().GetAsync(
            new Uri("/en/?cwd=depot-fantome", UriKind.Relative), CancellationToken.None);

        // Un dossier qui n'existe pas n'a pas d'adresse à lui : on retombe sur ~/repos.
        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
        reponse.Headers.Location!.PathAndQuery.ShouldBe("/en/");
    }

    [Fact]
    public async Task Prompt_UneRechercheQuiCommenceCommeUneCommande_ResteUneRecherche()
    {
        using var reponse = await CreateClient().GetAsync(
            new Uri("/en/?c=" + Uri.EscapeDataString("find pwd"), UriKind.Relative), CancellationToken.None);

        // Seul le premier mot désigne une commande : « pwd » plus loin dans la ligne est un
        // terme cherché comme un autre.
        reponse.StatusCode.ShouldBe(HttpStatusCode.Found);
    }

    [Fact]
    public async Task Accueil_EcritLInviteALaSuiteDeLaSortie()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Comme dans un terminal, l'invite est la dernière ligne de l'écran qui défile, pas un
        // champ posé sous lui : le formulaire ferme l'écran, puis la fenêtre.
        Regex.IsMatch(
                html,
                "class=\"window__screen\".*<form[^>]*class=\"cli__form\".*?</form>\\s*</div>\\s*</div>",
                RegexOptions.Singleline)
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Accueil_OffreLePromptCommeFormulaire()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Un vrai formulaire GET : le prompt fonctionne sans JavaScript (ADR 0008).
        html.ShouldContain("class=\"cli__form\"");
        html.ShouldContain("name=\"c\"");
    }

    [Fact]
    public async Task Accueil_FournitLesSortiesDuPromptDejaRedigees()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Le script client ne connaît aucun texte ni aucune règle (ADR 0008) : le serveur
        // rend ces blocs, traduits et chiffrés, et le script ne fait que les montrer.
        html.ShouldContain("data-output=\"help\"");
        html.ShouldContain("data-output=\"whoami\"");
        html.ShouldContain("data-output=\"stats\"");
        html.ShouldContain("data-output=\"topics\"");
    }

    [Fact]
    public async Task Accueil_LesSortiesDuPromptSontMasqueesTantQuOnNeLesDemandePas()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Sans JavaScript, elles ne doivent pas s'ajouter au bas de la page.
        html.ShouldContain("class=\"cli__outputs\" hidden");
    }

    [Fact]
    public async Task Accueil_LaSortieStats_CompteLesDepotsDuCatalogue()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Le jeu de test compte deux dépôts, dont un archivé et un avec démonstration.
        html.ShouldContain("<span data-stat=\"repositories\">2</span>");
        html.ShouldContain("<span data-stat=\"archived\">1</span>");
        html.ShouldContain("<span data-stat=\"demos\">1</span>");
    }

    [Fact]
    public async Task Accueil_NAfficheAucuneImage()
    {
        var html = await CreateClient().GetStringAsync("/en/", CancellationToken.None);

        // Une sortie de terminal ne montre pas d'images — pas même les captures du fichier
        // éditorial, qui restent sur la fiche du dépôt.
        html.ShouldNotContain("<img");
        html.ShouldNotContain("https://exemple.test/huffman.png");
    }

    [Fact]
    public async Task Fiche_QuandUneCaptureEstDeclaree_ElleSAfficheParDessusLaVignette()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/algorithme-de-huffman", CancellationToken.None);

        // Une capture du fichier éditorial montre le projet lui-même : elle, elle vaut
        // la place qu'elle prend.
        html.ShouldContain("https://exemple.test/huffman.png");
        html.ShouldContain("onerror=\"this.remove()\"");
    }

    [Fact]
    public async Task Fiche_NeDessinePlusDeVignette()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/asm-gameboy-firstprog", CancellationToken.None);

        // Un terminal n'affiche pas de dégradé derrière un titre (ADR-0015).
        html.ShouldNotContain("--cover-accent:");
        html.ShouldNotContain("class=\"cover");
    }

    [Fact]
    public async Task Fiche_SAfficheCommeLaPageDeManuelDuDepot()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/algorithme-de-huffman", CancellationToken.None);

        // La commande qui l'aurait produite, puis la page, puis le prompt (ADR-0015).
        html.ShouldContain("~/repos</span>$</span> man Algorithme-de-Huffman");
        html.ShouldContain("ALGORITHME-DE-HUFFMAN(7)");
        html.ShouldContain(">NAME</h2>");
        html.ShouldContain(">SYNOPSIS</h2>");
        html.ShouldContain(">SEE ALSO</h2>");
        html.ShouldContain("<form method=\"get\" action=\".\" class=\"cli__form\"");
    }

    [Fact]
    public async Task Fiche_RenvoieALaListeParLsDansVoirAussi()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/algorithme-de-huffman", CancellationToken.None);

        // Sans fil d'Ariane, le retour à la liste passe par une référence de man.
        html.ShouldContain("<a href=\".\">ls(1)</a>");
    }

    [Fact]
    public async Task Accueil_FiltreParSujetDepuisLaChaineDeRequete()
    {
        var client = CreateClient();

        (await client.GetStringAsync("/en/?topic=algorithms", CancellationToken.None))
            .ShouldContain("Algorithme-de-Huffman");
        (await client.GetStringAsync("/en/?topic=metroidvania", CancellationToken.None))
            .ShouldContain("No repository matches these filters");
    }

    [Fact]
    public async Task Accueil_NeGardeQueLesDepotsAvecDemoQuandLUrlLeDemande()
    {
        var html = await CreateClient().GetStringAsync("/en/?demo=true", CancellationToken.None);

        html.ShouldContain("Algorithme-de-Huffman");
        html.ShouldNotContain("ASM-Gameboy-FirstProg");
    }

    [Fact]
    public async Task Accueil_EcarteLesDepotsArchivesQuandLUrlLeDemande()
    {
        var html = await CreateClient().GetStringAsync("/en/?active=true", CancellationToken.None);

        html.ShouldNotContain("ASM-Gameboy-FirstProg");
    }

    [Fact]
    public async Task Accueil_QuandUnCritereDeLUrlEstInvalide_NEchouePas()
    {
        // Le paramètre vient du visiteur, pas de nous.
        using var response = await CreateClient().GetAsync("/en/?lang=nawak&demo=nawak", CancellationToken.None);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task FicheDepot_AfficheLeDepotEtRenvoieVersGitHub()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/algorithme-de-huffman", CancellationToken.None);

        html.ShouldContain("Algorithme-de-Huffman");
        html.ShouldContain("https://github.com/drangoht/Algorithme-de-Huffman");
        html.ShouldContain("git clone https://github.com/drangoht/Algorithme-de-Huffman.git");
    }

    [Fact]
    public async Task FicheDepot_QuandLeDepotDeclareUneDemo_LaPropose()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/algorithme-de-huffman", CancellationToken.None);

        html.ShouldContain("https://huffman.example/");
    }

    [Fact]
    public async Task FicheDepot_QuandLeDepotEstArchive_LeDitAuVisiteur()
    {
        var html = await CreateClient().GetStringAsync("/en/repos/asm-gameboy-firstprog", CancellationToken.None);

        html.ShouldContain("no longer maintained");
    }

    [Fact]
    public async Task FicheDepot_QuandLeSlugEstInconnu_Repond404()
    {
        using var response = await CreateClient().GetAsync("/en/repos/depot-fantome", CancellationToken.None);

        // Un 200 ferait indexer des pages fantômes par les moteurs de recherche.
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task FicheDepot_QuandLeSlugEstInconnu_RepondCommeManDb()
    {
        using var response = await CreateClient().GetAsync("/en/repos/depot-fantome", CancellationToken.None);

        var html = await response.Content.ReadAsStringAsync(CancellationToken.None);
        html.ShouldContain("$</span> man depot-fantome");
        html.ShouldContain("No manual entry for depot-fantome");
    }

    [Fact]
    public async Task RouteInconnue_RepondCommeUnCdVersUnDossierAbsent()
    {
        using var response = await CreateClient().GetAsync("/en/nimporte-quoi", CancellationToken.None);

        var html = await response.Content.ReadAsStringAsync(CancellationToken.None);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        html.ShouldContain("bash: cd: /nimporte-quoi: No such file or directory");
        html.ShouldContain("class=\"cli__form\"");
    }

    [Fact]
    public async Task APropos_RepondCommeFinger()
    {
        var html = await CreateClient().GetStringAsync("/en/about", CancellationToken.None);

        // L'en-tête de finger reste en anglais, comme le motd ; le plan est traduit (ADR-0015).
        html.ShouldContain("~</span>$</span> finger drangoht");
        html.ShouldContain("Login: drangoht");
        html.ShouldContain("Directory: /home/drangoht");
        html.ShouldContain("Shell: /bin/bash");
        html.ShouldContain("Plan:");
        html.ShouldContain("href=\"https://github.com/drangoht\"");
        html.ShouldContain("class=\"cli__form\"");
    }

    [Fact]
    public async Task FicheDepot_EstAtteignableQuelleQueSoitLaCasseDuSlug()
    {
        using var response = await CreateClient().GetAsync("/en/repos/Algorithme-de-Huffman", CancellationToken.None);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RouteInconnue_Repond404()
    {
        using var response = await CreateClient().GetAsync("/nimporte-quoi", CancellationToken.None);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Health_RepondSansDependreDeGitHub()
    {
        using var response = await CreateClient().GetAsync("/health", CancellationToken.None);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task APropos_EstAccessible()
    {
        using var response = await CreateClient().GetAsync("/en/about", CancellationToken.None);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Reponses_PortentLesEntetesDeSecuriteAttendus()
    {
        using var response = await CreateClient().GetAsync("/en/", CancellationToken.None);

        response.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");
        response.Headers.Contains("Referrer-Policy").ShouldBeTrue();
        // Aucune page du site n'est encadrée, pas même par lui-même.
        response.Headers.GetValues("X-Frame-Options").ShouldContain("DENY");
    }

    [Theory]
    [InlineData("/en/")]
    [InlineData("/en/repos/algorithme-de-huffman")]
    [InlineData("/en/about")]
    public async Task LesPages_RepondentAUneRequeteHead(string chemin)
    {
        // Les services de supervision sondent en HEAD : une page qui n'y répond pas
        // passe pour hors ligne alors qu'elle est servie normalement en GET.
        using var requete = new HttpRequestMessage(HttpMethod.Head, chemin);

        using var response = await CreateClient().SendAsync(requete, CancellationToken.None);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}

/// <summary>Partage une seule instance du site entre les tests de la classe.</summary>
public sealed class SiteFactoryFixture : IDisposable
{
    internal SiteFactory Factory { get; } = new();

    public void Dispose() => Factory.Dispose();
}
