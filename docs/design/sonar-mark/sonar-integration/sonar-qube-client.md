### SonarQubeClient

![SonarIntegration Structure](SonarIntegrationView.svg)

#### Purpose

`SonarQubeClient` is the HTTP client responsible for communicating with the
SonarQube/SonarCloud REST API. It fetches quality gate status, conditions, metric names,
issues, and security hot-spots for a given project and its main branch, a named branch, or a
pull request, and assembles them into a `SonarQualityResult` instance.

#### Data Model

**_httpClient**: `HttpClient` — the underlying HTTP client used for all API requests.

**_ownsHttpClient**: `bool` — when `true`, `Dispose` releases `_httpClient`; when `false`
(test injection path), the caller retains ownership and `Dispose` is a no-op for the client.

**MetricsPageSize**: `const int` (500) — page size requested from the metrics search, the
largest the server accepts.

**DefaultPagingPageSize**: `const int` (100) — page size assumed when an issues or hot-spots
`paging` object omits `pageSize`.

**Thread Safety**: `SonarQubeClient` is safe for concurrent calls to
`GetQualityResultByBranchAsync` on the same instance. `HttpClient` supports concurrent HTTP
requests, and all shared fields are read-only after construction. `Dispose` must not be called
while any async operation is outstanding.

#### Key Methods

**GetQualityResultByBranchAsync**: Orchestrates all API calls and returns the combined result.

- *Parameters*: `string serverUrl` — base URL of the SonarQube/SonarCloud server;
  `string projectKey` — the project's key identifier; `string? branch` — optional branch
  name; `string? pullRequest` — optional pull request key, an opaque string as shown by the
  server; `CancellationToken cancellationToken` — optional cancellation. A null or whitespace
  `branch` or `pullRequest` counts as not given.
- *Returns*: `Task<SonarQualityResult>` — assembled quality result.
- *Preconditions*: `serverUrl` and `projectKey` must not be null or whitespace; throws
  `ArgumentNullException` for null, `ArgumentException` for empty or whitespace. `branch` and
  `pullRequest` must not both be given; throws `ArgumentException` before any request
  otherwise.
- *Postconditions*: Returns a fully populated `SonarQualityResult` on success; its
  `PullRequest` is set (through the object initializer) to the pull request key, or `null`
  when none was given.

Calls `GetProjectNameByKeyAsync`, `GetQualityGateStatusByBranchAsync`,
`GetMetricNamesByServerAsync`, `GetIssuesAsync`, and `GetHotSpotsAsync` in sequence.

**GetProjectNameByKeyAsync**: Fetches the human-readable project name.

- *Parameters*: `string serverUrl`, `string projectKey`, `CancellationToken`.
- *Returns*: `Task<string>` — project name, or `projectKey` as fallback when the name is
  null or empty.
- *Preconditions*: None beyond those on `GetQualityResultByBranchAsync`.
- *Postconditions*: Returns a non-null string.

Calls `/api/components/show?component={projectKey}`. Throws `InvalidOperationException` on
non-2xx response or when the `component.name` property is absent in the JSON.

**GetQualityGateStatusByBranchAsync**: Fetches the quality gate status and conditions.

- *Parameters*: `string serverUrl`, `string projectKey`, `string? branch`,
  `string? pullRequest`, `CancellationToken`.
- *Returns*: `Task<(string QualityGateStatus, List<SonarQualityCondition> Conditions)>`.
- *Preconditions*: None.
- *Postconditions*: Returns gate status string (e.g., `OK`, `WARN`, `ERROR`) and conditions
  list; defaults status to `NONE` when the `status` JSON element is present but has a null
  value; throws `InvalidOperationException` when the `status` property is absent.

Calls `/api/qualitygates/project_status?projectKey={projectKey}` with the analysis scope
appended by `AppendAnalysisScope`.

**GetMetricNamesByServerAsync**: Fetches the metric name dictionary, reading every page of the
metrics search.

- *Parameters*: `string serverUrl`, `CancellationToken`.
- *Returns*: `Task<IReadOnlyDictionary<string, string>>` — maps metric key to display name.
- *Preconditions*: None.
- *Postconditions*: Returns a non-null dictionary holding the names from every page; may be empty
  if the API returns no metrics. Metrics without a key or name are left out, so the report falls
  back to the raw key for them.

Calls `/api/metrics/search?ps=500` using `MetricsPageSize` (500, the largest page size the server
accepts) to keep the number of requests low, and delegates to `FetchPaginatedAsync` with the
private static helper `ParseMetricName` (returns a private `MetricName(Key, Name)` record, or null
for an entry without a key or name) and the paging strategy `HasMorePagesInTopLevelFields`,
because this endpoint reports paging as the top-level `total`, `p`, and `ps` fields rather than a
`paging` object. The parsed records are then copied into the returned dictionary.

**GetIssuesAsync**: Fetches all open and confirmed issues for the project using pagination.

- *Parameters*: `string serverUrl`, `string projectKey`, `string? branch`, `string? pullRequest`,
  `CancellationToken`.
- *Returns*: `Task<List<SonarIssue>>` — all issues accumulated across all pages.
- *Preconditions*: None.
- *Postconditions*: Returns all matching issues; the list may be empty when no issues are present.

Calls `/api/issues/search?componentKeys={projectKey}&issueStatuses=OPEN,CONFIRMED&ps=100` with the
analysis scope appended by `AppendAnalysisScope`. Delegates to `FetchPaginatedAsync` with
`ParseIssue` and the paging strategy `HasMorePagesInPagingObject`.

**GetHotSpotsAsync**: Fetches all security hot-spots for the project using pagination.

- *Parameters*: `string serverUrl`, `string projectKey`, `string? branch`, `string? pullRequest`,
  `CancellationToken`.
- *Returns*: `Task<List<SonarHotSpot>>` — all hot-spots accumulated across all pages.
- *Preconditions*: None.
- *Postconditions*: Returns all matching hot-spots; the list may be empty when no hot-spots are
  present.

Calls `/api/hotspots/search?projectKey={projectKey}&ps=100` with the analysis scope appended by
`AppendAnalysisScope`. Delegates to `FetchPaginatedAsync` with `ParseHotSpot` and the paging
strategy `HasMorePagesInPagingObject`.

**AppendAnalysisScope**: Private static helper that selects the analysis that the quality gate,
issues, and hot-spots requests read, so all three always read the same analysis.

- *Parameters*: `string url` — API URL that already has a query string; `string? branch`;
  `string? pullRequest`.
- *Returns*: `string` — `url` followed by `&pullRequest={pullRequest}` when a pull request is
  given, else by `&branch={branch}` when a branch is given, else `url` unchanged. Values are
  URL-encoded with `Uri.EscapeDataString`.
- *Preconditions*: None.
- *Postconditions*: At most one of the two parameters is appended.

`/api/components/show` and `/api/metrics/search` are not scoped: the project name does not vary
by branch or pull request, and metric names are defined for the whole server.

**CreateHttpClient**: Factory method that creates and configures the underlying `HttpClient`.

- *Parameters*: `string? authToken` — optional Personal Access Token (PAT).
- *Returns*: `HttpClient` — configured HTTP client, with or without an `Authorization` header.
- *Visibility*: `internal static` — accessible to tests without exposing public API surface.

When `authToken` is non-null and non-whitespace, encodes `"{authToken}:"` as Base64 (ASCII) and
sets the `Authorization: Basic {encoded}` request header on the returned client. When `authToken`
is null or whitespace, no authorization header is set. Called directly by tests to verify that
the correct authentication header is constructed.

**FetchPaginatedAsync**: Generic pagination helper shared by the metric names, issues, and
hot-spots requests, so all three follow the same paging loop and termination guards.

- *Parameters*: `string baseUrl` — URL with all query parameters except the page number;
  `string itemsPropertyName` — JSON array property name on each page response;
  `Func<JsonElement, T?> parseItem` — parses one array entry, returning null for an entry that
  holds no usable item; `Func<JsonElement, int, bool> hasMorePages` — paging strategy that decides
  from the page's root element and the requested page number whether more pages remain;
  `CancellationToken`. `T` is a reference type.
- *Returns*: `Task<List<T>>` — all items accumulated across pages.
- *Preconditions*: None.
- *Postconditions*: Every page up to the last one has been fetched; items are in server-returned
  order, and an entry repeated on a later page is not added again.

Appends `&p={pageNumber}` on each iteration, starting at 1. Each entry of the items array is
remembered by its raw JSON text; only entries not seen before are parsed and counted as new, and a
null result of `parseItem` is left out of the list but still counts as a new entry. The loop stops
when a page adds no new entries (an empty page, or a page that only repeats earlier entries, as
from a server or proxy that ignores the page parameter), or when `hasMorePages` returns false.
These guards keep a misbehaving server from making the loop run forever.

**HasMorePagesInPagingObject**: Paging strategy of the issues and hot-spots endpoints. Returns
false when the `paging` object is absent; otherwise calls `HasMorePages` with the field names
`pageIndex` and `pageSize`, the requested page number as the default page index, and
`DefaultPagingPageSize` (100, the `ps` those requests send) as the default page size.

**HasMorePagesInTopLevelFields**: Paging strategy of the metrics search. Calls `HasMorePages` on
the root element with the field names `p` and `ps` and no defaults, so a response without `p` or
`ps` is the last page.

**HasMorePages**: Private static helper shared by both strategies. Reads `total` (default 0), the
page size, and the page index through `TryGetPagingValue`, using the defaults the strategy
supplies (a null default makes a missing field end paging), and returns
`total > max(pageIndex, pageNumber) * pageSize`, computed in 64 bits. It returns false, ending
paging, when `total` is missing, the page size is not positive, a field without a default is
missing, or any of the three fields is present but not a 32-bit integer (for example `1e10`,
`1.5`, or `"1"`). Using the larger of the reported and requested page numbers means paging never
moves backwards.

#### Error Handling

Non-2xx HTTP responses raise `InvalidOperationException` with the message
`HTTP {code} error from server: {detail}`. Every request builds the detail with the private
static helper `GetHttpErrorDetailAsync`, which reads the response body and picks the first
available of:

1. The non-empty `errors[].msg` messages of a SonarQube/SonarCloud error body
   (`{"errors":[{"msg":"..."}]}`), joined with `"; "`; the private static helper
   `ParseSonarErrorMessages` extracts them.
2. The non-empty reason phrase of the response.
3. The name of the status code (for example `NotFound`).

The body comes first because it names the actual cause (for example a branch that does not exist), while the reason
phrase is missing under HTTP/2 and behind proxies that send a status line without one. An error body that cannot be read
(a transport or I/O failure, or content that is already disposed), or that cannot be parsed as SonarQube error JSON
(such as an HTML page from a proxy), falls through to the reason phrase or the status code name and never raises an
exception, because that exception would hide the HTTP error; cancellation still propagates as
`OperationCanceledException`. For a successful (2xx) response, missing required JSON properties raise
`InvalidOperationException` with a descriptive message, and malformed JSON makes `JsonDocument.Parse` raise
`JsonException`, which propagates to the caller uncaught. Paging fields that are missing or not 32-bit integers never
raise an exception; they end paging as described for `HasMorePages`. Invalid arguments to
`GetQualityResultByBranchAsync` (a null, empty, or whitespace server URL or project key) and a branch given together
with a pull request raise `ArgumentException` (or `ArgumentNullException`); these are contract violations that the
`Context` argument validation and `Program.ProcessSonarAnalysis` prevent before the client is called. All exceptions
propagate to `Program.ProcessSonarAnalysis`, which catches `InvalidOperationException` and reports it via
`context.WriteError`.

#### Dependencies

- **SonarQualityResult** — constructed and returned by `GetQualityResultByBranchAsync`.
- **SonarQualityCondition** — constructed and returned in the quality gate conditions flow
  within `GetQualityGateStatusByBranchAsync`; collected into the `Conditions` list of
  `SonarQualityResult`.
- **SonarIssue** — populated from paginated issues responses.
- **SonarHotSpot** — populated from paginated hot-spots responses.
- **System.Net.Http.HttpClient** — .NET runtime HTTP client.
- **System.Text.Json** — .NET runtime JSON parser.

#### Callers

- **Program.ProcessSonarAnalysis** — creates a `SonarQubeClient` and calls
  `GetQualityResultByBranchAsync`.
- **Validation.RunValidationTest** — injects a mock `SonarQubeClient` via
  `context.HttpClientFactory`.
