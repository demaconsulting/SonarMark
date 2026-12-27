## PrintMark Verification

This document provides the verification evidence for the `PrintMark` OTS software item.

### Required Functionality

DemaConsulting.PrintMark.Tool compiles the Markdown source of each documentation collection directly to a
PDF document as part of the documentation build pipeline, carrying the document metadata and content, and
draws the diagrams and pictures referenced by the Markdown into the PDF.

### Verification Approach

PrintMark is verified by two layers of evidence from the CI build-docs job. First, before the first document
is compiled, the job runs `dotnet printmark --validate --results artifacts/printmark-self-validation.trx`,
which exercises the built-in self-validation suite and records the results for ReqStream.

Second, each documentation collection is compiled with `--strict`, which fails the build on errors and on the warnings
that strict mode turns into errors, such as a broken link, a missing or unreadable picture, or a project or theme
warning, and writes no PDF; some layout and content warnings (for example PM0004, PM0007, and PM0011) remain non-fatal
warnings under `--strict` and still exit 0. A FileAssert assertion then runs on each generated PDF: it checks that the
file exists, carries the expected title, author, and subject metadata, has the minimum page count, and includes the
expected text. For the design and user guide PDFs it also checks that the text contains no `[Image:` placeholder, which
PrintMark writes for a diagram or picture it cannot find or read. A passing pipeline run for all scenarios constitutes
evidence that the requirements are satisfied. Seven of the nine assertions (Build Notes, Code Quality, Review Plan,
Review Report, Design, Verification, and User Guide) run before ReqStream. The Requirements and Trace Matrix PDFs are
compiled in two passes: pass 1 compiles them from the evidence generated so far and FileAssert asserts them, ReqStream
`--enforce` then consumes that result together with the other evidence, and pass 2 compiles and asserts the final
documents again.

### Test Scenarios

#### PrintMark_CompileSample

**Scenario**: Self-validation compiles a built-in Markdown sample into a PDF file.

**Expected**: The file starts with the PDF signature, has at least one page, no warning is raised, and the
test passes.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_BuildNotesPdf

**Scenario**: FileAssert asserts the build-notes PDF file exists, carries the expected metadata, contains
at least one page, and includes expected document content, including the SBOM section ("Dependency Report"
and a shipped component).

**Expected**: FileAssert exits 0 for the build-notes PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_CodeQualityPdf

**Scenario**: FileAssert asserts the code-quality PDF file exists, carries the expected metadata, contains
at least one page, and includes expected document content.

**Expected**: FileAssert exits 0 for the code-quality PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_ReviewPlanPdf

**Scenario**: FileAssert asserts the review plan PDF file exists, carries the expected metadata, contains
at least one page, and includes expected document content.

**Expected**: FileAssert exits 0 for the review plan PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_ReviewReportPdf

**Scenario**: FileAssert asserts the review report PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content.

**Expected**: FileAssert exits 0 for the review report PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_DesignPdf

**Scenario**: FileAssert asserts the design document PDF file exists, carries the expected metadata,
contains at least three pages, includes expected document content, and contains no placeholder for a
diagram that PrintMark could not find or read.

**Expected**: FileAssert exits 0 for the design PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`, `SonarMark-OTS-PrintMark-Diagrams`.

#### PrintMark_VerificationPdf

**Scenario**: FileAssert asserts the verification PDF file exists, carries the expected metadata, contains
at least three pages, and includes expected verification document content.

**Expected**: FileAssert exits 0 for the verification PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_UserGuidePdf

**Scenario**: FileAssert asserts the user guide PDF file exists, carries the expected metadata, contains at
least three pages, includes expected document content, and contains no placeholder for a picture that
PrintMark could not find or read.

**Expected**: FileAssert exits 0 for the user guide PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`, `SonarMark-OTS-PrintMark-Diagrams`.

#### PrintMark_RequirementsPdf

**Scenario**: FileAssert asserts the requirements PDF file exists, carries the expected metadata, contains at
least one page, and includes expected document content, in both passes of the requirements section.

**Expected**: FileAssert exits 0 for the requirements PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.

#### PrintMark_TraceMatrixPdf

**Scenario**: FileAssert asserts the trace matrix PDF file exists, carries the expected metadata, contains at
least one page, and includes expected document content, in both passes of the requirements section.

**Expected**: FileAssert exits 0 for the trace matrix PDF document.

**Requirement coverage**: `SonarMark-OTS-PrintMark`.
