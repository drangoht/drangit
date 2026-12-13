using Drangit.Tests.Integration;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Drangit.Tests.Browser;

/// <summary>
/// Le site sur un vrai port, et le Chrome de la machine pour le parcourir (ADR-0014).
/// </summary>
/// <remarks>
/// <para>
/// Le site est celui des tests d'intégration, GitHub compris : la même doublure, les mêmes
/// deux dépôts. Seul le serveur change — Kestrel au lieu du serveur en mémoire, parce qu'un
/// navigateur ne sait pas parler à ce dernier.
/// </para>
/// <para>
/// Le navigateur est le Chrome installé, pas un Chromium téléchargé par Playwright : il est
/// présent sur le poste comme sur les machines Ubuntu de GitHub, et rien n'est à installer.
/// </para>
/// </remarks>
public sealed class BrowserSite : IAsyncLifetime
{
    private readonly SiteFactory _factory = new() { ServesStaticFiles = true };
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    /// <summary>L'adresse du site.</summary>
    public Uri Home { get; private set; } = new("http://localhost/");

    /// <summary>Ouvre une page neuve, sans historique ni stockage d'un parcours précédent.</summary>
    public async Task<IPage> OpenAsync(string path = "/fr/")
    {
        // Le navigateur n'existe qu'une fois la fixture initialisée : xUnit le garantit avant
        // le premier test de la classe.
        var context = await _browser!.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync(new Uri(Home, path).ToString());

        return page;
    }

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        _factory.UseKestrel(0);
        _factory.StartServer();

        var addresses = _factory.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>();
        Home = new Uri(addresses.Addresses.First());

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "chrome" });
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
        await _factory.DisposeAsync();
    }
}
