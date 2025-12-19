using System.Reflection;
using Markdown2Pdf;
using Markdown2Pdf.Options;
using M2X.Core;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PuppeteerSharp;

namespace M2P.Infrastructure;

public class PdfGenerator(string sourceDir, string title, string? coverPdfPath, bool keepTempFiles)
{
    private readonly string _sourceDir = Path.GetFullPath(sourceDir);
    private readonly string _outputFile = $"{title}.pdf";

    // Persistent cache for Chromium (survives app restarts)
    private static readonly string ChromiumCacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "M2P", "chromium");

    // Header/footer styles (must be inline - Chromium PDF headers/footers don't support external CSS)
    private const string HeaderStyle = "font-size: 9px; width: 100%; display: flex; justify-content: space-between; align-items: center; color: #666; padding: 5px 20px;";
    private const string FooterStyle = "font-size: 8px; width: 100%; display: flex; justify-content: space-between; align-items: center; color: #666; padding: 5px 20px;";
    private const string PageNumberStyle = "display: inline-flex; justify-content: center; align-items: center; width: 24px; height: 24px; background-color: #00a5a5; color: white; border-radius: 50%; font-weight: bold;";
    private const string HeaderTitleStyle = "color: #1a3a5c; font-style: italic;";

    public async Task GenerateAsync()
    {
        var mdFiles = MarkdownFileScanner.ScanForMarkdownFiles(_sourceDir);
        if (mdFiles.Length == 0) return;

        var outputPath = Path.Combine(_sourceDir, _outputFile);
        MarkdownFileScanner.CleanupPreviousOutput(outputPath, _outputFile);

        // Ensure Chromium is downloaded to persistent cache
        var chromePath = await EnsureChromiumAsync();

        // Extract CSS to temp file for Markdown2Pdf Theme option
        var cssPath = await ExtractCssAsync();

        Console.WriteLine("\nGenerating PDF...");

        var options = new Markdown2PdfOptions
        {
            ChromePath = chromePath,
            DocumentTitle = title,
            KeepHtml = keepTempFiles,
            Format = PuppeteerSharp.Media.PaperFormat.A4,
            Theme = Theme.Custom(cssPath),
            MarginOptions = new MarginOptions
            {
                Top = "18mm",
                Bottom = "18mm",
                Left = "15mm",
                Right = "15mm"
            },
            ModuleOptions = ModuleOptions.Remote, // Use CDN for Mermaid, MathJax, etc.
            HeaderHtml = $"<div style=\"{HeaderStyle}\"><span style=\"{HeaderTitleStyle}\">{title}</span><img src=\"{GetLogoData()}\" style=\"height: 20px;\" /></div>",
            FooterHtml = $"<div style=\"{FooterStyle}\"><span style=\"{PageNumberStyle}\"><span class=\"pageNumber\"></span></span><span>Technology Partner - 55 rue de Luxembourg L-4391 Pontpierre – 2023©</span><span></span></div>"
        };

        try
        {
            var converter = new Markdown2PdfConverter(options);
            var contentPdfPath = outputPath;

            // Check if we have a cover page to prepend
            var hasCoverPage = !string.IsNullOrEmpty(coverPdfPath) && File.Exists(coverPdfPath);
            if (hasCoverPage)
                contentPdfPath = Path.Combine(_sourceDir, "_content.pdf");

            await converter.Convert(mdFiles, contentPdfPath);

            if (hasCoverPage)
            {
                Console.WriteLine("\tAdding cover page...");
                try
                {
                    MergePdfs(coverPdfPath!, contentPdfPath, outputPath);
                    // Cleanup temp content file only if merge succeeded
                    File.Delete(contentPdfPath);
                }
                catch (Exception mergeEx)
                {
                    await Console.Error.WriteLineAsync($"\tCover page merge failed: {mergeEx.Message}");
                    // If merge failed, rename content to output
                    if (File.Exists(contentPdfPath))
                        File.Move(contentPdfPath, outputPath, overwrite: true);
                }
            }

            Console.WriteLine($"\nPDF generated successfully: {outputPath}");
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"\nPDF generation failed: {ex.Message}");
        }
    }

    private static async Task<string> EnsureChromiumAsync()
    {
        var browserFetcher = new BrowserFetcher(new BrowserFetcherOptions
        {
            Path = ChromiumCacheDir
        });

        // Check if already downloaded
        var installedBrowser = browserFetcher.GetInstalledBrowsers().FirstOrDefault();
        if (installedBrowser is not null)
        {
            return installedBrowser.GetExecutablePath();
        }

        // Download Chromium to persistent cache
        Console.WriteLine("Downloading Chromium (first run only)...");
        var downloadedBrowser = await browserFetcher.DownloadAsync();
        Console.WriteLine("Chromium downloaded successfully.");

        return downloadedBrowser.GetExecutablePath();
    }

    private static async Task<string> ExtractCssAsync()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames().First(n => n.EndsWith("pdf-styles.css"));

        var tempPath = Path.Combine(Path.GetTempPath(), "m2p-styles.css");
        await using var stream = assembly.GetManifestResourceStream(resourceName)!;
        await using var fs = File.Create(tempPath);
        await stream.CopyToAsync(fs);

        return tempPath;
    }

    private static void MergePdfs(string coverPath, string contentPath, string outputPath)
    {
        using var outputDocument = new PdfDocument();
        using var coverDocument = PdfReader.Open(coverPath, PdfDocumentOpenMode.Import);
        using var contentDocument = PdfReader.Open(contentPath, PdfDocumentOpenMode.Import);

        switch (coverDocument.PageCount)
        {
            // Cover PDF must be 1 or 2 pages
            case > 2:
                throw new ArgumentException($"Cover PDF must have 1 or 2 pages, but has {coverDocument.PageCount}");
            // If cover PDF has 2 pages, treat as front cover + back cover with content in middle
            case 2:
            {
                // Front cover (first page)
                outputDocument.AddPage(coverDocument.Pages[0]);

                // Content pages
                foreach (var page in contentDocument.Pages)
                    outputDocument.AddPage(page);

                // Back cover (second page)
                outputDocument.AddPage(coverDocument.Pages[1]);
                break;
            }
            default:
            {
                // Single page cover: prepend cover page
                outputDocument.AddPage(coverDocument.Pages[0]);

                foreach (var page in contentDocument.Pages)
                    outputDocument.AddPage(page);
                break;
            }
        }

        outputDocument.Save(outputPath);
    }

    private static string GetLogoData()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames().First(n => n.EndsWith("tp-logo.png"));
        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        var base64 = Convert.ToBase64String(ms.ToArray());
        return $"data:image/png;base64,{base64}";
    }
}
