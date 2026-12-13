using System.Globalization;
using System.Text;
using Drangit.Web.Repositories;

namespace Drangit.Web.Components;

/// <summary>Les options de <c>ls</c> qu'un dossier de dépôt comprend (ADR-0016).</summary>
[Flags]
public enum LsOptions
{
    /// <summary><c>ls</c> : les noms visibles, côte à côte.</summary>
    None = 0,

    /// <summary><c>-a</c> : les fichiers cachés aussi, « . » et « .. » compris.</summary>
    All = 1,

    /// <summary><c>-l</c> : une ligne par entrée, droits, taille et date compris.</summary>
    LongFormat = 2,
}

/// <summary>Nature d'une entrée de dossier, telle que la première lettre des droits la dit.</summary>
public enum DirectoryEntryKind
{
    /// <summary>Un dossier : <c>d</c>.</summary>
    Directory,

    /// <summary>Un fichier ordinaire : <c>-</c>.</summary>
    File,

    /// <summary>Un lien symbolique : <c>l</c>.</summary>
    Symlink,
}

/// <summary>Une ligne de « ls -la » dans le dossier d'un dépôt.</summary>
/// <param name="Name">Nom de l'entrée.</param>
/// <param name="Kind">Dossier, fichier ou lien.</param>
/// <param name="Size">Taille en octets : un bloc pour un dossier, le contenu pour un fichier, la cible pour un lien.</param>
/// <param name="Target">Ce vers quoi pointe un lien.</param>
public sealed record DirectoryEntry(string Name, DirectoryEntryKind Kind, int Size, string? Target = null);

/// <summary>
/// Le dossier virtuel d'un dépôt (ADR-0012) : ce que le catalogue sait de lui, présenté comme
/// des fichiers.
/// </summary>
/// <remarks>
/// Rien de ce qui est montré ici n'est inventé, et rien n'est demandé à GitHub : la description
/// devient un README, la licence un fichier LICENSE, l'adresse de clone un <c>.git/config</c>,
/// la démo un lien, les captures un dossier. Le dossier existe donc aussi quand l'API se tait.
/// </remarks>
public static class RepositoryDirectory
{
    private const int BlockSize = 4096;

    /// <summary>Les entrées de « ls -la », dans l'ordre d'une locale Debian.</summary>
    public static IReadOnlyList<DirectoryEntry> EntriesOf(Repository repository, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var entries = new List<DirectoryEntry>
        {
            new(".git", DirectoryEntryKind.Directory, BlockSize),
            File("README.md", ReadmeOf(repository, culture)),
        };

        if (LicenseOf(repository) is { } license)
        {
            entries.Add(File("LICENSE", license));
        }

        if (repository.HomepageUrl is { } demo)
        {
            entries.Add(new DirectoryEntry("demo", DirectoryEntryKind.Symlink, demo.OriginalString.Length, demo.OriginalString));
        }

        if (repository.Screenshots.Count > 0)
        {
            entries.Add(new DirectoryEntry("screenshots", DirectoryEntryKind.Directory, BlockSize));
        }

        return
        [
            new(".", DirectoryEntryKind.Directory, BlockSize),
            new("..", DirectoryEntryKind.Directory, BlockSize),
            .. entries.OrderBy(entry => entry.Name.TrimStart('.'), StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>Le README : le nom en titre, la description dans la langue, puis les sujets.</summary>
    public static string ReadmeOf(Repository repository, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var paragraphs = new List<string> { "# " + repository.Name };

        AddIfPresent(paragraphs, repository.Description.For(culture));
        AddIfPresent(paragraphs, repository.LongDescription.For(culture));

        if (repository.Topics.Count > 0)
        {
            paragraphs.Add(string.Join(' ', repository.Topics.Select(topic => "#" + topic)));
        }

        return string.Join("\n\n", paragraphs);
    }

    /// <summary>La licence, par son identifiant SPDX : c'est tout ce que GitHub en dit.</summary>
    public static string? LicenseOf(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        return repository.License is { } license ? "SPDX-License-Identifier: " + license : null;
    }

    /// <summary>Le <c>.git/config</c> d'un clone : où est l'origine.</summary>
    public static string GitConfigOf(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        return $"""
            [core]
            	repositoryformatversion = 0
            	filemode = true
            	bare = false
            	logallrefupdates = true
            [remote "origin"]
            	url = {repository.HtmlUrl.OriginalString.TrimEnd('/')}.git
            	fetch = +refs/heads/*:refs/remotes/origin/*
            """.ReplaceLineEndings("\n");
    }

    /// <summary>Les fichiers du dossier <c>screenshots</c>, nommés d'après l'adresse des captures.</summary>
    public static IReadOnlyList<string> ScreenshotFilesOf(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        return
        [
            .. repository.Screenshots.Select((screenshot, index) =>
                Path.GetFileName(screenshot.Url.AbsolutePath) is { Length: > 0 } name
                    ? name
                    : string.Create(CultureInfo.InvariantCulture, $"screenshot-{index + 1}.png")),
        ];
    }

    /// <summary>
    /// Ce qu'écrit <c>tree</c> : sans les fichiers cachés, un lien compté parmi les fichiers,
    /// et le décompte final accordé.
    /// </summary>
    public static string TreeOf(Repository repository, CultureInfo culture)
    {
        var visible = EntriesOf(repository, culture).Where(entry => !entry.Name.StartsWith('.')).ToList();
        var lines = new StringBuilder(".\n");
        var directories = 0;
        var files = 0;

        for (var index = 0; index < visible.Count; index++)
        {
            var entry = visible[index];
            var last = index == visible.Count - 1;

            lines.Append(last ? "└── " : "├── ").Append(entry.Name);

            if (entry.Target is { } target)
            {
                lines.Append(" -> ").Append(target);
            }

            lines.Append('\n');

            if (entry.Kind == DirectoryEntryKind.Directory)
            {
                directories++;

                // Le seul dossier visible d'un dépôt est celui des captures.
                var children = ScreenshotFilesOf(repository);

                for (var child = 0; child < children.Count; child++)
                {
                    lines.Append(last ? "    " : "│   ")
                        .Append(child == children.Count - 1 ? "└── " : "├── ")
                        .Append(children[child])
                        .Append('\n');
                    files++;
                }
            }
            else
            {
                files++;
            }
        }

        return lines
            .Append('\n')
            .Append(Count(directories, "directory", "directories"))
            .Append(", ")
            .Append(Count(files, "file", "files"))
            .ToString();
    }

    private static DirectoryEntry File(string name, string content) =>
        new(name, DirectoryEntryKind.File, Encoding.UTF8.GetByteCount(content + "\n"));

    private static void AddIfPresent(List<string> paragraphs, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            paragraphs.Add(text.Trim());
        }
    }

    private static string Count(int count, string singular, string plural) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? singular : plural)}");
}
