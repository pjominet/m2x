using System.Reflection;
using DocSharp.Markdown;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace M2W.Infrastructure;

public class TemplateProcessor(string? templatePath)
{
    private const string EmbeddedTemplateName = "template_tp.docx";

    public bool HasTemplate => templatePath is not null || HasEmbeddedTemplate();

    public async Task GenerateFromTemplateAsync(string markdown, string outputPath, string imagesBaseUri)
    {
        Console.WriteLine("Using company template with cover pages...");

        // Copy template to output
        await CopyTemplateToOutputAsync(outputPath);

        // Generate Markdown content to a temporary document
        var tempPath = outputPath + ".tmp";
        try
        {
            var converter = new MarkdownConverter
            {
                ImagesBaseUri = imagesBaseUri
            };
            converter.ToDocx(MarkdownSource.FromMarkdownString(markdown), tempPath);

            // Insert generated content between cover pages
            InsertContentBetweenCovers(outputPath, tempPath);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }

    public static void GenerateWithoutTemplate(string markdown, string outputPath, string imagesBaseUri)
    {
        var converter = new MarkdownConverter
        {
            ImagesBaseUri = imagesBaseUri
        };
        converter.ToDocx(MarkdownSource.FromMarkdownString(markdown), outputPath);
    }

    private static void InsertContentBetweenCovers(string templatePath, string contentPath)
    {
        using var contentDoc = WordprocessingDocument.Open(contentPath, false);
        using var templateDoc = WordprocessingDocument.Open(templatePath, true);

        var templateBody = templateDoc.MainDocumentPart?.Document.Body;
        var contentBody = contentDoc.MainDocumentPart?.Document.Body;

        if (templateBody is null || contentBody is null)
            throw new InvalidOperationException("Document body not found");

        // Find insertion point - look for paragraph containing section break (end of cover page)
        // or use the second-to-last element (before end cover)
        var insertionPoint = (
            from p in templateBody.Elements<Paragraph>()
            where p.Descendants<SectionProperties>().Any()
            select p.NextSibling()).FirstOrDefault();

        // Find paragraph with section properties (section break)

        // If no section break found, insert before the last element (end cover)
        insertionPoint ??= templateBody.LastChild;

        // Copy all content from generated document
        var contentElements = contentBody.ChildElements.ToList();
        foreach (var clonedElement in contentElements.Select(element => element.CloneNode(true)))
        {
            if (insertionPoint is not null)
                templateBody.InsertBefore(clonedElement, insertionPoint);
            else templateBody.AppendChild(clonedElement);
        }

        // Copy images/media from content document to template
        CopyMediaParts(contentDoc, templateDoc);

        templateDoc.MainDocumentPart?.Document.Save();
        Console.WriteLine("Content inserted between cover pages");
    }

    private static void CopyMediaParts(WordprocessingDocument source, WordprocessingDocument target)
    {
        var sourceMainPart = source.MainDocumentPart;
        var targetMainPart = target.MainDocumentPart;

        if (sourceMainPart is null || targetMainPart is null)
            return;

        foreach (var imagePart in sourceMainPart.ImageParts)
        {
            var sourceRelId = sourceMainPart.GetIdOfPart(imagePart);

            using var stream = imagePart.GetStream();
            var newImagePart = targetMainPart.AddImagePart(imagePart.ContentType);
            stream.CopyTo(newImagePart.GetStream(FileMode.Create));

            var targetRelId = targetMainPart.GetIdOfPart(newImagePart);

            // Update relationship IDs in the document
            foreach (var drawing in targetMainPart.Document?.Descendants<DocumentFormat.OpenXml.Drawing.Blip>() ?? [])
            {
                if (drawing.Embed?.Value == sourceRelId)
                    drawing.Embed = targetRelId;
            }
        }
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

    private static bool HasEmbeddedTemplate()
    {
        var assembly = Assembly.GetExecutingAssembly();
        return assembly.GetManifestResourceNames()
            .Any(n => n.EndsWith(EmbeddedTemplateName));
    }
}
