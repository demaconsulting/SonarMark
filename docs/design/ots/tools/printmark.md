## PrintMark

This document describes the integration and usage design for the `PrintMark` OTS software item.

### Purpose

PrintMark (`DemaConsulting.PrintMark.Tool`) is chosen to compile the Markdown of each documentation
collection directly into a tagged PDF/UA and PDF/A-3u PDF document as part of the documentation build
pipeline. It needs no intermediate HTML stage, no HTML template, and no filter, and it draws Mermaid,
PlantUML, Vega-Lite, and SVG diagrams itself, so each documentation collection is delivered as a final PDF
artifact by one tool.

### Features Used

- Project-file driven compilation (`printmark.yaml` in each documentation collection folder): the ordered
  Markdown files, the cover, contents, and content parts, the metadata, and the output settings
- Shared DEMA Consulting house theme (`docs/theme/dema.theme.yaml`)
- Numbered headings and a generated table of contents
- Metadata overrides from the command line (`--meta version` and `--meta date`)
- Strict mode (`--strict`), which turns unresolved links and anchors, project, metadata, and theme
  warnings, and PDF/A findings into errors that fail the compilation
- PDF/A-3u output with a tagged PDF/UA structure
- Native drawing of diagrams (Mermaid) and SVG pictures, including the SVG views that SysML2Tools renders

### Integration Pattern

PrintMark is consumed as a dotnet tool restored from the tool manifest. Each documentation collection
(build notes, code quality, review plan, review report, design, verification, user guide, requirements,
and trace matrix) has a `printmark.yaml` project file; the build-docs job compiles each one in its own step
with `dotnet printmark --project docs/{collection}/printmark.yaml --strict` and writes the PDF into
`docs/generated/`. Paths in a project file are relative to the folder of the project file. The build does
not run the self-validation of PrintMark as evidence; the output is validated by FileAssert assertions on
the generated PDF instead, so a successful FileAssert step is the integration evidence. Each invocation is a
single process call with no persistent state.
