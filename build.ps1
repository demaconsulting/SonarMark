# build.ps1
#
# PURPOSE:
#   Unified cross-platform build script for SonarMark.
#   Restores dependencies, builds the solution in Release configuration, and runs all unit tests,
#   either unconditionally (-All, the full local build and test run) or only when the changed files affect the build (-Changed).
#
# USAGE:
#   pwsh ./build.ps1 -Help                     Print the usage text and exit 0
#   pwsh ./build.ps1 -All                      Full build and all tests
#   pwsh ./build.ps1 -Changed [-Base <ref>]    Build and test only when files changed since <ref>
#                                              (default origin/main, else main) plus uncommitted changes
#                                              affect the build; documentation-only changes build nothing
#   pwsh ./build.ps1 -Changed -Property Version=0.0.0-run.123
#                                              Forward MSBuild properties (-p:Name=Value) to every dotnet build and
#                                              dotnet test, with any scope; several as -Property A=1,B=2
#   Add -DryRun to any scope to print the selection (and the properties) without building anything.
#   With no arguments the usage text is printed and the script exits 1 (a scope must be chosen).
#
#   The solution has one library and one test project, so the scope is all or nothing: a change to
#   either project, a file linked into one, or a build-wide file (solution, project, props/targets,
#   global.json, .editorconfig, nuget.config, tool manifest, this script, scripts/ProjectScripts.psm1)
#   runs the full build and tests; other changes the build does not read select nothing.
#
#   The test platform is detected from global.json: "test": { "runner": "Microsoft.Testing.Platform" } runs
#   'dotnet test --report-trx', anything else runs VSTest 'dotnet test --logger trx'; results go to
#   artifacts/tests either way. Do not customize the arguments per repository.
#
# EXTENSION POINTS:
#   Search for "[PROJECT-SPECIFIC]" comments to find the designated locations
#   for adding project-specific build or test operations.
#
# CUSTOMIZATION:
#   This script belongs to the project: extend it as the project grows. Add steps at the
#   [PROJECT-SPECIFIC] points. The reusable scoping logic lives in scripts/ProjectScripts.psm1,
#   which is delivered by the Agents release zip, is shared across repositories, and must never
#   be edited here.
#   With no arguments the script prints the usage text and exits 1; -All must still build and run
#   the standard test suite (the agents rely on that). Never remove or weaken a test step to make it pass.

param(
    # Full local build and all tests.
    [switch]$All,

    # Build and test only when the changed files affect the build.
    [switch]$Changed,

    # Git reference to compare against for -Changed (default: origin/main, else main).
    [string]$Base,

    # MSBuild properties (Name=Value) forwarded to every dotnet build and dotnet test, e.g. Version=1.2.3.
    [string[]]$Property,

    # Print the selection and exit without building.
    [switch]$DryRun,

    # Print the usage text and exit 0.
    [switch]$Help
)

Import-Module (Join-Path $PSScriptRoot 'scripts/ProjectScripts.psm1') -Force

# [PROJECT-SPECIFIC] Repository files that tests read at run time (through the repository root, not through a
# project item), mapped to the test project that reads them. SonarMark's tests read none.
$RuntimeReads = [ordered]@{}

# Test platform: global.json selects Microsoft.Testing.Platform with "test": { "runner": "Microsoft.Testing.Platform" };
# otherwise VSTest is used. The platform decides the 'dotnet test' arguments (see Invoke-DotnetTest).
$UseTestingPlatform = $false
if (Test-Path global.json) {
    try { $UseTestingPlatform = (Get-Content -Raw global.json | ConvertFrom-Json).test.runner -eq 'Microsoft.Testing.Platform' }
    catch { Write-Host "Warning: global.json could not be read; assuming VSTest." }
}

function Invoke-DotnetTest {
    # Runs the tests of the solution against the existing build
    if ($UseTestingPlatform) {
        dotnet test --no-build --configuration Release @PropertyArgs --report-trx --results-directory artifacts/tests
    } else {
        dotnet test --no-build --configuration Release @PropertyArgs --logger trx --results-directory artifacts/tests
    }
}

# ==============================================================================
# USAGE AND SCOPE VALIDATION
# ==============================================================================

function Show-Usage {
    Write-ScriptUsage -Script 'build.ps1' `
        -Purpose 'build the solution (Release) and run the unit tests.' `
        -Options ([ordered]@{
            '-All'                   = 'Full local build and all tests; cannot be combined with another scope.'
            '-Changed'               = 'Build and test only if files changed since the base, plus uncommitted files, affect the build.'
            '-Base <ref>'            = 'Base reference for -Changed (default origin/main, else main).'
            '-Property <Name=Value>' = 'MSBuild property for every dotnet build and test; several as A=1,B=2.'
            '-DryRun'                = 'Print what would be built and tested, then exit 0 without running anything.'
            '-Help'                  = 'Print this text and exit 0.'
        }) `
        -Examples @('-Changed', '-Changed -DryRun', '-Changed -Property Version=0.0.0-run.123', '-All')
}

if ($Help) { Show-Usage; exit 0 }

$scopeProblems = Test-ScopeArguments -Base $Base -Scopes ([ordered]@{
        All     = $All.IsPresent
        Changed = $Changed.IsPresent
    })
if ($scopeProblems.Count -gt 0) {
    $scopeProblems | ForEach-Object { Write-Host "Error: $_" }
    Write-Host ""
    Show-Usage
    exit 1
}

# MSBuild properties forwarded to every dotnet restore, build, and test as -p:Name=Value
try { $PropertyArgs = ConvertTo-MSBuildPropertyArgs $Property }
catch { Write-Host "Error: $($_.Exception.Message)"; exit 1 }
if ($PropertyArgs.Count -gt 0) { Write-Host "MSBuild properties: $($PropertyArgs -join ' ')" }

# ==============================================================================
# SCOPED BUILD (-Changed)
# One library and one test project: either a changed file affects the build (full build and
# tests) or nothing is built.
# ==============================================================================

if ($Changed) {
    $graph = Get-ProjectGraph
    $selected = [System.Collections.Generic.HashSet[string]]::new()
    $changedFiles = Get-ChangedFiles -Base $Base
    if ($null -eq $changedFiles) {
        Write-Host "Full build required: the changed files could not be determined."
    } else {
        Write-Host "Changed files: $($changedFiles.Count)"
        $fullReason = Add-ChangedProjects -Graph $graph -Files $changedFiles -Selected $selected -RuntimeReads $RuntimeReads
        if ($fullReason) {
            Write-Host "Full build required: $fullReason."
        } elseif ($selected.Count -eq 0) {
            Write-Host "Nothing to build: no changed file is read by the build."
            exit 0
        } else {
            Write-Host "Affected projects: $(@($selected) -join ', ')"
        }
    }
}

if ($DryRun) { Write-Host "Dry run: would run the full build and all tests."; exit 0 }

# ==============================================================================
# FULL BUILD (-All, or a scoped run that selected something)
# ==============================================================================

$buildError = $false

# Each step runs only if the steps before it succeeded, so tests never run against stale binaries
$failedStep = $null   # the step that failed first, so the skip message names the real cause
Write-Host "Restoring dependencies..."
dotnet restore @PropertyArgs
if ($LASTEXITCODE -ne 0) { $buildError = $true; $failedStep = 'restore' }

if (-not $buildError) {
    Write-Host "Building..."
    dotnet build --no-restore --configuration Release @PropertyArgs
    if ($LASTEXITCODE -ne 0) { $buildError = $true; $failedStep = 'build' }
}

if (-not $buildError) {
    Write-Host "Running tests..."
    Invoke-DotnetTest
    if ($LASTEXITCODE -ne 0) { $buildError = $true }
} elseif ($failedStep -eq 'restore') {
    Write-Host "Skipping build and tests: restore failed."
} else {
    Write-Host "Skipping tests: the build failed."
}

# [PROJECT-SPECIFIC] Add additional build steps here (e.g., packaging, publishing).
# Guard steps that depend on the build with: if (-not $buildError) { ... }

if (-not $buildError) {
    Write-Host "Build and tests completed successfully!"
}

exit ($buildError ? 1 : 0)
