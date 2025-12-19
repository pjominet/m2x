using System.CommandLine;
using M2X.Core;
using WordGenerator = M2W.Infrastructure.WordGenerator;

var inputFolderOption = new Option<DirectoryInfo>("--input-folder", "-i")
{
    Description = "Source folder containing markdown files",
    Required = true
};

var outputFileOption = new Option<string?>("--output-file", "-o")
{
    Description = "Output Word filename (default: <input-folder-name>.docx)"
};

var keepTempFilesOption = new Option<bool>("--keep-temp", "-k")
{
    Description = "Keep temporary files after generation",
    DefaultValueFactory = _ => false
};

var templateOption = new Option<FileInfo?>("--template", "-t")
{
    Description = "Custom Word template file (default: embedded company template)"
};

var rootCommand = new RootCommand("Generates a Word document from documentation markdown files")
{
    inputFolderOption,
    outputFileOption,
    keepTempFilesOption,
    templateOption
};

rootCommand.SetAction(async (parseResult, _) =>
{
    var inputFolder = parseResult.GetValue(inputFolderOption)!;
    var outputFile = parseResult.GetValue(outputFileOption) ?? $"{inputFolder.Name}.docx";
    var keepTempFiles = parseResult.GetValue(keepTempFilesOption);
    var template = parseResult.GetValue(templateOption);

    using var logger = new AppLogger("M2W", new Dictionary<string, string?>
    {
        ["input-folder"] = inputFolder.FullName,
        ["output-file"] = outputFile,
        ["keep-temp"] = keepTempFiles.ToString(),
        ["template"] = template?.FullName
    });

    var generator = new WordGenerator(
        inputFolder.FullName,
        outputFile,
        keepTempFiles,
        template?.FullName);

    await generator.GenerateAsync();
});

return await rootCommand.Parse(args).InvokeAsync();
