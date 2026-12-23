### SonarQubeClient

#### Verification Approach

`SonarQubeClient` is verified by unit tests in
`test/DemaConsulting.SonarMark.Tests/SonarIntegration/SonarQubeClientTests.cs`. A
`MockHttpMessageHandler` is injected into the `HttpClient` to intercept all HTTP requests and return
canned JSON responses. This eliminates any network dependency while exercising the complete JSON parsing,
pagination, error-handling, and authentication logic within `SonarQubeClient` itself. Tests that verify
authentication inspect the `Authorization` header on the outgoing `HttpRequestMessage`.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests in `SonarQubeClientTests` pass with zero failures.
- Non-2xx HTTP responses throw `InvalidOperationException` containing the HTTP status code.
- The exception message explains the failure with the server's error messages when the body has
  them, else the reason phrase, else the status code name; a non-JSON body never hides the HTTP
  error.
- Issue and hot-spot pagination accumulates results across all pages into a single list.
- Metric names are read from every page of the metrics search, using the top-level `total`, `p`,
  and `ps` fields, including pages whose entries lack a key or name.
- Paging of every endpoint stops on an empty page, on a page that only repeats earlier entries, and
  on missing or non-integer paging fields, so a misbehaving server cannot make it loop forever.
- A provided token produces a Base64-encoded Basic Authorization header; no token produces no
  Authorization header.
- A pull request is sent, URL-encoded, as the `pullRequest` query parameter in place of `branch` on
  the quality gate, issues, and hot-spots requests only; giving both a branch and a pull request
  throws `ArgumentException`.

#### Test Scenarios

**ConstructorWithAuthTokenCreatesInstance**: `SonarQubeClient` constructed with a non-null token
creates a valid instance, confirming the constructor handles the authenticated code path correctly.
This scenario is tested by `SonarQubeClient_Constructor_WithAuthToken_CreatesInstance`.

**ConstructorWithoutAuthTokenCreatesInstance**: `SonarQubeClient` constructed without a token creates a
valid instance, confirming the constructor handles the unauthenticated code path correctly.
This scenario is tested by `SonarQubeClient_Constructor_WithoutAuthToken_CreatesInstance`.

**ConstructorWithTokenSetsAuthorizationHeader**: When constructed with a token, the `HttpClient`
DefaultRequestHeaders contain a Basic Authorization header with the Base64-encoded token, confirming
that the PAT authentication mechanism is applied correctly.
This scenario is tested by `SonarQubeClient_Constructor_WithToken_SetsAuthorizationHeader`.

**ConstructorWithoutTokenHasNoAuthorizationHeader**: When constructed without a token, no Authorization
header is present on the `HttpClient`, confirming that unauthenticated requests do not carry credentials.
This scenario is tested by `SonarQubeClient_Constructor_WithoutToken_NoAuthorizationHeader`.

**Http401ErrorThrowsInvalidOperationExceptionWithStatusCode**: When the mock handler returns HTTP 401,
`GetQualityResultByBranchAsync` throws `InvalidOperationException` containing the status code,
confirming that authentication failures are surfaced as typed exceptions.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_Http401Error_ThrowsInvalidOperationExceptionWithStatusCode`.

**Http500ErrorThrowsInvalidOperationExceptionWithStatusCode**: When the mock handler returns HTTP 500,
`GetQualityResultByBranchAsync` throws `InvalidOperationException` containing the status code,
confirming that server-side errors are surfaced as typed exceptions.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_Http500Error_ThrowsInvalidOperationExceptionWithStatusCode`.

**ErrorBodyWithEmptyReasonPhraseReportsServerMessages**: When the quality gate request returns HTTP
404 with an empty reason phrase and a body holding two SonarQube `errors[].msg` messages, the
exception message is exactly `HTTP 404 error from server: ` followed by both messages joined with
`; `, confirming that the server's explanation is reported when no reason phrase is sent.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_ErrorBodyWithEmptyReasonPhrase_ReportsServerMessages`.

**NoBodyAndEmptyReasonPhraseReportsStatusCodeName**: When the first request returns HTTP 404 with an
empty body and an empty reason phrase, the exception message is exactly
`HTTP 404 error from server: NotFound`, confirming that the detail is never empty.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_NoBodyAndEmptyReasonPhrase_ReportsStatusCodeName`.

**NonJsonBodyWithReasonPhraseReportsReasonPhrase**: When the paged issues request returns HTTP 502
with the reason phrase `Bad Gateway` and an HTML body, the exception is an
`InvalidOperationException` with the message `HTTP 502 error from server: Bad Gateway`, confirming
that a body which is not JSON does not raise a parse error that hides the HTTP error.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_NonJsonBodyWithReasonPhrase_ReportsReasonPhrase`.

**IssuesPaginatedAcrossTwoPagesAccumulatesAllIssues**: When the mock `/api/issues/search` endpoint
returns results across two pages, the client accumulates all items into a single list in the returned
`SonarQualityResult`, confirming that the pagination loop works correctly.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_IssuesPaginatedAcrossTwoPages_AccumulatesAllIssues`.

**HotSpotsPaginatedAcrossTwoPagesAccumulatesAllHotSpots**: When the mock `/api/hotspots/search` endpoint
returns results across two pages, the client accumulates all items into a single list in the returned
`SonarQualityResult`, confirming that hot-spot pagination works correctly.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_HotSpotsPaginatedAcrossTwoPages_AccumulatesAllHotSpots`.

**ValidMetricsResponseReturnsFriendlyMetricNames**: When the mock `/api/metrics/search` endpoint
returns a metric with a key and a name, the returned `SonarQualityResult` maps the key to the name in
`MetricNames`, confirming that metric names are parsed from the response.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_ValidMetricsResponse_ReturnsFriendlyMetricNames`.

**MetricsPaginatedAcrossTwoPagesReturnsMetricNamesFromAllPages**: When the mock `/api/metrics/search`
endpoint reports `total` 2 and `ps` 1, and the metric `new_reliability_rating` of a quality gate
condition is listed only on page 2, `MetricNames` holds the names from both pages, and the two
metrics requests carry `ps=500` with `p=1` and `p=2`, confirming that every page is read (the
regression of issue #205).
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsPaginatedAcrossTwoPages_ReturnsMetricNamesFromAllPages`.

**MetricsResponseWithoutPagingReadsSinglePage**: When the metrics response has no `total`, `p`, or
`ps` fields, exactly one metrics request is made and its metric name is returned, confirming that a
response without paging fields is treated as the only page.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsResponseWithoutPaging_ReadsSinglePage`.

**EmptyMetricsPageWithLargeTotalStopsPaging**: When the first metrics page is empty but its `total`
claims 1000 metrics at one per page, exactly one metrics request is made and `MetricNames` is empty,
confirming that an empty page ends the retrieval so a misbehaving server cannot cause an endless loop.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_EmptyMetricsPageWithLargeTotal_StopsPaging`.

**MetricsPageWithoutNamesContinuesPaging**: When metrics page 1 holds only an entry without a name
and an entry without a key, and the paging fields show a second page, the client still requests
page 2 and returns only its complete entry, confirming that unusable entries neither stop paging nor
appear in `MetricNames`.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsPageWithoutNames_ContinuesPaging`.

**MetricsServerIgnoresPageParameterStopsOnRepeatedPage**: When the metrics endpoint returns the same
first page (claiming 1000 metrics at one per page) for every request, exactly two metrics requests
are made and the metric name is returned once, confirming that a page repeating earlier entries ends
paging.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsServerIgnoresPageParameter_StopsOnRepeatedPage`.

**IssuesServerIgnoresPageParameterStopsOnRepeatedPage**: When the issues endpoint returns the same
first page (with `paging.pageIndex` 1 and a total of 1000 at one per page) for every request,
exactly two issues requests are made and the issue is returned once, confirming that the shared
paging loop guards the `paging`-object endpoints as well.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_IssuesServerIgnoresPageParameter_StopsOnRepeatedPage`.

**MetricsNonIntegerTotalTreatsAsLastPage**: When the metrics `total` is `1e10`, which is not a 32-bit
integer, no exception is raised, exactly one metrics request is made, and its metric name is
returned, confirming that invalid paging fields end paging.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsNonIntegerTotal_TreatsAsLastPage`.

**MetricsPageIndexMissingOrInvalidTreatsAsLastPage**: When a metrics response has `total` 2 and `ps`
1 but its `p` is missing, the string `"1"`, or `1.5`, exactly one metrics request is made and its
metric name is returned, confirming that a missing or invalid page index ends paging.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsPageIndexMissingOrInvalid_TreatsAsLastPage`.

**MetricsSecondPageHttpErrorThrowsInvalidOperationException**: When metrics page 1 indicates a second
page and the page 2 request returns HTTP 500 with the reason phrase `Internal Server Error`, the
client throws `InvalidOperationException` with the message
`HTTP 500 error from server: Internal Server Error`, confirming that a failure on a later page is
reported like any other HTTP error.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_MetricsSecondPageHttpError_ThrowsInvalidOperationException`.

**ValidQualityGateResponseReturnsQualityGateStatus**: `GetQualityResultByBranchAsync` with a fully configured mock
handler returns a `SonarQualityResult` whose quality gate status, project name, and metric conditions match the canned
API responses, confirming the complete happy-path flow. This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_ValidQualityGateResponse_ReturnsQualityGateStatus`.

**NullServerUrlThrowsArgumentNullException**: Passing `null` as the server URL throws
`ArgumentNullException`, confirming that null inputs are rejected at the method boundary.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_NullServerUrl_ThrowsArgumentNullException`.

**WhitespaceServerUrlThrowsArgumentException**: Passing a whitespace-only string as the server URL
throws `ArgumentException`, confirming that empty server URLs are rejected before any HTTP call is made.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_WhitespaceServerUrl_ThrowsArgumentException`.

**NullProjectKeyThrowsArgumentNullException**: Passing `null` as the project key throws
`ArgumentNullException`, confirming that null project keys are rejected at the method boundary.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_NullProjectKey_ThrowsArgumentNullException`.

**WhitespaceProjectKeyThrowsArgumentException**: Passing a whitespace-only string as the project key
throws `ArgumentException`, confirming that empty project keys are rejected before any HTTP call is made.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_WhitespaceProjectKey_ThrowsArgumentException`.

**WithBranchIncludesBranchInAllRequests**: When `GetQualityResultByBranchAsync` is called with the
branch `feature-branch`, the parsed `branch` query parameter of each branch-scoped request (quality
gate, issues, and hot-spots) is exactly `feature-branch`. The component show and metrics search
requests are branch-agnostic and carry no `branch` parameter.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_WithBranch_IncludesBranchInAllRequests`.

**WithPullRequestIncludesPullRequestInAllRequests**: When `GetQualityResultByBranchAsync` is called
with the pull request key `42`, the parsed `pullRequest` query parameter of each quality gate,
issues, and hot-spots request is exactly `42` (so a key such as `420` would not pass), no request
includes a `branch` parameter, and the returned result's `PullRequest` is the key. The component
show and metrics search requests carry no `pullRequest` parameter.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_WithPullRequest_IncludesPullRequestInAllRequests`.

**PullRequestWithReservedCharacterUrlEncodesPullRequest**: When `GetQualityResultByBranchAsync` is
called with the pull request key `pr/42`, each quality gate, issues, and hot-spots request carries
`pullRequest=pr%2F42`, confirming that the key is URL-encoded as an opaque string.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_PullRequestWithReservedCharacter_UrlEncodesPullRequest`.

**BranchAndPullRequestThrowsArgumentException**: When `GetQualityResultByBranchAsync` is called with
both a branch and a pull request, it throws `ArgumentException` and sends no request, confirming the
defensive check on the method contract.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_BranchAndPullRequest_ThrowsArgumentException`.

**WithConditionsReturnsConditionsInResult**: When the quality gate API response contains a condition
entry, `GetQualityResultByBranchAsync` returns a `SonarQualityResult` whose `Conditions` list has
exactly one entry with all five fields (`Metric`, `Comparator`, `ErrorThreshold`, `ActualValue`,
`Status`) correctly mapped from the JSON response, confirming that condition data is parsed and
propagated without loss.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_WithConditions_ReturnsConditionsInResult`.
