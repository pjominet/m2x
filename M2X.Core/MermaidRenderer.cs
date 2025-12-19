using System.Text.RegularExpressions;
using PuppeteerSharp;

namespace M2X.Core;

public partial class MermaidRenderer : IAsyncDisposable
{
    private IBrowser? _browser;
    private readonly string _outputDir;

    private static readonly string[] EdgePaths =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            @"Microsoft\Edge\Application\msedge.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            @"Microsoft\Edge\Application\msedge.exe")
    ];

    public MermaidRenderer(string outputDir)
    {
        _outputDir = outputDir;
        Directory.CreateDirectory(outputDir);
    }

    public async Task<string> ProcessMarkdownAsync(string markdown)
    {
        var matches = MermaidCodeBlockRegex().Matches(markdown);
        if (matches.Count == 0)
            return markdown;

        Console.WriteLine($"Found {matches.Count} Mermaid diagram(s), rendering to PNG...");

        await EnsureBrowserAsync();

        var result = markdown;
        var diagramIndex = 0;

        foreach (Match match in matches)
        {
            var mermaidCode = match.Groups[1].Value.Trim();
            var pngFileName = $"mermaid-{diagramIndex++}.png";
            var pngPath = Path.Combine(_outputDir, pngFileName);

            await RenderDiagramAsync(mermaidCode, pngPath);

            // Replace the mermaid code block with an image reference
            result = result.Replace(match.Value, $"![Diagram]({pngFileName})");
            Console.WriteLine($"\tRendered: {pngFileName}");
        }

        return result;
    }

    private async Task EnsureBrowserAsync()
    {
        if (_browser is not null)
            return;

        // Try to use Edge first (pre-installed on Windows)
        var edgePath = EdgePaths.FirstOrDefault(File.Exists);

        if (edgePath is not null)
        {
            Console.WriteLine("Using Microsoft Edge for rendering...");
            _browser = await Puppeteer.LaunchAsync(new LaunchOptions
            {
                Headless = true,
                ExecutablePath = edgePath
            });
            return;
        }

        // Edge not found, prompt user before downloading Chromium
        Console.WriteLine("Microsoft Edge not found. Chromium browser is required for Mermaid rendering.");
        Console.Write("Download Chromium (~200MB)? [y/N]: ");

        var response = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (response is not "y" and not "yes")
            throw new InvalidOperationException("Chromium is required for Mermaid diagram rendering. Aborting.");

        Console.WriteLine("Downloading Chromium...");
        var browserFetcher = new BrowserFetcher();
        await browserFetcher.DownloadAsync();

        _browser = await Puppeteer.LaunchAsync(new LaunchOptions
        {
            Headless = true
        });
    }

    private async Task RenderDiagramAsync(string mermaidCode, string outputPath)
    {
        var page = await _browser!.NewPageAsync();

        try
        {
            var html = $$"""
                <!DOCTYPE html>
                <html>
                <head>
                    <script src="https://cdn.jsdelivr.net/npm/mermaid@10/dist/mermaid.min.js"></script>
                    <style>
                        body { margin: 0; padding: 16px; background: white; }
                        #diagram { display: inline-block; }
                    </style>
                </head>
                <body>
                    <div id="diagram"></div>
                    <script>
                        mermaid.initialize({ startOnLoad: false, theme: 'default' });
                        mermaid.render('mermaid-svg', `{{mermaidCode}}`).then(result => {
                            document.getElementById('diagram').innerHTML = result.svg;
                            document.getElementById('diagram').setAttribute('data-rendered', 'true');
                        }).catch(err => {
                            document.getElementById('diagram').setAttribute('data-error', err.message);
                        });
                    </script>
                </body>
                </html>
                """;

            await page.SetContentAsync(html);

            // Wait for Mermaid to render (check for data-rendered or data-error attribute)
            await page.WaitForFunctionAsync("() => document.getElementById('diagram').hasAttribute('data-rendered') || document.getElementById('diagram').hasAttribute('data-error')", new WaitForFunctionOptions { Timeout = 30000 });

            // Check for errors
            var error = await page.EvaluateFunctionAsync<string?>("() => document.getElementById('diagram').getAttribute('data-error')");
            if (error is not null)
                throw new InvalidOperationException($"Mermaid rendering failed: {error}");

            // Screenshot the diagram container
            var diagramElement = await page.QuerySelectorAsync("#diagram");
            if (diagramElement is not null)
                await diagramElement.ScreenshotAsync(outputPath);
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }
    }

    [GeneratedRegex(@"```mermaid\s*([\s\S]*?)```", RegexOptions.Multiline)]
    private static partial Regex MermaidCodeBlockRegex();
}
