# OTS Software Items

This section provides the verification evidence for each Off-The-Shelf (OTS) software item
used by SonarMark. Each OTS item is verified according to its category:

- **Runtime OTS items** ship with the tool and are verified by SonarMark tests that exercise their
  required features within the SonarMark context
- **OTS tools** never ship and are verified by the evidence they produce in CI: their own
  self-validation results (where the tool supports `--validate`), FileAssert assertions on the
  outputs they produce, or, for a test framework such as xUnit, the test run itself

Vendor test results and published compliance reports are not used; internal OTS design is out of scope.

## Runtime OTS Items

- TestResults (*test-results.md*) — test-result model and TRX/JUnit serializer
- HelpCards (*help-cards.md*) — built-in help library

## OTS Tools

The verification evidence of the OTS tools is in `ots/tools/`:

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
