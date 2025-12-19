using Markdown2Pdf;
using Markdown2Pdf.Options;
using M2X.Core;

namespace M2P.Infrastructure;

public class PdfGenerator(string sourceDir, string outputFile, bool keepTempFiles)
{
    private readonly string _sourceDir = Path.GetFullPath(sourceDir);

    public async Task GenerateAsync()
    {
        var mdFiles = MarkdownFileScanner.ScanForMarkdownFiles(_sourceDir);
        if (mdFiles.Length == 0) return;

        var outputPath = Path.Combine(_sourceDir, outputFile);
        MarkdownFileScanner.CleanupPreviousOutput(outputPath, outputFile);

        Console.WriteLine("\nGenerating PDF (this may take a moment on first run while Chromium downloads)...");

        var options = new Markdown2PdfOptions
        {
            DocumentTitle = Path.GetFileNameWithoutExtension(outputFile),
            KeepHtml = keepTempFiles,
            MarginOptions = new MarginOptions
            {
                Top = "15mm",
                Bottom = "15mm",
                Left = "15mm",
                Right = "15mm"
            },
            ModuleOptions = ModuleOptions.Remote // Use CDN for Mermaid, MathJax, etc.
        };

        try
        {
            var converter = new Markdown2PdfConverter(options);
            var resultPath = await converter.Convert(mdFiles, outputPath);

            Console.WriteLine($"\nPDF generated successfully: {resultPath}");
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"\nPDF generation failed: {ex.Message}");
        }
    }
}
