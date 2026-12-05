# SonarMark

![SonarMark Structure](SonarMarkView.svg)

## Architecture

SonarMark operates as a single-process .NET CLI tool. The five subsystems collaborate in
sequence under the `Program` entry point:

```mermaid
flowchart TD
    subgraph Cli
        Context
        HelpCommand
    end
    subgraph SonarIntegration
        SonarQubeClient
        SonarHotSpot
        SonarIssue
    end
    subgraph ReportGeneration
        SonarQualityResult
    end
    subgraph SelfTest
        Validation
    end
    subgraph Utilities
        PathHelpers
    end
    Program --> HelpCommand
    Program --> Context
    Program --> SonarQubeClient
    Program --> SonarQualityResult
    Program --> Validation
    SonarQubeClient --> SonarHotSpot
    SonarQubeClient --> SonarIssue
    SonarQualityResult --> SonarHotSpot
    SonarQualityResult --> SonarIssue
    Program --> PathHelpers
    Context --> PathHelpers
    Validation --> PathHelpers
```

There is no system-level code. `Program` acts as the orchestrator. It first offers the
arguments to `HelpCommand` (in `Cli`), which answers the `help` command from the built-in help
cards. Otherwise it delegates to the appropriate subsystem based on the flags present in
`Context`. `Program`, `Context`, and `Validation` use `PathHelpers` (in `Utilities`) to create the
folder of an output file before writing it.

## External Interfaces

**CLI Interface**: The `sonarmark` command-line executable.

- *Type*: CLI
- *Role*: Provider — the host environment (shell, CI runner) invokes this interface.
- *Contract*: Accepts the `help` command as the first argument (see *Help Command* below), or
  flags `--server`, `--project-key`, `--branch`, `--pull-request`, `--token`, `--report`,
  `--depth`, `--report-depth`, `--enforce`, `--validate`, `--results`, `--silent`, `--log`,
  `--version`, and `--help`. Returns exit code 0 on success, 1 on error or quality-gate
  enforcement failure.
- *Constraints*: `--server` and `--project-key` are required when running analysis. `--depth`
  must be an integer in the range 1–6. `--report-depth` is a deprecated alias for `--depth`
  and also accepts the range 1–6. When `--token` is not supplied on the command line, the
  `SONAR_TOKEN` environment variable is read as a fallback; the explicit `--token` flag always
  takes priority over the environment variable. `--branch` and `--pull-request` are mutually
  exclusive: giving both is an argument error. The `--pull-request` value is an opaque key, as
  shown by the server.
  *Error reporting and `--silent`/`--log`*: argument errors, and a log file that cannot be
  opened, are found while the `Context` is being created, before `--silent` and `--log` take
  effect, so they are always printed to stderr and never logged. Every error found after that
  is reported through `Context.WriteError`: `--silent` hides it from the console, `--log`
  records it, and the exit code is 1 either way. An exception that escapes to `Program.Main`
  (for example an unreachable server) is printed to stderr like an argument error.

**Help Command**: Built-in help, answered from help cards embedded in the tool assembly.

- *Type*: CLI
- *Role*: Provider — the tool answers the `help` command from the shell.
- *Contract*: `sonarmark help` prints the topic index and `sonarmark help <topic>` prints a
  topic card with its examples; HelpCards adds `--example`, `--search`, and `--json`. Returns exit
  code 0 for success, 2 for a wrong help argument or an unknown topic, and 70 for a defective card
  catalog.
- *Constraints*: `help` must be the first argument. It is answered before the options are parsed,
  so `--silent` and `--log` do not apply and no banner is printed.

**SonarQube/SonarCloud REST API**: The HTTP API exposed by the remote server.

- *Type*: HTTP/REST
- *Role*: Consumer — SonarMark calls out to the server.
- *Contract*: Uses five endpoints: `/api/components/show`, `/api/qualitygates/project_status`,
  `/api/metrics/search`, `/api/issues/search`, and `/api/hotspots/search`. Responses are JSON.
  Authentication uses HTTP Basic Authorization with a PAT as the username and an empty password.
  A branch is selected with the `branch` query parameter, and a pull request with the
  `pullRequest` query parameter in its place, on `/api/qualitygates/project_status`,
  `/api/issues/search`, and `/api/hotspots/search`; both values are URL-encoded. Pull request
  analysis needs SonarCloud or SonarQube Server Developer Edition or higher; a pull request
  analysis holds only new-code issues and hot-spots, and its quality gate uses only new-code
  conditions.
- *Constraints*: Non-2xx responses raise `InvalidOperationException`. Pagination is handled
  automatically for issues and hot-spots.

**Markdown Report File**: The optional file written when `--report` is specified.

- *Type*: File
- *Role*: Provider — SonarMark writes this file for downstream tools.
- *Contract*: GitHub-flavored markdown containing a project header with dashboard link (which carries
  `&pullRequest=<key>` for a pull request), quality gate status, a conditions table, an issues list, and a security
  hot-spots list.
- *Constraints*: The `--depth` flag controls the top-level heading depth (1–6). The folder of
  the file is created when it does not exist; a folder that cannot be created, or a file that
  cannot be written, is reported through `Context.WriteError` and causes exit code 1.

**Validation Results File**: The optional TRX or JUnit XML file written when `--results` is
specified alongside `--validate`.

- *Type*: File
- *Role*: Provider — SonarMark writes this file for CI test result consumers.
- *Contract*: TRX format for `.trx` extension; JUnit XML format for `.xml` extension.
- *Constraints*: Written only when `--validate` is also passed. The folder of the file is
  created when it does not exist; a folder that cannot be created, or a file that cannot be
  written, is reported through `Context.WriteError` and causes exit code 1.

## Dependencies

- **DemaConsulting.TestResults**: provides `TestResults`, `TestResult`, `TestOutcome`, and
  `TestResultsIO` types used by the SelfTest subsystem — see *DemaConsulting.TestResults*
- **DemaConsulting.HelpCards**: used by `HelpCommand` to load, validate, and serve the built-in
  help cards for the `help` command — see *DemaConsulting.HelpCards*

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

When invoked for SonarQube analysis, data moves through the system in the following steps:

1. `Program.Main` offers the arguments to `HelpCommand.TryRun`. When the first argument is
   `help`, the help command builds the card catalog, writes its answer to the console, and
   `Program.Main` returns its exit code. Any other first argument returns at once without
   building the catalog.
2. `Context.Create` parses CLI flags and provides server, project-key, branch or pull request, and
   authentication token to the rest of the system.
3. `Program.ProcessSonarAnalysis` validates that `--server` and `--project-key` are present
   before any network activity begins.
4. `SonarQubeClient.GetQualityResultByBranchAsync` issues async HTTP requests to five
   SonarQube/SonarCloud API endpoints and assembles the results into a `SonarQualityResult`.
   Only the quality gate, issues, and hot-spots requests are scoped to the branch or pull
   request; the project-name and metric-name requests are not, because that data does not
   differ between analyses.
5. `SonarQualityResult.ToMarkdown` renders the aggregated data as a markdown report string.
6. `PathHelpers.CreateParentDirectory` creates the folder of the `--report` path when it is
   missing, and `File.WriteAllText` writes the rendered markdown to it.
7. `context.ExitCode` returns 0 on success, or 1 if any error was written via
   `context.WriteError`. An expected failure that escapes to `Program.Main` (an argument,
   operation, file-system, bad-data, JSON, or HTTP exception) is written to stderr as
   `Error: {message}` and causes exit code 1; any other exception is written as
   `Unexpected error: {message}` and re-thrown.

## Design Constraints

- Platform: targets multiple .NET versions (supported .NET LTS and current releases); runs
  natively on Windows, Linux, and macOS with no platform-specific code paths.
- Architecture: single-process; no inter-process communication, microservices, or
  shared-memory coordination.
- Output format: plain GitHub-flavored markdown; no binary output formats.
- Network: all SonarQube/SonarCloud calls are asynchronous (async/await); the orchestration
  layer in `Program` performs a deliberate sync-over-async bridge.
- Self-test: validation runs inside the same process and binary as the analysis path,
  guarded by the `--validate` flag.
- Output folders: every output file path (log, results, report) is passed to
  `PathHelpers.CreateParentDirectory` before the file is written, so a missing folder is created
  the same way for every output.
