## SbomMark Verification

This document provides the verification evidence for the `SbomMark` OTS software item.

### Required Functionality

SbomMark embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in the tool package during `dotnet pack`, and
its `sbommark` command verifies that the SBOMs describe the files of the package and checks them
against a conformance profile.

### Verification Approach

SbomMark is verified by three complementary layers of evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising
SbomMark's built-in self-validation suite and recording the results for ReqStream.

Second, after `dotnet pack` the CI build job loops over the packages in
`src/DemaConsulting.SonarMark/bin/Release/*.nupkg` and, for each package it just built, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`. Either
command exits with an error on any finding, so a package whose SBOMs do not match its files, or that
lacks an NTIA 2021 minimum element, fails the build. An informational step also runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it reports the BSI
TR-03183-2 status and never fails the job.

Third, after `sbommark extract` the CI build job runs
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which asserts that the package contains
exactly one CycloneDX 1.6 and one SPDX 2.3 SBOM at their standard paths, and that the extraction wrote exactly one
standalone SBOM of each format named after the package. The documentation job asserts that the dependency report
(`sbommark report`) reached the Build Notes.

### Test Scenarios

#### SbomMarkTool_GenerateBothFormats

**Scenario**: SbomMark self-validation generates the SBOMs of a package.

**Expected**: Writes both a CycloneDX and an SPDX document.

**Requirement coverage**: `SonarMark-OTS-SbomMark`.

#### SbomMarkTool_VerifyPackage

**Scenario**: SbomMark self-validation verifies a package against its embedded SBOMs.

**Expected**: Reports that the package matches its SBOMs.

**Requirement coverage**: `SonarMark-OTS-SbomMark`.

#### SbomMark_PackageSboms

**Scenario**: After `dotnet pack`, FileAssert checks the entries of the tool package.

**Expected**: The package contains one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names
CycloneDX and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3.

**Requirement coverage**: `SonarMark-OTS-SbomMark`.

#### SbomMarkTool_ExtractSidecars

**Scenario**: SbomMark self-validation extracts the embedded SBOMs of a package as standalone files.

**Expected**: Writes one CycloneDX and one SPDX file named after the package.

**Requirement coverage**: `SonarMark-OTS-SbomMark-Extract`.

#### SbomMarkTool_ExtractRoundTrip

**Scenario**: SbomMark self-validation extracts the SBOMs of a package and compares them with the embedded ones.

**Expected**: The extracted SBOMs match the embedded SBOMs.

**Requirement coverage**: `SonarMark-OTS-SbomMark-Extract`.

#### SbomMark_ExtractedSboms

**Scenario**: After `sbommark extract`, FileAssert checks the standalone SBOMs next to the tool package.

**Expected**: Exactly one `.cdx.json` file that names CycloneDX and one `.spdx.json` file that names SPDX-2.3 exist
for the package.

**Requirement coverage**: `SonarMark-OTS-SbomMark-Extract`.

#### SbomMarkTool_ReportDependencies

**Scenario**: SbomMark self-validation writes the dependency report of a package.

**Expected**: The report lists the shipped components.

**Requirement coverage**: `SonarMark-OTS-SbomMark-Report`.

#### SbomMark_ReportBuildDependencies

**Scenario**: FileAssert checks the dependency report that the documentation job generated for the Build Notes.

**Expected**: The report names the Dependency Report, the Shipped Components, and the Build-Time and Development
Dependencies sections.

**Requirement coverage**: `SonarMark-OTS-SbomMark-Report`.
