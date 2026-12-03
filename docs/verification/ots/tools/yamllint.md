## YamlLint Verification

This document provides the verification evidence for the `YamlLint` OTS software item.

### Required Functionality

DemaConsulting.YamlLint.Tool reports YAML files that violate the rules configured in `.yamllint.yaml`
and repairs fixable formatting problems in place. `lint.ps1` runs it in the CI quality-checks job, so a
successful pipeline run is evidence that every YAML file of the repository passed YamlLint.

### Verification Approach

The quality-checks job runs `dotnet yamllint --validate --results artifacts/yamllint-self-validation.trx`,
exercising the tool's built-in self-validation suite and recording the results for ReqStream. The same job
then runs `lint.ps1 -All`, which runs `dotnet yamllint .` against the real repository and fails the build on
any reported problem.

### Test Scenarios

#### YamlLintTool_LintDetectsProblems

**Scenario**: Self-validation lints a file with trailing spaces and an over-long line.

**Expected**: Both problems are reported and the tool exits 1.

**Requirement coverage**: `SonarMark-OTS-YamlLint-Lint`.

#### YamlLintTool_LintAcceptsCleanFile

**Scenario**: Self-validation lints a clean file.

**Expected**: No output and exit code 0.

**Requirement coverage**: `SonarMark-OTS-YamlLint-Lint`.

#### YamlLintTool_LintHonorsConfiguration

**Scenario**: Self-validation lints with a configuration that makes one rule a warning and disables another.

**Expected**: The configured levels apply (exit code 2 under `--strict`).

**Requirement coverage**: `SonarMark-OTS-YamlLint-Lint`.

#### YamlLintTool_FixRepairsProblems

**Scenario**: Self-validation runs `--fix` on a copy of a file with two problems.

**Expected**: Both problems are repaired and the file then lints clean.

**Requirement coverage**: `SonarMark-OTS-YamlLint-Fix`.
