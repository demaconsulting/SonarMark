## FileAssert

This document describes the integration and usage design for the `FileAssert` OTS software item.

### Purpose

FileAssert (`DemaConsulting.FileAssert`) is chosen to assert that generated documents and build outputs exist
and contain the expected content. It provides the pipeline output assertions that turn document generation and
build steps into verifiable evidence for OTS tool outputs that the tools' own self-validation (where present)
does not cover.

### Features Used

- File existence, count, and size assertions
- Text content assertions (the SonarScanner `report-task.txt` file and the SBOM entries of the package)
- XML structure assertions (the SVG views that SysML2Tools renders)
- PDF metadata, page-count, and text content assertions (the documents that PrintMark compiles)
- Zip archive entry assertions (the SBOMs that SbomMark embeds in the package)
- Built-in self-validation suite (`--validate`)

### Integration Pattern

FileAssert is consumed as a dotnet tool restored from the tool manifest. The tests are defined in
`.fileassert.yaml` and tagged by group; each CI step runs one group with
`dotnet fileassert --results <file>.trx <tag>` and records the results for ReqStream:

- The build job asserts the SonarScanner `report-task.txt` file after the analysis (`sonarscanner` tag) and
  the SBOM entries of the package after `dotnet pack` (`sbommark` tag).
- The build-docs job asserts each PDF document after PrintMark compiles it (the `build-notes`, `code-quality`,
  `code-review`, `design`, `verification`, and `user-guide` tags); the `design` group also asserts the SVG
  views that SysML2Tools renders.
- The `requirements` group asserts the Requirements and Trace Matrix PDFs twice: after ReqStream pass 1, whose result
  is evidence for the PrintMark requirement that the pass 2 `reqstream --enforce` consumes, and again after pass 2
  to validate the final documents.

Tool qualification evidence is produced in the build-docs job by
`dotnet fileassert --validate --results artifacts/fileassert-self-validation.trx`. Each invocation is a single
process call with no persistent state.
