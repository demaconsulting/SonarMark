## TextLint Verification

This document provides the verification evidence for the `TextLint` OTS software item.

### Required Functionality

DemaConsulting.TextLint.Tool spell-checks the documentation, configuration, and source files listed
in `.textlint.yaml` in `lint.ps1`, the CI merge gate, accepting the technical terms of the configured
dictionary, so spelling errors fail the build before release.

### Verification Approach

TextLint is verified by its self-validation. The CI quality-checks job runs
`dotnet textlint --validate --results artifacts/textlint-self-validation.trx`, which exercises the built-in test
suite and records the results for ReqStream. The same job then runs `lint.ps1 -All`, which spell-checks the
repository and fails the build on any reported issue.

### Test Scenarios

#### TextLintTool_CheckCleanFile

**Scenario**: Self-validation checks a correctly spelled file.

**Expected**: No issue is reported and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckMisspelling

**Scenario**: Self-validation checks a file with a misspelled word.

**Expected**: The misspelling is reported and the tool exits with a non-zero code.

**Requirement coverage**: `SonarMark-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckSettingsFile

**Scenario**: Self-validation checks files with the settings read from a settings file.

**Expected**: The settings of the file apply to the check.

**Requirement coverage**: `SonarMark-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckTechnicalTerms

**Scenario**: Self-validation checks a file with words from the configured technical-term dictionary.

**Expected**: The dictionary words are accepted and no issue is reported.

**Requirement coverage**: `SonarMark-OTS-TextLint-SpellCheck`.
