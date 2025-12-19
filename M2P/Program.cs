using System.CommandLine;
using M2X.Core;
using PdfGenerator = M2P.Infrastructure.PdfGenerator;

var inputFolderOption = new Option<DirectoryInfo>("--input-folder", "-i")
{
    Description = "Source folder containing markdown files",
    Required = true
};

var outputFileOption = new Option<string?>("--output-file", "-o")
{
    Description = "Output PDF filename (default: <input-folder-name>.pdf)"
};

var keepTempFilesOption = new Option<bool>("--keep-temp", "-k")
{
    Description = "Keep temporary files after generation",
    DefaultValueFactory = _ => false
};

var rootCommand = new RootCommand("Generates a PDF from documentation markdown files")
{
    inputFolderOption,
    outputFileOption,
    keepTempFilesOption
};

rootCommand.SetAction(async (parseResult, _) =>
{
    var inputFolder = parseResult.GetValue(inputFolderOption)!;
    var outputFile = parseResult.GetValue(outputFileOption) ?? $"{inputFolder.Name}.pdf";
    var keepTempFiles = parseResult.GetValue(keepTempFilesOption);

    using var logger = new AppLogger("M2P", new Dictionary<string, string?>
    {
        ["input-folder"] = inputFolder.FullName,
        ["output-file"] = outputFile,
        ["keep-temp"] = keepTempFiles.ToString()
    });

    var generator = new PdfGenerator(
        inputFolder.FullName,
        outputFile,
        keepTempFiles);

    await generator.GenerateAsync();
});

return await rootCommand.Parse(args).InvokeAsync();
