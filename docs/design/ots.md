# OTS Software Items

This section describes the integration and usage design for each Off-The-Shelf (OTS) software item
used by SonarMark. OTS items are independently developed and separately released components;
their internal design is outside the scope of this document. Each item's entry covers why it was
chosen, which features are used, and how it is integrated.

## Runtime OTS Items

Runtime OTS items are linked into the tool and ship with it. They are parts of the system in
`docs/sysml2/model/ots.sysml`, and each unit that uses one declares a dependency on it:

- TestResults (*test-results.md*) — test-result model and TRX/JUnit serializer, used by `Validation`
- HelpCards (*help-cards.md*) — built-in help library, used by `HelpCommand`

## OTS Tools

OTS tools build, test, and document the tool but never ship. They are parts of the `Toolchain` in
`docs/sysml2/model/tools.sysml`, and their design documents are in `ots/tools/`:

![OTS Tools](ToolchainView.svg)

- BuildMark (*buildmark.md*) — build-notes documentation tool
- CanvasNet (*canvasnet.md*) — diagram and image rendering tool
- FileAssert (*fileassert.md*) — document assertion tool
- LintMark (*lintmark.md*) — Markdown lint and auto-fix tool
- Pandoc (*pandoc.md*) — Markdown-to-HTML conversion tool
- ReqStream (*reqstream.md*) — requirements traceability tool
- ReviewMark (*reviewmark.md*) — file review enforcement tool
- SarifMark (*sarifmark.md*) — SARIF report conversion tool
- SbomMark (*sbommark.md*) — package SBOM generation and checking tool
- SonarScanner (*sonarscanner.md*) — SonarCloud static analysis submission tool
- SysML2Tools (*sysml2tools.md*) — architecture model validation and diagram rendering tool
- TextLint (*textlint.md*) — spell-checking tool
- VersionMark (*versionmark.md*) — tool-version documentation tool
- WeasyPrint (*weasyprint.md*) — HTML-to-PDF conversion tool
- xUnit (*xunit.md*) — unit-testing framework
- YamlLint (*yamllint.md*) — YAML lint and auto-fix tool

SonarMark itself is not an OTS tool: CI reports on this repository's own SonarCloud analysis with the
SonarMark built and validated in the same run, never with a pinned release.
