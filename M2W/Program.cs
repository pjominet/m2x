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

var useTemplateOption = new Option<bool>("--use-template", "-u")
{
    Description = "Use company template with cover pages (default: false)",
    DefaultValueFactory = _ => false
};

var templateOption = new Option<FileInfo?>("--template", "-t")
{
    Description = "Custom Word template file (only used if --use-template is set)"
};

var rootCommand = new RootCommand("Generates a Word document from documentation markdown files")
{
    inputFolderOption,
    outputFileOption,
    keepTempFilesOption,
    useTemplateOption,
    templateOption
};

rootCommand.SetAction(async (parseResult, _) =>
{
    var inputFolder = parseResult.GetValue(inputFolderOption)!;
    var outputFile = parseResult.GetValue(outputFileOption) ?? $"{inputFolder.Name}.docx";
    var keepTempFiles = parseResult.GetValue(keepTempFilesOption);
    var useTemplate = parseResult.GetValue(useTemplateOption);
    var template = parseResult.GetValue(templateOption);

    using var logger = new AppLogger("M2W", new Dictionary<string, string?>
    {
        ["input-folder"] = inputFolder.FullName,
        ["output-file"] = outputFile,
        ["keep-temp"] = keepTempFiles.ToString(),
        ["use-template"] = useTemplate.ToString(),
        ["template"] = template?.FullName
    });

    var generator = new WordGenerator(
        inputFolder.FullName,
        outputFile,
        keepTempFiles,
        useTemplate,
        template?.FullName);

    await generator.GenerateAsync();
});

return await rootCommand.Parse(args).InvokeAsync();
