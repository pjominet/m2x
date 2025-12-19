namespace M2X.Core;

public static class MarkdownFileScanner
{
    public static string[] ScanForMarkdownFiles(string sourceDir)
    {
        var fullPath = Path.GetFullPath(sourceDir);
        Console.WriteLine($"Source folder: {fullPath}");

        var mdFiles = Directory.GetFiles(fullPath, "*.md", SearchOption.AllDirectories)
            .OrderBy(f => f)
            .ToArray();

        if (mdFiles.Length == 0)
        {
            Console.Error.WriteLine($"No markdown files found in {fullPath}");
            return [];
        }

        Console.WriteLine($"Found {mdFiles.Length} markdown files");

        foreach (var file in mdFiles)
        {
            var relativePath = Path.GetRelativePath(fullPath, file);
            Console.WriteLine($"\t{relativePath}");
        }

        return mdFiles;
    }

    public static void CleanupPreviousOutput(string outputPath, string outputFile)
    {
        if (!File.Exists(outputPath))
            return;

        File.Delete(outputPath);
        Console.WriteLine($"\tRemoved previous: {outputFile}");
    }

    public static async Task<string> MergeMarkdownFilesAsync(string[] mdFiles)
    {
        var parts = new List<string>();

        foreach (var file in mdFiles)
        {
            var content = await File.ReadAllTextAsync(file);
            parts.Add(content);
        }

        return string.Join("\n\n---\n\n", parts);
    }
}
