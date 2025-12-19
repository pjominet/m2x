# M2X - Markdown to Document Converters

A .NET solution containing command-line tools for converting Markdown documentation to various output formats.

## Projects

| Project      | Description                                                |
|--------------|------------------------------------------------------------|
| **M2P**      | Markdown to PDF converter                                  |
| **M2W**      | Markdown to Word (DOCX) converter                          |
| **M2X.Core** | Shared library (Mermaid rendering, file scanning, logging) |

## Features

- **Mermaid diagrams** - Rendered to images using Microsoft Edge (or Chromium fallback)
- **Multiple Markdown files** - Recursively scans folders, merges alphabetically
- **Logging** - All runs logged to `logs/` folder alongside executable
- **Company template support** (M2W) - Embedded Word template with custom styles

## Requirements

- .NET 10.0 SDK
- Microsoft Edge (recommended) or Chromium will be downloaded on first use

## Installation

Build the solution:

```bash
dotnet build
```

Publish as single-file executables:

```bash
dotnet publish M2P -c Release
dotnet publish M2W -c Release
```

---

# M2P - Markdown to PDF

Converts a folder of Markdown files into a single PDF document with optional cover page, headers, and footers.

### Usage

```bash
M2P.exe --input-folder <path> [options]
```

### Options

| Option           | Short | Description                                                                      |
|------------------|-------|----------------------------------------------------------------------------------|
| `--input-folder` | `-i`  | **Required.** Source folder containing markdown files                            |
| `--title`        | `-t`  | Document title (used for output filename and header, default: input folder name) |
| `--cover`        | `-c`  | Cover page PDF file to prepend                                                   |
| `--keep-temp`    | `-k`  | Keep temporary HTML files after generation                                       |

### Examples

**Basic usage** - uses folder name as title:
```bash
M2P.exe -i C:\Projects\MyApp\docs
```

**With custom title** - outputs `Technical Documentation.pdf` with matching header:
```bash
M2P.exe -i C:\Projects\MyApp\docs -t "Technical Documentation"
```

**With cover page**:
```bash
M2P.exe -i C:\Projects\MyApp\docs -t "Technical Documentation" -c C:\Templates\cover.pdf
```

### Page Breaks

Insert page breaks anywhere in your markdown using:
```html
<div style="page-break-after: always;"></div>
```

### PDF Features

- **A4 format** with configurable margins
- **Header** with document title on each page
- **Footer** with page numbers (Page X of Y)
- **Cover page** support (optional PDF prepended)
- **Mermaid diagrams** rendered automatically

---

# M2W - Markdown to Word

Converts a folder of Markdown files into a single Word document (.docx) using a company template.

### Usage

```bash
M2W.exe --input-folder <path> [options]
```

### Options

| Option           | Short | Description                                                    |
|------------------|-------|----------------------------------------------------------------|
| `--input-folder` | `-i`  | **Required.** Source folder containing markdown files          |
| `--output-file`  | `-o`  | Output Word filename (default: `<input-folder-name>.docx`)     |
| `--keep-temp`    | `-k`  | Keep temporary files (Mermaid PNGs) after generation           |
| `--template`     | `-t`  | Custom Word template file (default: embedded company template) |

### Example

```bash
M2W.exe -i C:\Projects\MyApp\docs -o Documentation.docx
```

With custom template:

```bash
M2W.exe -i C:\Projects\MyApp\docs -t C:\Templates\custom.docx
```

---

## Project Structure

```
M2X/
├── M2P/                            # Markdown to PDF
│   ├── Program.cs                  # CLI entry point
│   ├── Infrastructure/
│   │   └── PdfGenerator.cs         # PDF generation using Markdown2Pdf
│   └── Resources/
│       └── pdf-styles.css          # Embedded CSS for PDF styling
│
├── M2W/                            # Markdown to Word
│   ├── Program.cs                  # CLI entry point
│   ├── Infrastructure/
│   │   ├── WordGenerator.cs        # DOCX generation orchestration
│   │   └── TemplateProcessor.cs    # Template handling logic
│   └── Resources/
│       └── template_tp.docx        # Embedded company template
│
└── M2X.Core/                       # Shared library
    ├── AppLogger.cs                # Dual console/file logging
    ├── MarkdownFileScanner.cs      # File scanning and merging
    └── MermaidRenderer.cs          # Mermaid diagram to PNG rendering
```

## How It Works

1. Scans the input folder recursively for `*.md` files
2. Sorts files alphabetically and merges content
3. Renders Mermaid diagrams to PNG images (using Edge/Chromium)
4. Converts to output format:
   - **M2P**: HTML → PDF via Puppeteer Sharp
   - **M2W**: Markdown → DOCX via DocSharp.Markdown with template

## Acknowledgements

- **[Markdown2Pdf](https://github.com/Flayms/Markdown2Pdf)** by Flayms - The core library powering M2P's PDF generation
- **[DocSharp.Markdown](https://github.com/manfromarce/DocSharp)** - Markdown to DOCX conversion for M2W

## License

MIT
