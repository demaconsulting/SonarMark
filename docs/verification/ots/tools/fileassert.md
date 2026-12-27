## FileAssert Verification

This document provides the verification evidence for the `FileAssert` OTS software item.

### Required Functionality

DemaConsulting.FileAssert validates the generated documents and build outputs (PDF, SVG, text, and package
archives): it asserts that each expected file exists and checks its content - the metadata, minimum page
count, and text of each PDF, the size and XML structure of each SVG view, the text of the SonarScanner
report-task file, and the SBOM entries of the package. It provides OTS evidence for PrintMark, SonarScanner,
SbomMark, and SysML2Tools. Self-validation proves the tool itself is operational before ReqStream consumes the
results.

### Verification Approach

FileAssert is verified by two complementary layers of evidence. First, the CI build-docs job runs
`dotnet fileassert --validate --results artifacts/fileassert-self-validation.trx` after the Build Notes
through User Guide documents have been generated and before ReqStream runs, exercising FileAssert's built-in
self-validation suite and recording functional test results for ReqStream.

Second, FileAssert is used throughout the pipeline to validate build outputs and generated documents before
ReqStream enforces: the SonarScanner report-task file, the package SBOMs and the extracted SBOMs in the build job, and
the Build Notes, Code Quality, Review Plan, Review Report, Design, Verification, and User Guide PDFs and the SVG design
views in the build-docs job. The Requirements and Trace Matrix PDFs are asserted after ReqStream pass 1, and that result
is evidence that the pass 2 `reqstream --enforce` consumes; they are asserted again after pass 2. If FileAssert were
non-functional, these validation steps would fail or produce incorrect
results, causing `reqstream --enforce` to report missing test coverage and fail the build. A passing CI build
therefore constitutes transitive evidence that FileAssert correctly asserted the outputs at each stage of the
pipeline.

### Test Scenarios

#### FileAssert_File

**Scenario**: FileAssert self-validation exercises a test configuration using a glob pattern to
assert file existence.

**Expected**: Passes when the specified file is present.

**Requirement coverage**: `SonarMark-OTS-FileAssert`.

#### FileAssert_Text

**Scenario**: FileAssert self-validation exercises a test configuration using a `contains` assertion
to verify file text content.

**Expected**: Passes when the specified content is present.

**Requirement coverage**: `SonarMark-OTS-FileAssert`.

#### FileAssert_Pdf

**Scenario**: FileAssert self-validation exercises a test configuration using PDF metadata, page-count, and
page-text assertions.

**Expected**: Passes when the PDF carries the expected metadata, pages, and text.

**Requirement coverage**: `SonarMark-OTS-FileAssert`.

#### FileAssert_Xml

**Scenario**: FileAssert self-validation exercises a test configuration using an XPath query to count XML
elements.

**Expected**: Passes when the query matches the expected number of elements.

**Requirement coverage**: `SonarMark-OTS-FileAssert`.

#### FileAssert_Zip

**Scenario**: FileAssert self-validation exercises a test configuration using assertions on the entries of a
zip archive.

**Expected**: Passes when the archive contains the expected entries with the expected content.

**Requirement coverage**: `SonarMark-OTS-FileAssert`.
