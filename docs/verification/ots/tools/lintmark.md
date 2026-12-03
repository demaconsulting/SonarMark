## LintMark Verification

This document provides the verification evidence for the `LintMark` OTS software item.

### Required Functionality

DemaConsulting.LintMark checks every Markdown file of the repository in `lint.ps1`, the CI merge gate,
so the documentation compiled into the release documents keeps a consistent structure and
formatting.

`fix.ps1` runs LintMark in fix mode so formatting problems are repaired automatically and only
problems that need a human decision reach the lint gate.

### Verification Approach

LintMark is verified by its self-validation. The CI quality-checks job runs
`dotnet lintmark --validate --results artifacts/lintmark-self-validation.trx`, which exercises the built-in test
suite and records the results for ReqStream. The same job then runs `lint.ps1 -All`, which lints every Markdown
file of the repository and fails the build on any finding.

### Test Scenarios

#### LintMark_CleanFileNoFindings

**Scenario**: Self-validation lints a clean Markdown file.

**Expected**: No finding is reported and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-LintMark-Lint`.

#### LintMark_ViolationsReported

**Scenario**: Self-validation lints a Markdown file with rule violations.

**Expected**: Each violation is reported and the tool exits with a non-zero code.

**Requirement coverage**: `SonarMark-OTS-LintMark-Lint`.

#### LintMark_ConfigurationHonored

**Scenario**: Self-validation lints with a configuration file that changes the rules.

**Expected**: The configured rules apply to the reported findings.

**Requirement coverage**: `SonarMark-OTS-LintMark-Lint`.

#### LintMark_FixRewritesToCanonicalForm

**Scenario**: Self-validation runs LintMark in fix mode on a file with fixable problems.

**Expected**: The file is rewritten to the canonical form and then lints clean.

**Requirement coverage**: `SonarMark-OTS-LintMark-Fix`.
