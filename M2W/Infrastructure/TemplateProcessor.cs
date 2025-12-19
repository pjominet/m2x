using System.Reflection;
using DocSharp.Markdown;
using DocumentFormat.OpenXml.Packaging;

namespace M2W.Infrastructure;

public class TemplateProcessor(string? templatePath)
{
    private const string EmbeddedTemplateName = "template_tp.docx";

    public bool HasTemplate => templatePath is not null || HasEmbeddedTemplate();

    public async Task GenerateFromTemplateAsync(string markdown, string outputPath, string imagesBaseUri)
    {
        Console.WriteLine("Using company template...");

        await CopyTemplateToOutputAsync(outputPath);

        using var doc = WordprocessingDocument.Open(outputPath, true);
        var body = doc.MainDocumentPart?.Document?.Body
            ?? throw new InvalidOperationException("Template document body not found");

        var converter = new MarkdownConverter
        {
            ImagesBaseUri = imagesBaseUri
        };

        converter.AppendToDocument(MarkdownSource.FromMarkdownString(markdown), doc);
        doc.MainDocumentPart?.Document?.Save();
    }

    public static void GenerateWithoutTemplate(string markdown, string outputPath, string imagesBaseUri)
    {
        var converter = new MarkdownConverter
        {
            ImagesBaseUri = imagesBaseUri
        };
        converter.ToDocx(MarkdownSource.FromMarkdownString(markdown), outputPath);
    }

    private static bool HasEmbeddedTemplate()
    {
        var assembly = Assembly.GetExecutingAssembly();
        return assembly.GetManifestResourceNames()
            .Any(n => n.EndsWith(EmbeddedTemplateName));
    }

    private async Task CopyTemplateToOutputAsync(string outputPath)
    {
        if (templatePath is not null)
        {
            File.Copy(templatePath, outputPath, overwrite: true);
            return;
        }

        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .First(n => n.EndsWith(EmbeddedTemplateName));

        await using var resourceStream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("Embedded template not found");

        await using var fileStream = File.Create(outputPath);
        await resourceStream.CopyToAsync(fileStream);
    }
}
