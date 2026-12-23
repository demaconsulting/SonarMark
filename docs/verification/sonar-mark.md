# SonarMark

## Verification Approach

SonarMark is verified through three complementary test layers, all executed by the
`test/DemaConsulting.SonarMark.Tests` xUnit project using the .NET test runner:

- **Integration tests** (`IntegrationTests.cs`) launch the compiled `DemaConsulting.SonarMark.dll` as
  a child process via `dotnet` and assert on exit code and console output. These tests exercise the full
  application boundary without any mocking.
- **Self-validation tests** run through the `--validate` flag, which exercises the complete
  SonarQubeClient and ReportGeneration pipeline using a mock HTTP handler embedded in the binary. The
  four internal scenarios — quality gate retrieval, issues retrieval, hot-spots retrieval, and markdown
  report generation — are named and surfaced in the TRX/JUnit results file.
- **Unit and subsystem tests** in the sub-folders below verify individual software items in isolation.

The help examples are verified with the example runner of HelpCards. It saves the source
examples of each help card to a fresh scratch folder and calls a delegate for each command
example; the delegate runs the built tool in that folder with `Runner.RunInDirectory`, and the
runner compares the exit code and the output with the `exit` and `expect` values of the example.
Examples that need a live SonarQube or SonarCloud server are `snippet` examples, which the runner
does not run; every command example fails or succeeds before any network request.

System requirements traceability is maintained via the ReqStream trace matrix in
`docs/reqstream/sonar-mark/sonar-mark.yaml`.

## Test Environment

Tests require:

- .NET 10 and .NET 11 SDKs (both net10.0 and net11.0 are exercised in CI across Windows, Linux,
  and macOS platforms).
- The compiled `DemaConsulting.SonarMark.dll` present in the test output directory (produced automatically
  because the test project references the main project).
- No external network access; all HTTP calls in the test layer are intercepted by a mock handler.

## Acceptance Criteria

- All automated tests in `test/DemaConsulting.SonarMark.Tests` pass with zero failures.
- The `--validate` flag exits with code 0 and reports four passed tests.
- The application exits with code 1 when required parameters are missing or a quality gate fails
  under `--enforce`.
- The `help` command lists the topics with exit code 0, and exits with code 2 for an unknown
  topic.
- Every command example in the help cards gives the exit code and output that its card states.

## Test Scenarios

**QualityGateRetrieval**: The system retrieves quality gate status from a SonarQube/SonarCloud server and
includes the pass/fail result in the generated markdown report. This verifies that the CLI, HTTP client,
data model, and report renderer integrate correctly end-to-end.
This scenario is tested by `SonarMark_QualityGateRetrieval`.

**IssuesRetrieval**: The system fetches all paginated issues from a SonarQube/SonarCloud server and
includes them in the rendered report, confirming that the full data path from API call to markdown output
works correctly.
This scenario is tested by `SonarMark_IssuesRetrieval`.

**HotSpotsRetrieval**: The system fetches all paginated security hot-spots from a SonarQube/SonarCloud
server and includes them in the rendered report, confirming that the security hot-spot data path
integrates correctly.
This scenario is tested by `SonarMark_HotSpotsRetrieval`.

**MarkdownReportGeneration**: The system combines quality gate status, issues, and hot-spots into a single
complete markdown report and writes it to the path specified by `--report`, confirming that all system
components collaborate correctly to produce the final deliverable. The mock server returns the metric
names in two pages, and the report must show the friendly names of both quality gate conditions,
confirming that metric names are read from every page.
This scenario is tested by `SonarMark_MarkdownReportGeneration`.

**ValidateFlagOutputsHeaderAndSummary**: When invoked with `--validate`, the system runs self-tests and
emits a report header identifying the tool and a summary line showing the total test count, confirming
that the CLI dispatch, self-test runner, and output pipeline integrate correctly.
This scenario is tested by `IntegrationTest_ValidateFlag_OutputsHeaderAndSummary`.

**EnforceFlagIsAccepted**: When invoked with `--enforce`, the system accepts the flag without treating it
as an unknown argument, confirming that the enforcement argument is recognized and does not produce an
"Unsupported argument" error.
This scenario is tested by `IntegrationTest_EnforceFlag_IsAccepted`.

**EnforceFlag_FailingQualityGate_ReturnsNonZeroExitCode**: When invoked with `--enforce` and the
SonarQube/SonarCloud quality gate status is `ERROR`, the system returns a non-zero exit code,
confirming that enforcement mode correctly signals build failure to the CI/CD pipeline.
This scenario is tested by `Program_Run_WithEnforceFlagAndFailingQualityGate_ReturnsNonZeroExitCode`.

**SonarMark-Core-Help**: When invoked with `--help`, the system displays usage help text including
all available options, confirming that the CLI argument is correctly recognized and the Program
dispatch writes usage information to the console.
This scenario is tested by `IntegrationTest_HelpFlag_OutputsUsageInformation`.

**SonarMark-Core-HelpTopics**: When invoked with the `help` command as the sole argument, the
system lists every root topic, prints no banner, and exits with code 0.
This scenario is tested by `IntegrationTest_HelpTopics_HelpVerb_ListsTopics`.

**SonarMark-Core-HelpUnknownTopic**: When invoked with `help no-such-topic`, which names a topic
that does not exist, the system exits with code 2 and the combined output names the topic.
This scenario is tested by `IntegrationTest_HelpTopics_UnknownTopic_ReturnsUsageError`.

**SonarMark-Core-HelpExamples**: The catalog that the tool ships is built, and every command
example of every card is run against the built tool in a scratch folder; each run gives the exit
code and output fragment that its card states, and at least one command example exists.
This scenario is tested by `IntegrationTest_HelpExamples_AllCommandExamples_GiveStatedResults`.

**SonarMark-Core-Version**: When invoked with `--version`, the system displays the tool version
string, confirming that the version string is correctly emitted by the full system.
This scenario is tested by `IntegrationTest_VersionFlag_OutputsVersion`.

**SonarMark-Core-Silent**: When invoked with `--silent`, the system suppresses console output
(including the banner), confirming that the flag is correctly parsed and all standard output is
suppressed throughout the full execution path.
This scenario is tested by `IntegrationTest_SilentFlag_SuppressesOutput`.

**SonarMark-Core-Token**: When invoked with `--token`, the system accepts the flag without
treating it as an unknown argument, confirming that the token argument is recognized and does
not interfere with subsequent argument processing.
This scenario is tested by `IntegrationTest_TokenParameter_IsAccepted`.

**SonarMark-Core-Branch**: When invoked with `--branch`, the system accepts the flag without
treating it as an unknown argument, confirming that branch selection is correctly parsed.
This scenario is tested by `IntegrationTest_BranchParameter_IsAccepted`.

**SonarMark-Core-PullRequest**: When invoked with `--pull-request 42` and no server, the system
accepts the flag without treating it as an unknown argument and goes on to report the missing
`--server`, confirming that pull request selection is correctly parsed.
This scenario is tested by `IntegrationTest_PullRequestParameter_IsAccepted`.

**SonarMark-Core-BranchPullRequestExclusive**: When invoked with both `--branch develop` and
`--pull-request 42`, the system prints `Error: --branch and --pull-request cannot be used together`
with no parameter-name suffix and exits with code 1, confirming that the two analyses cannot be
requested together.
This scenario is tested by `IntegrationTest_BranchWithPullRequest_ShowsError`.

**SonarMark-Core-ReportFile**: When invoked with `--report`, the system accepts the flag
without treating it as an unknown argument, confirming that the report path argument is
correctly parsed and does not cause an unrecognized-argument error.
This scenario is tested by `IntegrationTest_ReportParameter_IsAccepted`.

**SonarMark-Core-ReportDepth**: When invoked with `--depth` or `--report-depth` and invalid
or out-of-range values, the system rejects them with a clear error message, confirming that
both flags are accepted and that invalid values are correctly validated.
This scenario is tested by `IntegrationTest_ReportDepthWithoutValue_ShowsError`,
`IntegrationTest_ReportDepthWithInvalidValue_ShowsError`,
`IntegrationTest_ReportDepthWithZero_ShowsError`,
`IntegrationTest_DepthWithoutValue_ShowsError`,
`IntegrationTest_DepthWithInvalidValue_ShowsError`, and
`IntegrationTest_DepthWithZero_ShowsError`.

**SonarMark-Core-ErrorReporting**: When invoked with an unknown argument, the system prints an
`Error:` line without a `(Parameter 'args')` suffix and exits 1; when the folder of the
`--results` file cannot be created because a file has its name, it prints
`Error: Failed to write results file:` and exits 1 instead of crashing.
This scenario is tested by `IntegrationTest_InvalidArgument_ShowsError` and
`IntegrationTest_ValidateWithResultsFolderBlockedByFile_ShowsError`.

**SonarMark-Core-OutputFolder**: When invoked with `--validate --results` below a folder that does
not exist, the system creates the folder and writes the results file with exit code 0; a folder
that cannot be created is reported as an error with exit code 1.
This scenario is tested by `IntegrationTest_ValidateWithResultsInMissingFolder_WritesResults` and
`IntegrationTest_ValidateWithResultsFolderBlockedByFile_ShowsError`.
