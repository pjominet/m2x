using M2X.Core;

namespace M2W.Infrastructure;

public class WordGenerator(string sourceDir, string outputFile, bool keepTempFiles, string? templatePath = null)
{
    private readonly string _sourceDir = Path.GetFullPath(sourceDir);
    private readonly TemplateProcessor _templateProcessor = new(templatePath);

    public async Task GenerateAsync()
    {
        var mdFiles = MarkdownFileScanner.ScanForMarkdownFiles(_sourceDir);
        if (mdFiles.Length == 0) return;

        var outputPath = Path.Combine(_sourceDir, outputFile);
        MarkdownFileScanner.CleanupPreviousOutput(outputPath, outputFile);

        // Create temp directory for Mermaid diagram images (alongside exe)
        var tempDir = Path.Combine(AppContext.BaseDirectory, "tmp", "m2w-temp");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Merge all Markdown files into one
            var combinedMarkdown = await MarkdownFileScanner.MergeMarkdownFilesAsync(mdFiles);

            // Pre-process Mermaid diagrams to PNG images
            await using var mermaidRenderer = new MermaidRenderer(tempDir);
            var processedMarkdown = await mermaidRenderer.ProcessMarkdownAsync(combinedMarkdown);

            Console.WriteLine("\nGenerating Word document...");

            if (_templateProcessor.HasTemplate)
                await _templateProcessor.GenerateFromTemplateAsync(processedMarkdown, outputPath, tempDir);
            else TemplateProcessor.GenerateWithoutTemplate(processedMarkdown, outputPath, tempDir);

            Console.WriteLine($"\nWord document generated successfully: {outputPath}");
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"\nWord document generation failed: {ex.Message}");
        }
        finally
        {
            // Clean up temp directory unless user wants to keep it
            if (!keepTempFiles && Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
