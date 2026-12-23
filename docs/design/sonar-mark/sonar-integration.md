## SonarIntegration

![SonarIntegration Structure](SonarIntegrationView.svg)

### Overview

The SonarIntegration subsystem is responsible for communicating with SonarQube/SonarCloud
servers via their REST API. It fetches quality gate status, issues, and security hot-spots
for a given project and branch or pull request, and assembles the results into a `SonarQualityResult`
instance. The subsystem contains three units: `SonarQubeClient` (the HTTP client),
`SonarHotSpot` (an immutable data record for a single security hot-spot), and `SonarIssue`
(an immutable data record for a single code quality issue).

### Interfaces

**SonarQubeClient.GetQualityResultByBranchAsync**: Primary analysis retrieval method.

- *Type*: In-process .NET internal API.
- *Role*: Provider — called by `Program.ProcessSonarAnalysis`.
- *Contract*: Accepts `serverUrl`, `projectKey`, optional `branch`, optional `pullRequest`,
  and an optional `CancellationToken`. Reads five API endpoints in sequence, with a variable
  number of HTTP requests because the metric names, issues, and hot-spots are paginated, and returns a
  `SonarQualityResult` containing the project name, gate status, conditions, metric name
  dictionary, issues list, and hot-spots list; its `PullRequest` is the pull request key, or
  `null` when none was given.
- *Constraints*: `serverUrl` and `projectKey` must not be null or whitespace; throws
  `ArgumentNullException` for null, `ArgumentException` for empty or whitespace. `branch`
  and `pullRequest` are mutually exclusive; giving both throws `ArgumentException`.
  Non-2xx HTTP responses raise `InvalidOperationException`. Malformed JSON raises
  `JsonException`. Both propagate to the caller.

**SonarQubeClient constructor**: Creates a client with optional token-based authentication.

- *Type*: In-process .NET public API.
- *Role*: Provider.
- *Contract*: `new SonarQubeClient(string? authToken)` creates an `HttpClient` with an HTTP
  Basic Authorization header when `authToken` is non-null. The internal constructor
  `SonarQubeClient(HttpClient, bool ownsHttpClient)` is used by tests to inject a mock.
- *Constraints*: Implements `IDisposable`; disposes the `HttpClient` only when
  `_ownsHttpClient` is `true`.

### Design

1. `Program.ProcessSonarAnalysis` creates a `SonarQubeClient` (or obtains one from
   `context.HttpClientFactory`) and calls `GetQualityResultByBranchAsync`.
2. `GetQualityResultByBranchAsync` reads five API endpoints in sequence: project name from
   `/api/components/show`, quality gate status from `/api/qualitygates/project_status`,
   paginated metric names from `/api/metrics/search`, paginated issues from `/api/issues/search`, and
   paginated hot-spots from `/api/hotspots/search`. The two non-paginated endpoints take one request
   each, and each paginated endpoint takes one request per page, so the total number of requests
   varies with the amount of data. The quality gate, issues, and hot-spots
   requests carry the `pullRequest` query parameter when a pull request is given, else the
   `branch` query parameter when a branch is given; the project name and metric names do not
   vary by analysis and are read without either.
3. Issues and hot-spots are parsed into `SonarIssue` and `SonarHotSpot` records respectively.
4. All results are assembled into a `SonarQualityResult` and returned to `Program`.
