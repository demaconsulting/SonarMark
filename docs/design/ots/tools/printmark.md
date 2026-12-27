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
- Strict mode (`--strict`), which fails the build on errors and on the warnings that strict mode turns into errors,
  such as a broken link, a missing or unreadable picture, or a project or theme warning; some layout and content
  warnings (for example PM0004, PM0007, and PM0011) remain non-fatal warnings under `--strict` and still exit 0
- PDF/A-3u output with a tagged PDF/UA structure
- Native drawing of diagrams (Mermaid) and SVG pictures, including the SVG views that SysML2Tools renders
- Built-in self-validation suite (`--validate --results`)

### Integration Pattern

PrintMark is consumed as a dotnet tool restored from the tool manifest. Each documentation collection
(build notes, code quality, review plan, review report, design, verification, user guide, requirements,
and trace matrix) has a `printmark.yaml` project file; the build-docs job compiles each one in its own step
with:

```bash
dotnet printmark --project docs/{collection}/printmark.yaml --strict \
  --meta version=<version> --meta date=<yyyy-MM-dd> \
  --output "docs/generated/SonarMark {Document}.pdf"
```

The output file name is given on the command line because the project files do not set `output`, and the
version and date of the build are given as metadata overrides. Paths in a project file are relative to the
folder of the project file. Tool qualification evidence is produced in the CI build-docs job, before the first
document is compiled, by `dotnet printmark --validate --results artifacts/printmark-self-validation.trx`; the
FileAssert assertions on each generated PDF add the evidence that the documents of this repository were
compiled. The requirements and trace matrix collections are compiled in two passes, because the evidence for
them exists only after they are compiled: pass 1 compiles them from the evidence generated so far and FileAssert
asserts the PDFs, then ReqStream `--enforce` consumes that evidence and the two collections are compiled and
asserted again. Each invocation is a single process call with no persistent state.
