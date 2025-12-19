using System.CommandLine;
using M2X.Core;
using PdfGenerator = M2P.Infrastructure.PdfGenerator;

var inputFolderOption = new Option<DirectoryInfo>("--input-folder", "-i")
{
    Description = "Source folder containing markdown files",
    Required = true
};

var titleOption = new Option<string?>("--title", "-t")
{
    Description = "Document title, without file extension (used for output filename and header, default: input folder name)"
};

var coverOption = new Option<FileInfo?>("--cover", "-c")
{
    Description = "Cover page PDF file to prepend"
};

var keepTempFilesOption = new Option<bool>("--keep-temp", "-k")
{
    Description = "Keep temporary files after generation",
    DefaultValueFactory = _ => false
};

var rootCommand = new RootCommand("Generates a PDF from documentation markdown files")
{
    inputFolderOption,
    titleOption,
    coverOption,
    keepTempFilesOption
};

rootCommand.SetAction(async (parseResult, _) =>
{
    var inputFolder = parseResult.GetValue(inputFolderOption)!;
    var title = parseResult.GetValue(titleOption) ?? inputFolder.Name;
    var cover = parseResult.GetValue(coverOption);
    var keepTempFiles = parseResult.GetValue(keepTempFilesOption);

    using var logger = new AppLogger("M2P", new Dictionary<string, string?>
    {
        ["input-folder"] = inputFolder.FullName,
        ["title"] = title,
        ["cover"] = cover?.FullName,
        ["keep-temp"] = keepTempFiles.ToString()
    });

    var generator = new PdfGenerator(
        inputFolder.FullName,
        title,
        cover?.FullName,
        keepTempFiles);

    await generator.GenerateAsync();
});

return await rootCommand.Parse(args).InvokeAsync();
