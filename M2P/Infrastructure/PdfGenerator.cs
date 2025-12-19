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
    private const string HeaderStyle = "font-size: 9px; width: 100%; text-align: center; color: #666; padding: 10px 20px; border-bottom: 1px solid #eee;";
    private const string FooterStyle = "font-size: 9px; width: 100%; text-align: center; color: #999; padding: 10px 20px; border-top: 1px solid #eee;";

    public async Task GenerateAsync()
    {
        var mdFiles = MarkdownFileScanner.ScanForMarkdownFiles(_sourceDir);
        if (mdFiles.Length == 0) return;

        var outputPath = Path.Combine(_sourceDir, _outputFile);
        MarkdownFileScanner.CleanupPreviousOutput(outputPath, _outputFile);

        // Ensure Chromium is downloaded to persistent cache
        var chromePath = await EnsureChromiumAsync();

        // Extract CSS to temp file for Markdown2Pdf Theme option
        // var cssPath = await ExtractCssAsync();

        Console.WriteLine("\nGenerating PDF...");

        var options = new Markdown2PdfOptions
        {
            ChromePath = chromePath,
            DocumentTitle = title,
            KeepHtml = keepTempFiles,
            Format = PuppeteerSharp.Media.PaperFormat.A4,
            // Theme = Theme.Custom(cssPath),
            MarginOptions = new MarginOptions
            {
                Top = "18mm",
                Bottom = "18mm",
                Left = "15mm",
                Right = "15mm"
            },
            ModuleOptions = ModuleOptions.Remote, // Use CDN for Mermaid, MathJax, etc.
            HeaderHtml = $"<div style=\"{HeaderStyle}\">{title}</div>",
            FooterHtml = $"<div style=\"{FooterStyle}\">Page <span class=\"pageNumber\"></span> of <span class=\"totalPages\"></span></div>"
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
        
        // Add cover page(s)
        using var coverDocument = PdfReader.Open(coverPath, PdfDocumentOpenMode.Import);
        foreach (var page in coverDocument.Pages)
            outputDocument.AddPage(page);

        // Add content pages
        using var contentDocument = PdfReader.Open(contentPath, PdfDocumentOpenMode.Import);
        foreach (var page in contentDocument.Pages)
            outputDocument.AddPage(page);

        outputDocument.Save(outputPath);
    }
}
