## Program

![SonarMark Structure](SonarMarkView.svg)

### Purpose

`Program` is the static entry point for the SonarMark application. It contains `Main`, which
hands the `help` command to `HelpCommand`, and otherwise constructs a `Context` from
command-line arguments and calls `Run`. `Run` dispatches to the appropriate subsystem based on
the flags present in the context.

### Data Model

N/A - `Program` is a static class with no instance fields or properties.

### Key Methods

**Version**: Public static property exposing the tool's version string.

- *Returns*: `string` — the version string, resolved via a three-step fallback chain: (1)
  `AssemblyInformationalVersionAttribute` (set by the SDK from the project version on publish),
  (2) `Assembly.GetName().Version.ToString()` as a fallback for development builds, (3) a
  zero-version sentinel string as a last-resort so callers never receive null or an empty string.

**Main**: Application entry point.

- *Parameters*: `string[] args` — raw command-line arguments from the host environment.
- *Returns*: `int` — exit code; 0 on success, 1 on handled error, non-zero re-throw on
  unexpected exception; for the `help` command, the exit code of `HelpCommand` (see *Help
  Command* in the system design).
- *Preconditions*: None.
- *Postconditions*: All resources opened by `Context` are disposed before return.

First calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help` command is not an option, so `Context.Create`
would reject it; when the help command answers, `Main` returns its exit code. Otherwise creates a `Context` via
`Context.Create(args)`, calls `Run`, and returns `context.ExitCode`. Catches the expected failures that
`IsExpectedError` names and prints their messages to stderr as `Error: {message}` without a stack trace. Truly
unexpected exceptions are printed to stderr and re-thrown so the OS or CI runner can produce an event log entry.

**IsExpectedError**: Classifies an exception that reached `Main`.

- *Parameters*: `Exception ex` — the exception; must not be null.
- *Returns*: `bool` — `true` for `ArgumentException`, `InvalidOperationException`,
  `IOException` and its subclasses, `UnauthorizedAccessException`, `FormatException`,
  `InvalidDataException`, `JsonException` (a malformed server response), and
  `HttpRequestException` (an unreachable server); otherwise `false`.
- *Preconditions*: None.
- *Postconditions*: None; stateless and thread-safe.

These failures come from what the user supplied or from the server the user named, so a one-line
message and exit code 1 serve the user better than a stack trace and a runtime crash code.

**PrintBanner**: Private method that writes the application banner (version string and copyright
notice) to the output stream.

- *Parameters*: `Context context` — routes all output; no direct writes to `Console`.
- *Returns*: `void`.

All output is routed through the `context` parameter rather than written directly to `Console`,
preserving the silent-mode contract so callers running with `--silent` suppress banner output.

**PrintHelp**: Private method that writes the full usage and options reference to the output
stream.

- *Parameters*: `Context context` — routes all output; no direct writes to `Console`.
- *Returns*: `void`.

All output is routed through the `context` parameter rather than written directly to `Console`,
preserving the silent-mode contract so callers running with `--silent` suppress help output.
The text is the usage synopsis (including `sonarmark help [topic]`) and the options table (including
`--branch` and `--pull-request`), and it ends with `HelpCommand.Default.Footer`, the pointer to the help command.

**Run**: Dispatches to the appropriate subsystem based on context flags.

- *Parameters*: `Context context` — the parsed context.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Exactly one subsystem path (version, help, validation, or analysis) has
  been executed.

Applies a fixed priority order: (1) version — prints the version string and returns
immediately without a banner, enabling scripts to consume it; (2) banner then help — prints
the application banner followed by help text; (3) self-validation — calls `Validation.Run`;
(4) SonarQube analysis — calls `ProcessSonarAnalysis`.

**ProcessSonarAnalysis**: Validates required parameters, fetches analysis results, and writes
the report.

- *Parameters*: `Context context` — the parsed context.
- *Returns*: `void`.
- *Preconditions*: `context.Server` and `context.ProjectKey` may be null; the method validates
  them and writes errors via `context.WriteError` if missing.
- *Postconditions*: If validation passes, a `SonarQualityResult` has been fetched; if
  `--report` was specified, the markdown file has been written or an error has been recorded.

When `context.HttpClientFactory` is non-null, invokes it to obtain a `SonarQubeClient` (the
test injection path). When null, falls back to `new SonarQubeClient(context.Token)`. Prints
`Branch: {name}` or `Pull Request: {key}` when one was given, and passes `context.Branch` and
`context.PullRequest` to `GetQualityResultByBranchAsync`; `Context` has already rejected giving
both. On `--enforce`, writes an error if the quality gate status is `ERROR`.

### Error Handling

`Main` catches the expected failures that `IsExpectedError` names and returns exit code 1. Unexpected exceptions are
printed to stderr and re-thrown. Inside `ProcessSonarAnalysis`, missing required parameters are reported via
`context.WriteError` and the method returns early. `SonarQubeClient` fetch failures (`InvalidOperationException`) are
caught and reported via `context.WriteError`. Before the report is written, `PathHelpers.CreateParentDirectory` creates
its missing folder. Report-write failures, including a folder that cannot be created, are caught with a generic
`catch (Exception)` block and reported via `context.WriteError` — justified as a top-level I/O error handler to prevent
crashing the process when the report cannot be written.

### Dependencies

- **HelpCommand** — answers the `help` command before the options are parsed, and supplies the
  footer that ends the usage text.
- **Context** — provides parsed arguments and all output routing.
- **SonarQubeClient** — created by `ProcessSonarAnalysis` to fetch quality results.
- **SonarQualityResult** — produced by `SonarQubeClient`; rendered to markdown by `ToMarkdown`.
- **Validation** — invoked by `Run` when `context.Validate` is true.
- **PathHelpers** — creates the missing folder of the report file before it is written.

### Callers

N/A - entry point, called by the host environment.
