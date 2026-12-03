## SonarScanner Verification

This document provides the verification evidence for the `SonarScanner` OTS software item.

### Required Functionality

`dotnet-sonarscanner` wraps the CI build and test run (`begin` and `end` steps), collects the analyzer
results and OpenCover coverage, and uploads them to SonarCloud, whose quality gate SonarMark reports
in the Code Quality document. The tool has no self-validation, so FileAssert checks after the `end`
step that the scanner wrote its report-task file with the identifier of the submitted analysis task.

### Verification Approach

SonarScanner has no self-validation, so it is verified by the evidence of its CI run. After the
`dotnet dotnet-sonarscanner end` step, the CI build job runs
`dotnet fileassert --results artifacts/fileassert-sonarscanner-{os}.trx sonarscanner`, which asserts that the
scanner wrote its `report-task.txt` file with the identifier of the analysis task it submitted to SonarCloud.
SonarMark then reports the quality gate of that analysis in the Code Quality document.

### Test Scenarios

#### SonarScanner_AnalysisSubmitted

**Scenario**: After the `dotnet dotnet-sonarscanner end` step, FileAssert reads `.sonarqube/**/report-task.txt`.

**Expected**: Exactly one report-task file exists and it contains `ceTaskId=`, the identifier of the submitted analysis
task.

**Requirement coverage**: `SonarMark-OTS-SonarScanner-Analysis`.
