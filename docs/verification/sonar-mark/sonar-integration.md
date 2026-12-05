## SonarIntegration

### Verification Approach

The SonarIntegration subsystem is verified by subsystem integration tests in
`test/DemaConsulting.SonarMark.Tests/SonarIntegration/SonarIntegrationTests.cs`. These tests exercise
the complete path from `SonarQubeClient.GetQualityResultByBranchAsync` through the JSON parsing and
data assembly logic, using a `MockHttpMessageHandler` that intercepts all HTTP requests and returns
pre-defined JSON responses. No real network calls are made. The tests assert on the returned
`SonarQualityResult` object to confirm that quality gate status, issues, and hot-spots are correctly
fetched, parsed, and assembled.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All tests in `SonarIntegrationTests` pass with zero failures.
- `GetQualityResultByBranchAsync` returns a `SonarQualityResult` containing the quality gate status
  from the mocked `/api/qualitygates/project_status` response.
- `GetQualityResultByBranchAsync` returns a `SonarQualityResult` containing all issues from the mocked
  `/api/issues/search` response.
- `GetQualityResultByBranchAsync` returns a `SonarQualityResult` containing all hot-spots from the
  mocked `/api/hotspots/search` response.
- `GetQualityResultByBranchAsync` throws `ArgumentNullException` when the server URL is null, before
  any HTTP call is made.
- `GetQualityResultByBranchAsync` with a pull request key scopes the quality gate, issues, and
  hot-spots requests to that pull request and sends no branch parameter.
- `GetQualityResultByBranchAsync` throws `InvalidOperationException` when the server returns a
  non-2xx HTTP response.
- `GetQualityResultByBranchAsync` throws `JsonException` when the server returns a malformed JSON body.

### Test Scenarios

**FetchQualityResultReturnsQualityGateStatus**: `SonarQubeClient.GetQualityResultByBranchAsync` with a
mock HTTP handler returns a `SonarQualityResult` whose quality gate status matches the status value in
the canned API response, confirming that the full subsystem data path from HTTP response to result object
is wired correctly.
This scenario is tested by `SonarIntegration_FetchQualityResult_MockedOkResponse_ReturnsQualityGateStatus`.

**FetchQualityResultReturnsIssues**: `SonarQubeClient.GetQualityResultByBranchAsync` with a mock HTTP
handler returns a `SonarQualityResult` containing the issues defined in the canned API response,
confirming that issue parsing and assembly work correctly within the subsystem.
This scenario is tested by `SonarIntegration_FetchQualityResult_MockedIssueInResponse_ReturnsIssues`.

**FetchQualityResultReturnsHotSpots**: `SonarQubeClient.GetQualityResultByBranchAsync` with a mock HTTP
handler returns a `SonarQualityResult` containing the hot-spots defined in the canned API response,
confirming that security hot-spot parsing and assembly work correctly within the subsystem.
This scenario is tested by `SonarIntegration_FetchQualityResult_MockedHotSpotInResponse_ReturnsHotSpots`.

**FetchQualityResultWithPullRequestScopesRequestsToPullRequest**:
`SonarQubeClient.GetQualityResultByBranchAsync` called with the pull request key `42` sends the parsed
query parameter `pullRequest` with exactly the value `42` on each quality gate, issues, and hot-spots
request, sends no `branch` parameter on any request, and returns a `SonarQualityResult` whose
`PullRequest` is `42`, confirming that the subsystem reads and identifies the pull request analysis.
This scenario is tested by `SonarIntegration_FetchQualityResult_WithPullRequest_ScopesRequestsToPullRequest`.

**GetQualityResultNullServerUrlThrowsArgumentNullException**: `SonarQubeClient.GetQualityResultByBranchAsync`
called with a null server URL throws `ArgumentNullException` before any HTTP call is made, confirming
that input validation happens up front within the subsystem.
This scenario is tested by `SonarIntegration_GetQualityResult_NullServerUrl_ThrowsArgumentNullException`.

**GetQualityResultHttpServerErrorThrowsInvalidOperationException**: `SonarQubeClient.GetQualityResultByBranchAsync`
with a mock HTTP handler that returns an HTTP 500 response throws `InvalidOperationException`, confirming
that non-success HTTP responses are surfaced as subsystem errors rather than being silently ignored.
This scenario is tested by `SonarIntegration_GetQualityResult_HttpServerError_ThrowsInvalidOperationException`.

**GetQualityResultMalformedJsonBodyThrowsJsonException**: `SonarQubeClient.GetQualityResultByBranchAsync`
with a mock HTTP handler that returns an HTTP 200 response with a malformed JSON body throws
`JsonException`, confirming that JSON parsing failures propagate to the caller rather than being
swallowed.
This scenario is tested by `SonarIntegration_GetQualityResult_MalformedJsonBody_ThrowsJsonException`.

**ConditionsReturnedInQualityResult**: When the quality gate API response includes a condition entry,
`SonarQubeClient.GetQualityResultByBranchAsync` returns a `SonarQualityResult` whose `Conditions` list
contains all five fields — `Metric`, `Comparator`, `ErrorThreshold`, `ActualValue`, and `Status` —
correctly mapped from the JSON response, confirming that condition data is parsed and propagated without
loss through the subsystem data path.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_WithConditions_ReturnsConditionsInResult`.

**MetricKeysMappedToFriendlyNames**: When the metrics API response includes a key-to-name entry,
`SonarQubeClient.GetQualityResultByBranchAsync` returns a `SonarQualityResult` whose `MetricNames`
dictionary maps the internal metric key to its human-readable display name, confirming that the metric
lookup call is made and its results are included in the result without hardcoding the mapping.
This scenario is tested by
`SonarQubeClient_GetQualityResultByBranchAsync_ValidMetricsResponse_ReturnsFriendlyMetricNames`.
