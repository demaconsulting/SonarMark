## xUnit Verification

This document provides the verification evidence for the `xUnit` OTS software item.

### Required Functionality

xUnit v3 (xunit.v3 and xunit.runner.visualstudio) is the unit-testing framework used by the
project. It discovers and runs all test methods and writes TRX result files that feed into coverage
reporting and requirements traceability. Passing tests confirm the framework is functioning
correctly.

### Verification Approach

xUnit is a test framework with no self-validation mode, so it is verified by the CI test run itself.
Each scenario names a specific test method that xUnit must discover, execute, and record in a TRX
result file. A passing pipeline run for all scenarios constitutes evidence that the requirement is
satisfied.

### Test Scenarios

#### Context_Create_WithLogFile_WritesToLogFile

**Scenario**: xUnit discovers and runs this test; the test verifies that the --log option writes the output to a log
file.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.

#### Context_Create_ResultsFile_SetsResultsProperty

**Scenario**: xUnit discovers and runs this test; the test verifies that the --results option sets the results file
path.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.

#### Context_Create_MissingResultsFilename_ThrowsException

**Scenario**: xUnit discovers and runs this test; the test verifies that --results without a file name is rejected.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.

#### Context_Create_EnforceFlag_SetsEnforceProperty

**Scenario**: xUnit discovers and runs this test; the test verifies that the --enforce flag sets the Enforce property.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.

#### SonarQualityResult_ToMarkdown_Depth1_ProducesCorrectOutput

**Scenario**: xUnit discovers and runs this test; the test verifies the markdown report at heading depth 1.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.

#### SonarQualityResult_ToMarkdown_WithIssues_ProducesCompilerStyleOutput

**Scenario**: xUnit discovers and runs this test; the test verifies that issues are written as compiler-style lines.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.

#### SonarQualityResult_ToMarkdown_WithHotSpots_ProducesCompilerStyleOutput

**Scenario**: xUnit discovers and runs this test; the test verifies that security hot-spots are written as
compiler-style lines.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `SonarMark-OTS-XUnit`.
