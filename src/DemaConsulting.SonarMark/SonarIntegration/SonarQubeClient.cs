// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DemaConsulting.SonarMark.ReportGeneration;

namespace DemaConsulting.SonarMark.SonarIntegration;

/// <summary>
///     Client for fetching quality information from SonarQube/SonarCloud analysis
/// </summary>
/// <remarks>
///     This client's primary responsibility is to retrieve analysis quality results
///     including quality gate status and conditions. It handles waiting for tasks
///     to complete and fetching associated quality data. The results are read for the
///     main branch, a named branch, or a pull request.
///     <para>
///         Thread safety: concurrent calls to <see cref="GetQualityResultByBranchAsync"/>
///         on the same instance are permitted. <see cref="System.Net.Http.HttpClient"/>
///         supports concurrent HTTP requests, and all fields are read-only after
///         construction. <see cref="Dispose"/> must not be called while any async
///         operation is outstanding.
///     </para>
/// </remarks>
internal sealed class SonarQubeClient : IDisposable
{
    /// <summary>
    ///     Page size requested from the metrics search API; 500 is the largest size the server accepts
    /// </summary>
    private const int MetricsPageSize = 500;

    /// <summary>
    ///     Page size assumed when an issues or hot-spots <c>paging</c> object omits <c>pageSize</c>; matches
    ///     the <c>ps=100</c> those requests send
    /// </summary>
    private const int DefaultPagingPageSize = 100;

    /// <summary>
    ///     HTTP client for making API requests
    /// </summary>
    private readonly HttpClient _httpClient;

    /// <summary>
    ///     Indicates whether this instance owns the HttpClient
    /// </summary>
    private readonly bool _ownsHttpClient;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SonarQubeClient"/> class
    /// </summary>
    /// <param name="authToken">Optional authentication token (PAT)</param>
    public SonarQubeClient(string? authToken = null)
        : this(CreateHttpClient(authToken), true)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SonarQubeClient"/> class with a custom HttpClient
    /// </summary>
    /// <param name="httpClient">HTTP client to use for requests</param>
    /// <param name="ownsHttpClient">Whether this instance should dispose the HttpClient</param>
    internal SonarQubeClient(HttpClient httpClient, bool ownsHttpClient = false)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _ownsHttpClient = ownsHttpClient;
    }

    /// <summary>
    ///     Gets the quality analysis results from SonarQube/SonarCloud using project key and branch or pull request
    /// </summary>
    /// <remarks>
    ///     The branch or pull request scopes the quality gate, issue, and hot-spot requests; the project name
    ///     and metric names do not vary by analysis and are read without it. A pull request analysis holds
    ///     only new-code issues and hot-spots, and its quality gate uses only new-code conditions.
    ///     Performs several HTTP GET requests to <paramref name="serverUrl"/>.
    /// </remarks>
    /// <param name="serverUrl">Server URL</param>
    /// <param name="projectKey">Project key</param>
    /// <param name="branch">
    ///     Branch name (optional); null or whitespace reads the main branch unless
    ///     <paramref name="pullRequest"/> is given.
    /// </param>
    /// <param name="pullRequest">
    ///     Pull request key (optional), an opaque string as shown by the server; null or whitespace reads no
    ///     pull request. Cannot be combined with <paramref name="branch"/>.
    /// </param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>
    ///     Quality analysis results including quality gate status, conditions, issues, and hot-spots; the
    ///     result's <see cref="SonarQualityResult.PullRequest"/> is the pull request key, or null when none was given.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="serverUrl"/> or <paramref name="projectKey"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="serverUrl"/> or <paramref name="projectKey"/> is empty or whitespace, or
    ///     when both <paramref name="branch"/> and <paramref name="pullRequest"/> are given.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when request fails</exception>
    /// <exception cref="JsonException">Thrown when a response body contains malformed JSON.</exception>
    public async Task<SonarQualityResult> GetQualityResultByBranchAsync(
        string serverUrl,
        string projectKey,
        string? branch = null,
        string? pullRequest = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serverUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectKey);

        // A branch and a pull request are separate analyses; reading both at once has no meaning
        if (!string.IsNullOrWhiteSpace(branch) && !string.IsNullOrWhiteSpace(pullRequest))
        {
            throw new ArgumentException("A branch and a pull request cannot be used together.", nameof(pullRequest));
        }

        // Normalize an empty pull request key to "no pull request"
        var pullRequestKey = string.IsNullOrWhiteSpace(pullRequest) ? null : pullRequest;

        // Fetch the project name
        var projectName = await GetProjectNameByKeyAsync(serverUrl, projectKey, cancellationToken)
            .ConfigureAwait(false);

        // Fetch the quality gate status for the branch or pull request
        var (qualityGateStatus, conditions) = await GetQualityGateStatusByBranchAsync(
            serverUrl,
            projectKey,
            branch,
            pullRequestKey,
            cancellationToken).ConfigureAwait(false);

        // Fetch metric names to provide friendly names in the report
        var metricNames = await GetMetricNamesByServerAsync(serverUrl, cancellationToken).ConfigureAwait(false);

        // Fetch issues
        var issues = await GetIssuesAsync(serverUrl, projectKey, branch, pullRequestKey, cancellationToken)
            .ConfigureAwait(false);

        // Fetch hot-spots
        var hotSpots = await GetHotSpotsAsync(serverUrl, projectKey, branch, pullRequestKey, cancellationToken)
            .ConfigureAwait(false);

        return new SonarQualityResult(
            serverUrl,
            projectKey,
            projectName,
            qualityGateStatus,
            conditions,
            metricNames,
            issues,
            hotSpots)
        {
            PullRequest = pullRequestKey
        };
    }

    /// <summary>
    ///     Appends the analysis scope (pull request or branch) query parameter to an API URL
    /// </summary>
    /// <remarks>
    ///     Shared by every project-scoped request so they all read the same analysis. A pull request takes
    ///     the <c>pullRequest</c> parameter in place of <c>branch</c>; the value is URL-encoded because keys
    ///     and branch names are opaque strings that may contain reserved characters. Pure function.
    /// </remarks>
    /// <param name="url">API URL that already contains at least one query parameter</param>
    /// <param name="branch">Branch name; null or whitespace adds no branch parameter</param>
    /// <param name="pullRequest">Pull request key; null or whitespace adds no pull request parameter</param>
    /// <returns>
    ///     <paramref name="url"/> with <c>&amp;pullRequest=</c> when a pull request is given, else with
    ///     <c>&amp;branch=</c> when a branch is given, else unchanged
    /// </returns>
    private static string AppendAnalysisScope(string url, string? branch, string? pullRequest)
    {
        if (!string.IsNullOrWhiteSpace(pullRequest))
        {
            return $"{url}&pullRequest={Uri.EscapeDataString(pullRequest)}";
        }

        if (!string.IsNullOrWhiteSpace(branch))
        {
            return $"{url}&branch={Uri.EscapeDataString(branch)}";
        }

        return url;
    }

    /// <summary>
    ///     Gets the project name from SonarQube/SonarCloud
    /// </summary>
    /// <param name="serverUrl">Server URL</param>
    /// <param name="projectKey">Project key</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Project name</returns>
    /// <exception cref="InvalidOperationException">Thrown when response is invalid</exception>
    /// <exception cref="JsonException">Thrown when the response body contains malformed JSON.</exception>
    private async Task<string> GetProjectNameByKeyAsync(
        string serverUrl,
        string projectKey,
        CancellationToken cancellationToken)
    {
        // Build API URL for component information
        var url = $"{serverUrl.TrimEnd('/')}/api/components/show?component={Uri.EscapeDataString(projectKey)}";

        // Fetch component data from server
        using var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            // Report the server's own explanation of the failure, not just the status code
            var detail = await GetHttpErrorDetailAsync(response, cancellationToken).ConfigureAwait(false);
            throw new InvalidOperationException(
                $"HTTP {(int)response.StatusCode} error from server: {detail}");
        }

        // Parse JSON response
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var jsonDoc = JsonDocument.Parse(content);

        // Extract component element from response
        var root = jsonDoc.RootElement;
        if (!root.TryGetProperty("component", out var component))
        {
            throw new InvalidOperationException("Invalid component response: missing 'component' property");
        }

        // Extract project name from component
        if (!component.TryGetProperty("name", out var nameElement))
        {
            throw new InvalidOperationException("Invalid component response: missing 'name' property");
        }

        // Return project name, or fallback to project key if name is null or empty
        var name = nameElement.GetString();
        return string.IsNullOrEmpty(name) ? projectKey : name;
    }

    /// <summary>
    ///     Gets the quality gate status for a branch or pull request
    /// </summary>
    /// <param name="serverUrl">Server URL</param>
    /// <param name="projectKey">Project key</param>
    /// <param name="branch">Branch name (optional)</param>
    /// <param name="pullRequest">Pull request key (optional); takes the place of the branch when given</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Quality gate status and conditions</returns>
    /// <exception cref="InvalidOperationException">Thrown when response is invalid</exception>
    /// <exception cref="JsonException">Thrown when the response body contains malformed JSON.</exception>
    private async Task<(string QualityGateStatus, List<SonarQualityCondition> Conditions)>
        GetQualityGateStatusByBranchAsync(
            string serverUrl,
            string projectKey,
            string? branch,
            string? pullRequest,
            CancellationToken cancellationToken)
    {
        // Build API URL with project key and optional branch or pull request parameter
        var url = AppendAnalysisScope(
            $"{serverUrl.TrimEnd('/')}/api/qualitygates/project_status?projectKey={Uri.EscapeDataString(projectKey)}",
            branch,
            pullRequest);

        // Fetch quality gate status from server
        using var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            // Report the server's own explanation of the failure, not just the status code
            var detail = await GetHttpErrorDetailAsync(response, cancellationToken).ConfigureAwait(false);
            throw new InvalidOperationException(
                $"HTTP {(int)response.StatusCode} error from server: {detail}");
        }

        // Parse JSON response
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var jsonDoc = JsonDocument.Parse(content);

        // Extract project status element from response
        var root = jsonDoc.RootElement;
        if (!root.TryGetProperty("projectStatus", out var projectStatus))
        {
            throw new InvalidOperationException("Invalid quality gate response: missing 'projectStatus' property");
        }

        // Extract quality gate status value
        if (!projectStatus.TryGetProperty("status", out var statusElement))
        {
            throw new InvalidOperationException("Invalid quality gate response: missing 'status' property");
        }

        var qualityGateStatus = statusElement.GetString() ?? "NONE";

        // Parse quality gate conditions from response
        var conditions = ParseQualityGateConditions(projectStatus);

        return (qualityGateStatus, conditions);
    }

    /// <summary>
    ///     Parses quality gate conditions from a JSON element
    /// </summary>
    /// <param name="projectStatus">Project status JSON element</param>
    /// <returns>List of quality gate conditions</returns>
    private static List<SonarQualityCondition> ParseQualityGateConditions(JsonElement projectStatus)
    {
        if (!projectStatus.TryGetProperty("conditions", out var conditionsElement) ||
            conditionsElement.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return conditionsElement.EnumerateArray()
            .Select(ParseQualityGateCondition)
            .ToList();
    }

    /// <summary>
    ///     Parses a single quality gate condition from a JSON element
    /// </summary>
    /// <param name="condition">Condition JSON element</param>
    /// <returns>Parsed quality gate condition</returns>
    private static SonarQualityCondition ParseQualityGateCondition(JsonElement condition)
    {
        var metric = GetStringProperty(condition, "metricKey", string.Empty);
        var comparator = GetStringProperty(condition, "comparator", string.Empty);
        var errorThreshold = GetNullableStringProperty(condition, "errorThreshold");
        var actualValue = GetNullableStringProperty(condition, "actualValue");
        var conditionStatus = GetStringProperty(condition, "status", "NONE");

        return new SonarQualityCondition(metric, comparator, errorThreshold, actualValue, conditionStatus);
    }

    /// <summary>
    ///     Gets issues from SonarQube/SonarCloud using server-side pagination
    /// </summary>
    /// <param name="serverUrl">Server URL</param>
    /// <param name="projectKey">Project key</param>
    /// <param name="branch">Branch name (optional)</param>
    /// <param name="pullRequest">Pull request key (optional); takes the place of the branch when given</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of all issues accumulated across all pages</returns>
    /// <exception cref="InvalidOperationException">Thrown when response is invalid or an HTTP error occurs</exception>
    /// <remarks>
    ///     Issues are fetched with server-side pagination. The method loops until all pages have been
    ///     retrieved, accumulating results into a single list. This ensures completeness regardless of
    ///     how many items the server returns per page.
    /// </remarks>
    private async Task<List<SonarIssue>> GetIssuesAsync(
        string serverUrl,
        string projectKey,
        string? branch,
        string? pullRequest,
        CancellationToken cancellationToken)
    {
        // Build base API URL with project key, issue statuses filter, and optional branch or pull request
        var baseUrl = AppendAnalysisScope(
            $"{serverUrl.TrimEnd('/')}/api/issues/search?componentKeys={Uri.EscapeDataString(projectKey)}&issueStatuses=OPEN,CONFIRMED&ps=100",
            branch,
            pullRequest);

        // Delegate to the shared pagination helper, accumulating all issue pages
        return await FetchPaginatedAsync(baseUrl, "issues", ParseIssue, HasMorePagesInPagingObject, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Parses a single issue from a JSON element
    /// </summary>
    /// <param name="issue">Issue JSON element</param>
    /// <returns>Parsed issue</returns>
    private static SonarIssue ParseIssue(JsonElement issue)
    {
        var key = GetStringProperty(issue, "key", string.Empty);
        var rule = GetStringProperty(issue, "rule", string.Empty);
        var severity = GetStringProperty(issue, "severity", string.Empty);
        var component = GetStringProperty(issue, "component", string.Empty);
        var line = GetIntProperty(issue, "line");
        var message = GetStringProperty(issue, "message", string.Empty);
        var type = GetStringProperty(issue, "type", string.Empty);

        return new SonarIssue(key, rule, severity, component, line, message, type);
    }

    /// <summary>
    ///     Gets security hot-spots from SonarQube/SonarCloud using server-side pagination
    /// </summary>
    /// <param name="serverUrl">Server URL</param>
    /// <param name="projectKey">Project key</param>
    /// <param name="branch">Branch name (optional)</param>
    /// <param name="pullRequest">Pull request key (optional); takes the place of the branch when given</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of all hot-spots accumulated across all pages</returns>
    /// <exception cref="InvalidOperationException">Thrown when response is invalid or an HTTP error occurs</exception>
    /// <remarks>
    ///     Hot-spots are fetched with server-side pagination. The method loops until all pages have been
    ///     retrieved, accumulating results into a single list. This ensures completeness regardless of
    ///     how many items the server returns per page.
    /// </remarks>
    private async Task<List<SonarHotSpot>> GetHotSpotsAsync(
        string serverUrl,
        string projectKey,
        string? branch,
        string? pullRequest,
        CancellationToken cancellationToken)
    {
        // Build base API URL with project key, page size, and optional branch or pull request
        var baseUrl = AppendAnalysisScope(
            $"{serverUrl.TrimEnd('/')}/api/hotspots/search?projectKey={Uri.EscapeDataString(projectKey)}&ps=100",
            branch,
            pullRequest);

        // Delegate to the shared pagination helper, accumulating all hot-spot pages
        return await FetchPaginatedAsync(baseUrl, "hotspots", ParseHotSpot, HasMorePagesInPagingObject, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Fetches all pages from a paginated API endpoint and accumulates results
    /// </summary>
    /// <typeparam name="T">Type of item returned per page</typeparam>
    /// <param name="baseUrl">Base URL including all query parameters except the page number</param>
    /// <param name="itemsPropertyName">JSON property name that holds the items array on each page</param>
    /// <param name="parseItem">
    ///     Function that parses one element of the items array; returns null for an element that holds
    ///     no usable item, which is then left out of the result but still counts as a page entry
    /// </param>
    /// <param name="hasMorePages">
    ///     Function that decides from the root element of a page and the requested page number whether
    ///     more pages remain, because each endpoint reports paging in its own way
    /// </param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of all items accumulated across all pages</returns>
    /// <exception cref="InvalidOperationException">Thrown when an HTTP error occurs or the items property is missing</exception>
    /// <exception cref="JsonException">Thrown when a response body contains malformed JSON.</exception>
    /// <remarks>
    ///     Requests <c>&amp;p=1</c>, <c>&amp;p=2</c>, and so on until <paramref name="hasMorePages"/> reports the
    ///     last page. Whatever the endpoint reports, the loop also stops when a page adds no new entries:
    ///     an empty page, or a page whose entries all repeat earlier ones (as from a server or proxy that
    ///     ignores the page parameter and returns the same page again). Entries are compared by their raw
    ///     JSON, so a repeated entry is never added twice. These guards keep a misbehaving server from
    ///     making the loop run forever.
    /// </remarks>
    private async Task<List<T>> FetchPaginatedAsync<T>(
        string baseUrl,
        string itemsPropertyName,
        Func<JsonElement, T?> parseItem,
        Func<JsonElement, int, bool> hasMorePages,
        CancellationToken cancellationToken)
        where T : class
    {
        // Accumulate results across all pages, remembering every entry seen to detect repeated pages
        var allItems = new List<T>();
        var seenEntries = new HashSet<string>(StringComparer.Ordinal);
        var pageNumber = 1;

        do
        {
            // Fetch the current page from the server and dispose the response when done
            var url = $"{baseUrl}&p={pageNumber}";
            using var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                // Report the server's own explanation of the failure, not just the status code
                var detail = await GetHttpErrorDetailAsync(response, cancellationToken).ConfigureAwait(false);
                throw new InvalidOperationException(
                    $"HTTP {(int)response.StatusCode} error from server: {detail}");
            }

            // Parse JSON response and dispose the document after extracting needed data
            var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            using var jsonDoc = JsonDocument.Parse(content);
            var root = jsonDoc.RootElement;

            // Extract the items array of the current page
            if (!root.TryGetProperty(itemsPropertyName, out var itemsElement))
            {
                throw new InvalidOperationException(
                    $"Invalid response: missing '{itemsPropertyName}' property");
            }

            // Parse and accumulate only the entries not seen on an earlier page
            var newEntryCount = 0;
            if (itemsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var entry in itemsElement.EnumerateArray())
                {
                    if (!seenEntries.Add(entry.GetRawText()))
                    {
                        continue;
                    }

                    newEntryCount++;
                    var item = parseItem(entry);
                    if (item != null)
                    {
                        allItems.Add(item);
                    }
                }
            }

            // Stop on a page that adds nothing new, or when the endpoint reports the last page
            if (newEntryCount == 0 || !hasMorePages(root, pageNumber))
            {
                break;
            }

            pageNumber++;
        }
        while (true);

        return allItems;
    }

    /// <summary>
    ///     Determines whether more pages remain from the <c>paging</c> object of an issues or hot-spots response
    /// </summary>
    /// <param name="root">Root JSON element of the response</param>
    /// <param name="pageNumber">Page number that was requested</param>
    /// <returns>True if more pages remain; false when they do not or the <c>paging</c> object is missing</returns>
    private static bool HasMorePagesInPagingObject(JsonElement root, int pageNumber)
    {
        return root.TryGetProperty("paging", out var pagingElement) &&
               HasMorePages(pagingElement, pageNumber, "pageIndex", pageNumber, "pageSize", DefaultPagingPageSize);
    }

    /// <summary>
    ///     Determines whether more pages remain from the top-level <c>total</c>, <c>p</c>, and <c>ps</c>
    ///     fields of a metrics search response
    /// </summary>
    /// <param name="root">Root JSON element of the response</param>
    /// <param name="pageNumber">Page number that was requested</param>
    /// <returns>
    ///     True if more pages remain; false when they do not or <c>total</c>, <c>p</c>, or <c>ps</c> is missing
    /// </returns>
    private static bool HasMorePagesInTopLevelFields(JsonElement root, int pageNumber)
    {
        return HasMorePages(root, pageNumber, "p", null, "ps", null);
    }

    /// <summary>
    ///     Determines whether more pages remain from the paging fields of a response
    /// </summary>
    /// <param name="pagingElement">JSON element that holds the <c>total</c>, page index, and page size fields</param>
    /// <param name="pageNumber">Page number that was requested; used when the reported page index is lower</param>
    /// <param name="pageIndexName">Name of the page index field</param>
    /// <param name="defaultPageIndex">Page index used when the page index field is missing; null ends paging</param>
    /// <param name="pageSizeName">Name of the page size field</param>
    /// <param name="defaultPageSize">Page size used when the page size field is missing; null ends paging</param>
    /// <returns>
    ///     True if <c>total</c> exceeds the items covered by the pages read so far; false when it does not,
    ///     when <c>total</c> is missing, when the page size is not positive, when a field without a default
    ///     is missing, or when any of the fields is present but not a 32-bit integer (treated as the last page)
    /// </returns>
    private static bool HasMorePages(
        JsonElement pagingElement,
        int pageNumber,
        string pageIndexName,
        int? defaultPageIndex,
        string pageSizeName,
        int? defaultPageSize)
    {
        if (!TryGetPagingValue(pagingElement, "total", 0, out var total) ||
            !TryGetPagingValue(pagingElement, pageSizeName, defaultPageSize, out var pageSize) ||
            !TryGetPagingValue(pagingElement, pageIndexName, defaultPageIndex, out var pageIndex) ||
            pageSize <= 0)
        {
            return false;
        }

        // Never move backwards: use the requested page when the reported page is lower
        return total > (long)Math.Max(pageNumber, pageIndex) * pageSize;
    }

    /// <summary>
    ///     Reads one paging field of a response
    /// </summary>
    /// <param name="element">JSON element that holds the field</param>
    /// <param name="propertyName">Field name</param>
    /// <param name="defaultValue">Value used when the field is missing; null when the field is required</param>
    /// <param name="value">Field value, or <paramref name="defaultValue"/> when the field is missing</param>
    /// <returns>
    ///     False when the field is present but not a 32-bit integer, or missing without a default; otherwise true
    /// </returns>
    private static bool TryGetPagingValue(JsonElement element, string propertyName, int? defaultValue, out int value)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            value = defaultValue ?? 0;
            return defaultValue.HasValue;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out value))
        {
            return true;
        }

        value = 0;
        return false;
    }

    /// <summary>
    ///     Parses a single hot-spot from a JSON element
    /// </summary>
    /// <param name="hotSpot">Hot-spot JSON element</param>
    /// <returns>Parsed hot-spot</returns>
    private static SonarHotSpot ParseHotSpot(JsonElement hotSpot)
    {
        var key = GetStringProperty(hotSpot, "key", string.Empty);
        var component = GetStringProperty(hotSpot, "component", string.Empty);
        var line = GetIntProperty(hotSpot, "line");
        var message = GetStringProperty(hotSpot, "message", string.Empty);
        var securityCategory = GetStringProperty(hotSpot, "securityCategory", string.Empty);
        var vulnerabilityProbability = GetStringProperty(hotSpot, "vulnerabilityProbability", string.Empty);

        return new SonarHotSpot(key, component, line, message, securityCategory, vulnerabilityProbability);
    }

    /// <summary>
    ///     Gets metric names from the SonarQube/SonarCloud API, reading every page of the metrics search
    /// </summary>
    /// <param name="serverUrl">Server URL</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Dictionary mapping metric keys to friendly names</returns>
    /// <exception cref="InvalidOperationException">Thrown when response is invalid or an HTTP error occurs</exception>
    /// <exception cref="JsonException">Thrown when the response body contains malformed JSON.</exception>
    /// <remarks>
    ///     The metrics search API is paginated (100 metrics per page by default), so reading only the
    ///     first page left the names of later metrics, such as <c>new_reliability_rating</c>, unknown.
    ///     Unlike the issues and hot-spots APIs, it reports paging as the top-level <c>total</c>,
    ///     <c>p</c>, and <c>ps</c> fields rather than a <c>paging</c> object, so the shared
    ///     <see cref="FetchPaginatedAsync{T}"/> loop is given <see cref="HasMorePagesInTopLevelFields"/>.
    /// </remarks>
    private async Task<IReadOnlyDictionary<string, string>> GetMetricNamesByServerAsync(
        string serverUrl,
        CancellationToken cancellationToken)
    {
        // Build API URL for metrics search with the largest page size to minimize requests
        var baseUrl = $"{serverUrl.TrimEnd('/')}/api/metrics/search?ps={MetricsPageSize}";

        // Fetch every page of metrics through the shared pagination helper
        var metrics = await FetchPaginatedAsync(
                baseUrl,
                "metrics",
                ParseMetricName,
                HasMorePagesInTopLevelFields,
                cancellationToken)
            .ConfigureAwait(false);

        // Build dictionary of metric keys to friendly names
        var metricNames = new Dictionary<string, string>();
        foreach (var metric in metrics)
        {
            metricNames[metric.Key] = metric.Name;
        }

        return metricNames;
    }

    /// <summary>
    ///     Parses the key and friendly name of a single metric from a JSON element
    /// </summary>
    /// <param name="metric">Metric JSON element</param>
    /// <returns>Parsed metric name, or null when the metric has no key or no name</returns>
    private static MetricName? ParseMetricName(JsonElement metric)
    {
        var key = GetNullableStringProperty(metric, "key");
        var name = GetNullableStringProperty(metric, "name");
        return string.IsNullOrEmpty(key) || string.IsNullOrEmpty(name)
            ? null
            : new MetricName(key, name);
    }

    /// <summary>
    ///     Key and friendly name of a metric read from the metrics search
    /// </summary>
    /// <param name="Key">Metric key, for example <c>new_coverage</c></param>
    /// <param name="Name">Friendly name, for example <c>Coverage on New Code</c></param>
    private sealed record MetricName(string Key, string Name);

    /// <summary>
    ///     Builds the detail text that explains why the server rejected a request
    /// </summary>
    /// <remarks>
    ///     Every failed request reports <c>HTTP {code} error from server: {detail}</c>, and this helper
    ///     supplies the detail so that all requests explain failures the same way. The reason phrase alone
    ///     is not enough: HTTP/2 has no reason phrase, and some reverse proxies send a status line with
    ///     none, which left the user with an empty explanation. SonarQube/SonarCloud put the actual cause
    ///     in the body as <c>{"errors":[{"msg":"..."}]}</c> (for example a branch that does not exist), so
    ///     the detail is chosen in this order:
    ///     <list type="number">
    ///         <item>The non-empty <c>errors[].msg</c> messages of the body, joined with <c>"; "</c>.</item>
    ///         <item>The non-empty reason phrase of the response.</item>
    ///         <item>The name of the status code (for example <c>NotFound</c>).</item>
    ///     </list>
    ///     The helper never fails because of the body: a body that cannot be read (a transport or I/O
    ///     failure, or content that is already disposed) or is not SonarQube error JSON falls through to
    ///     the next choice, because an exception here would hide the HTTP error the caller is about to
    ///     report. Cancellation is not a body failure and still propagates. Reads the response body
    ///     (network I/O); otherwise free of side effects and safe for concurrent use on different
    ///     responses.
    /// </remarks>
    /// <param name="response">Failed HTTP response whose body has not yet been read. Must not be null.</param>
    /// <param name="cancellationToken">Cancellation token for reading the response body</param>
    /// <returns>Non-empty detail text describing the failure</returns>
    /// <exception cref="OperationCanceledException">
    ///     Thrown when <paramref name="cancellationToken"/> is canceled while the body is read.
    /// </exception>
    private static async Task<string> GetHttpErrorDetailAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        // Read the body; a body that cannot be read (transport or I/O failure, or disposed content)
        // just means the server's message is unavailable. OperationCanceledException is not caught,
        // so cancellation still propagates to the caller
        string? body;
        try
        {
            body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or ObjectDisposedException)
        {
            body = null;
        }

        // Prefer the server's own error messages, which name the actual cause
        var serverMessages = ParseSonarErrorMessages(body);
        if (!string.IsNullOrEmpty(serverMessages))
        {
            return serverMessages;
        }

        // Fall back to the reason phrase, when the server or proxy sent one
        if (!string.IsNullOrWhiteSpace(response.ReasonPhrase))
        {
            return response.ReasonPhrase;
        }

        // Fall back to the status code name, which is always available
        return response.StatusCode.ToString();
    }

    /// <summary>
    ///     Extracts the error messages from a SonarQube/SonarCloud error response body
    /// </summary>
    /// <remarks>
    ///     SonarQube/SonarCloud web API errors have the body <c>{"errors":[{"msg":"..."}]}</c>. Any other
    ///     body (empty, HTML from a proxy, malformed JSON, or JSON of another shape) yields null so that
    ///     <see cref="GetHttpErrorDetailAsync"/> can fall back to other detail; this method never throws
    ///     for any body content. Pure function.
    /// </remarks>
    /// <param name="body">Response body text; null or whitespace yields null</param>
    /// <returns>
    ///     The non-whitespace <c>errors[].msg</c> values joined with <c>"; "</c>, or null when the body
    ///     holds no such message
    /// </returns>
    private static string? ParseSonarErrorMessages(string? body)
    {
        // An empty body cannot hold an error message
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            // Locate the errors array; any other JSON shape is not a SonarQube error body
            using var jsonDoc = JsonDocument.Parse(body);
            var root = jsonDoc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("errors", out var errorsElement) ||
                errorsElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            // Collect every non-empty string message, skipping entries of any other shape
            var messages = errorsElement.EnumerateArray()
                .Where(error => error.ValueKind == JsonValueKind.Object)
                .Select(error => error.TryGetProperty("msg", out var msgElement) &&
                                 msgElement.ValueKind == JsonValueKind.String
                    ? msgElement.GetString()
                    : null)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToList();

            return messages.Count > 0 ? string.Join("; ", messages) : null;
        }
        catch (JsonException)
        {
            // A body that is not JSON (for example an HTML error page) holds no SonarQube message
            return null;
        }
    }

    /// <summary>
    ///     Gets a string property from a JSON element with a default value
    /// </summary>
    /// <param name="element">JSON element</param>
    /// <param name="propertyName">Property name</param>
    /// <param name="defaultValue">Default value if property is missing</param>
    /// <returns>Property value or default</returns>
    private static string GetStringProperty(JsonElement element, string propertyName, string defaultValue)
    {
        return element.TryGetProperty(propertyName, out var property)
            ? property.GetString() ?? defaultValue
            : defaultValue;
    }

    /// <summary>
    ///     Gets a nullable string property from a JSON element
    /// </summary>
    /// <param name="element">JSON element</param>
    /// <param name="propertyName">Property name</param>
    /// <returns>Property value or null</returns>
    private static string? GetNullableStringProperty(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) ? property.GetString() : null;
    }

    /// <summary>
    ///     Gets an integer property from a JSON element
    /// </summary>
    /// <param name="element">JSON element</param>
    /// <param name="propertyName">Property name</param>
    /// <returns>Property value or null if missing or not a 32-bit integer</returns>
    private static int? GetIntProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var property) &&
            property.ValueKind == JsonValueKind.Number &&
            property.TryGetInt32(out var value))
        {
            return value;
        }

        return null;
    }

    /// <summary>
    ///     Disposes the HTTP client if owned by this instance
    /// </summary>
    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    /// <summary>
    ///     Creates an HTTP client with optional authentication
    /// </summary>
    /// <param name="authToken">Optional authentication token</param>
    /// <returns>Configured HTTP client</returns>
    internal static HttpClient CreateHttpClient(string? authToken)
    {
        var client = new HttpClient();

        if (!string.IsNullOrWhiteSpace(authToken))
        {
            // SonarQube uses Basic authentication with token as username and empty password
            var authValue = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{authToken}:"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authValue);
        }

        return client;
    }
}
