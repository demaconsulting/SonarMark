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

using System.Net;
using DemaConsulting.SonarMark.SonarIntegration;
using Xunit;

namespace DemaConsulting.SonarMark.Tests.SonarIntegration;

/// <summary>
///     Tests for SonarQubeClient class
/// </summary>
public class SonarQubeClientTests
{
    /// <summary>
    ///     Test that constructor with auth token creates instance
    /// </summary>
    [Fact]
    public void SonarQubeClient_Constructor_WithAuthToken_CreatesInstance()
    {
        // Act - create client with authentication token
        using var client = new SonarQubeClient("test-token");

        // Assert - verify client was created
        Assert.NotNull(client);
    }

    /// <summary>
    ///     Test that constructor without auth token creates instance
    /// </summary>
    [Fact]
    public void SonarQubeClient_Constructor_WithoutAuthToken_CreatesInstance()
    {
        // Act - create client without authentication token
        using var client = new SonarQubeClient();

        // Assert - verify client was created
        Assert.NotNull(client);
    }

    /// <summary>
    ///     Test that constructor with auth token sets the Authorization header
    /// </summary>
    [Fact]
    public void SonarQubeClient_Constructor_WithToken_SetsAuthorizationHeader()
    {
        // Act - create an HttpClient via the factory method that the public constructor uses
        using var httpClient = SonarQubeClient.CreateHttpClient("test-token");

        // Assert - the Authorization header must be set and use Basic scheme
        Assert.NotNull(httpClient.DefaultRequestHeaders.Authorization);
        Assert.Equal("Basic", httpClient.DefaultRequestHeaders.Authorization.Scheme);
    }

    /// <summary>
    ///     Test that constructor without auth token does not set the Authorization header
    /// </summary>
    [Fact]
    public void SonarQubeClient_Constructor_WithoutToken_NoAuthorizationHeader()
    {
        // Act - create an HttpClient via the factory method without a token
        using var httpClient = SonarQubeClient.CreateHttpClient(null);

        // Assert - no Authorization header should be present
        Assert.Null(httpClient.DefaultRequestHeaders.Authorization);
    }

    /// <summary>
    ///     Test that a 401 Unauthorized response throws InvalidOperationException containing the status code
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_Http401Error_ThrowsInvalidOperationExceptionWithStatusCode()
    {
        // Arrange - set up handler returning 401 Unauthorized on first request (component show)
        var handler = new MockHttpMessageHandler();
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            ReasonPhrase = "Unauthorized"
        });
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - invoke the public method which internally calls GetProjectNameByKeyAsync first
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await client.GetQualityResultByBranchAsync("https://sonar.example.com", "my-project", cancellationToken: TestContext.Current.CancellationToken));

        // Assert - exception message must include the HTTP status code
        Assert.True(
            ex.Message.Contains("401"),
            $"Expected exception message to contain '401' but was: {ex.Message}");
    }

    /// <summary>
    ///     Test that a 500 Internal Server Error response throws InvalidOperationException containing the status code
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_Http500Error_ThrowsInvalidOperationExceptionWithStatusCode()
    {
        // Arrange - set up handler returning 500 Internal Server Error on first request
        var handler = new MockHttpMessageHandler();
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            ReasonPhrase = "Internal Server Error"
        });
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - invoke the public method and capture the exception
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await client.GetQualityResultByBranchAsync("https://sonar.example.com", "my-project", cancellationToken: TestContext.Current.CancellationToken));

        // Assert - exception message must include the HTTP status code
        Assert.True(
            ex.Message.Contains("500"),
            $"Expected exception message to contain '500' but was: {ex.Message}");
    }

    /// <summary>
    ///     Test that an HTTP error with a SonarQube error body and no reason phrase reports the server's messages
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_ErrorBodyWithEmptyReasonPhrase_ReportsServerMessages()
    {
        // Arrange - the project exists, but the quality gate request fails with 404, no reason phrase
        // (as under HTTP/2 or behind a proxy), and a SonarQube error body with two messages
        var handler = new MockHttpMessageHandler();
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            ReasonPhrase = string.Empty,
            Content = new StringContent(
                """
                {"errors":[{"msg":"Branch 'my-branch' in project 'my-project' not found"},{"msg":"Check the branch name"}]}
                """,
                System.Text.Encoding.UTF8,
                "application/json")
        });
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - request the quality result for the missing branch
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await client.GetQualityResultByBranchAsync(
                "https://sonarqube.example.com",
                "my-project",
                "my-branch",
                cancellationToken: TestContext.Current.CancellationToken));

        // Assert - the message keeps the status prefix and carries every server message
        Assert.Equal(
            "HTTP 404 error from server: Branch 'my-branch' in project 'my-project' not found; Check the branch name",
            ex.Message);
    }

    /// <summary>
    ///     Test that an HTTP error with no body and no reason phrase reports the status code name
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_NoBodyAndEmptyReasonPhrase_ReportsStatusCodeName()
    {
        // Arrange - the first request fails with 404, an empty body, and no reason phrase
        var handler = new MockHttpMessageHandler();
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            ReasonPhrase = string.Empty
        });
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - request the quality result
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await client.GetQualityResultByBranchAsync(
                "https://sonarqube.example.com",
                "my-project",
                cancellationToken: TestContext.Current.CancellationToken));

        // Assert - with nothing else to report, the message names the status code
        Assert.Equal("HTTP 404 error from server: NotFound", ex.Message);
    }

    /// <summary>
    ///     Test that an HTTP error with a non-JSON body reports the reason phrase instead of a parse error
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_NonJsonBodyWithReasonPhrase_ReportsReasonPhrase()
    {
        // Arrange - the project, quality gate, and metrics requests succeed, then the issues request
        // fails with 502 and an HTML error page from a proxy
        var handler = new MockHttpMessageHandler();
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            ReasonPhrase = "Bad Gateway",
            Content = new StringContent(
                "<html><body><h1>502 Bad Gateway</h1></body></html>",
                System.Text.Encoding.UTF8,
                "text/html")
        });
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - request the quality result; the paged issues request fails
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await client.GetQualityResultByBranchAsync(
                "https://sonarqube.example.com",
                "my-project",
                cancellationToken: TestContext.Current.CancellationToken));

        // Assert - the HTTP error is reported with the reason phrase, not hidden by a JSON parse error
        Assert.Equal("HTTP 502 error from server: Bad Gateway", ex.Message);
    }

    /// <summary>
    ///     Test that issues spanning multiple pages are all accumulated into the result
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_IssuesPaginatedAcrossTwoPages_AccumulatesAllIssues()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search response
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));

        // Issues page 1 - paging indicates 150 total items (two pages of 100)
        handler.EnqueueResponse(OkJson("""
            {
              "paging":{"pageIndex":1,"pageSize":100,"total":150},
              "issues":[
                {"key":"issue-1","rule":"rule-1","severity":"MAJOR","component":"comp","message":"Issue One","type":"BUG"}
              ]
            }
            """));

        // Issues page 2 - last page
        handler.EnqueueResponse(OkJson("""
            {
              "paging":{"pageIndex":2,"pageSize":100,"total":150},
              "issues":[
                {"key":"issue-2","rule":"rule-2","severity":"MINOR","component":"comp","message":"Issue Two","type":"CODE_SMELL"}
              ]
            }
            """));

        // Hotspots single page
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which internally paginates issues
        var result = await client.GetQualityResultByBranchAsync("https://sonar.example.com", "my-project", cancellationToken: TestContext.Current.CancellationToken);

        // Assert - both issues from both pages must be present in the result
        Assert.Equal(2, result.Issues.Count);
        Assert.Equal("issue-1", result.Issues[0].Key);
        Assert.Equal("issue-2", result.Issues[1].Key);
    }

    /// <summary>
    ///     Test that hot-spots spanning multiple pages are all accumulated into the result
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_HotSpotsPaginatedAcrossTwoPages_AccumulatesAllHotSpots()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search response
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));

        // Issues single page (no pagination needed)
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hotspots page 1 - paging indicates 120 total items (two pages of 100)
        handler.EnqueueResponse(OkJson("""
            {
              "paging":{"pageIndex":1,"pageSize":100,"total":120},
              "hotspots":[
                {"key":"hs-1","component":"comp","message":"Hot Spot One","securityCategory":"xss","vulnerabilityProbability":"HIGH"}
              ]
            }
            """));

        // Hotspots page 2 - last page
        handler.EnqueueResponse(OkJson("""
            {
              "paging":{"pageIndex":2,"pageSize":100,"total":120},
              "hotspots":[
                {"key":"hs-2","component":"comp","message":"Hot Spot Two","securityCategory":"sql-injection","vulnerabilityProbability":"MEDIUM"}
              ]
            }
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which internally paginates hot-spots
        var result = await client.GetQualityResultByBranchAsync("https://sonar.example.com", "my-project", cancellationToken: TestContext.Current.CancellationToken);

        // Assert - both hot-spots from both pages must be present in the result
        Assert.Equal(2, result.HotSpots.Count);
        Assert.Equal("hs-1", result.HotSpots[0].Key);
        Assert.Equal("hs-2", result.HotSpots[1].Key);
    }

    /// <summary>
    ///     Test that quality gate status is correctly returned from the API response
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_ValidQualityGateResponse_ReturnsQualityGateStatus()
    {
        // Arrange - build mock handler returning OK quality gate status
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status — reporting OK
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search response
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which retrieves quality gate status
        var result = await client.GetQualityResultByBranchAsync("https://sonar.example.com", "my-project", cancellationToken: TestContext.Current.CancellationToken);

        // Assert - quality gate status and project name must be returned correctly from the mock response
        Assert.Equal("OK", result.QualityGateStatus);
        Assert.Equal("My Project", result.ProjectName);
    }

    /// <summary>
    ///     Test that human-readable metric names are correctly mapped from the API response
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_ValidMetricsResponse_ReturnsFriendlyMetricNames()
    {
        // Arrange - build mock handler returning a metrics response with a known key→name entry
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status — reporting OK with no conditions
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search — contains one entry with key "coverage" and name "Coverage"
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}]}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which retrieves and maps metric names
        var result = await client.GetQualityResultByBranchAsync("https://sonar.example.com", "my-project", cancellationToken: TestContext.Current.CancellationToken);

        // Assert - the metric key must be mapped to its human-readable display name
        Assert.True(result.MetricNames.ContainsKey("coverage"), "MetricNames should contain the 'coverage' key");
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
    }

    /// <summary>
    ///     Test that metric names spanning two pages of the metrics search are all returned, so a metric
    ///     listed only on the second page gets its friendly name (regression test for issue #205)
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsPaginatedAcrossTwoPages_ReturnsMetricNamesFromAllPages()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response — one condition on a metric listed only on metrics page 2
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"ERROR","conditions":[{"metricKey":"new_reliability_rating","comparator":"GT","errorThreshold":"1","actualValue":"3","status":"ERROR"}]}}
            """));

        // Metrics page 1 - top-level paging fields indicate 2 metrics at 1 per page
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}],"total":2,"p":1,"ps":1}
            """));

        // Metrics page 2 - last page, holding the metric used by the quality gate condition
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"new_reliability_rating","name":"Reliability Rating on New Code"}],"total":2,"p":2,"ps":1}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which internally paginates metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - names from both pages are present, including the page-2 metric of the condition
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
        Assert.Equal("Reliability Rating on New Code", result.MetricNames["new_reliability_rating"]);

        // Assert - both metrics pages were requested with the largest page size and ascending page numbers
        var metricsRequests = handler.CapturedRequests
            .Where(r => r != null && r.AbsolutePath.Contains("/api/metrics/search", StringComparison.Ordinal))
            .Select(r => r!)
            .ToList();
        Assert.Equal(2, metricsRequests.Count);
        Assert.Equal("500", GetQueryValue(metricsRequests[0], "ps"));
        Assert.Equal("1", GetQueryValue(metricsRequests[0], "p"));
        Assert.Equal("500", GetQueryValue(metricsRequests[1], "ps"));
        Assert.Equal("2", GetQueryValue(metricsRequests[1], "p"));
    }

    /// <summary>
    ///     Test that a metrics response without paging fields is treated as the only page
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsResponseWithoutPaging_ReadsSinglePage()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response — no conditions
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search — one metric and no total, p, or ps fields
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}]}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which reads the metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - the single page was read once and its metric name returned
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
        Assert.Single(
            handler.CapturedRequests,
            r => r != null && r.AbsolutePath.Contains("/api/metrics/search", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that an empty metrics page stops paging even when the total claims more metrics remain
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_EmptyMetricsPageWithLargeTotal_StopsPaging()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response — no conditions
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search — an empty page whose total claims many more pages
        handler.EnqueueResponse(OkJson("""
            {"metrics":[],"total":1000,"p":1,"ps":1}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which reads the metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - only one metrics request was made and no names were returned
        Assert.Empty(result.MetricNames);
        Assert.Single(
            handler.CapturedRequests,
            r => r != null && r.AbsolutePath.Contains("/api/metrics/search", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that a metrics page holding only entries without a key or name still continues to the next page
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsPageWithoutNames_ContinuesPaging()
    {
        // Arrange - project and quality gate responses
        var handler = new MockHttpMessageHandler();
        EnqueueProjectAndQualityGateResponses(handler);

        // Metrics page 1 - two entries, one without a name and one without a key
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"no_name"},{"name":"No Key"}],"total":3,"p":1,"ps":2}
            """));

        // Metrics page 2 - last page, with a complete entry
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}],"total":3,"p":2,"ps":2}
            """));

        EnqueueEmptyIssuesAndHotSpotsResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which internally paginates metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - page 2 was read and only the complete entry was returned
        Assert.Equal(2, CountRequests(handler, "/api/metrics/search"));
        Assert.Single(result.MetricNames);
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
    }

    /// <summary>
    ///     Test that paging of metrics stops when a server ignores the page parameter and repeats the first page
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsServerIgnoresPageParameter_StopsOnRepeatedPage()
    {
        // Arrange - project and quality gate responses
        var handler = new MockHttpMessageHandler();
        EnqueueProjectAndQualityGateResponses(handler);

        // Metrics - the same first page served for both requests, claiming 1000 metrics at one per page
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}],"total":1000,"p":1,"ps":1}
            """));
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}],"total":1000,"p":1,"ps":1}
            """));

        EnqueueEmptyIssuesAndHotSpotsResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which internally paginates metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - paging stopped after the repeated page and the metric name was kept once
        Assert.Equal(2, CountRequests(handler, "/api/metrics/search"));
        Assert.Single(result.MetricNames);
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
    }

    /// <summary>
    ///     Test that paging of issues stops when a server ignores the page parameter and repeats the first page
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_IssuesServerIgnoresPageParameter_StopsOnRepeatedPage()
    {
        // Arrange - project, quality gate, and metrics responses
        var handler = new MockHttpMessageHandler();
        EnqueueProjectAndQualityGateResponses(handler);
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));

        // Issues - the same first page served for both requests, claiming 1000 issues at one per page
        handler.EnqueueResponse(OkJson("""
            {
              "paging":{"pageIndex":1,"pageSize":1,"total":1000},
              "issues":[
                {"key":"issue-1","rule":"rule-1","severity":"MAJOR","component":"comp","message":"Issue One","type":"BUG"}
              ]
            }
            """));
        handler.EnqueueResponse(OkJson("""
            {
              "paging":{"pageIndex":1,"pageSize":1,"total":1000},
              "issues":[
                {"key":"issue-1","rule":"rule-1","severity":"MAJOR","component":"comp","message":"Issue One","type":"BUG"}
              ]
            }
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which internally paginates issues
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - paging stopped after the repeated page and the issue was kept once
        Assert.Equal(2, CountRequests(handler, "/api/issues/search"));
        Assert.Single(result.Issues);
        Assert.Equal("issue-1", result.Issues[0].Key);
    }

    /// <summary>
    ///     Test that a metrics total that is not a 32-bit integer is treated as the last page rather than an error
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsNonIntegerTotal_TreatsAsLastPage()
    {
        // Arrange - project and quality gate responses
        var handler = new MockHttpMessageHandler();
        EnqueueProjectAndQualityGateResponses(handler);

        // Metrics - a total too large for a 32-bit integer
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}],"total":1e10,"p":1,"ps":1}
            """));

        EnqueueEmptyIssuesAndHotSpotsResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which reads the metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - one metrics request was made and its metric name returned
        Assert.Equal(1, CountRequests(handler, "/api/metrics/search"));
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
    }

    /// <summary>
    ///     Test that a metrics response whose page index <c>p</c> is missing or not an integer is treated as
    ///     the last page, even when <c>total</c> and <c>ps</c> indicate more pages
    /// </summary>
    /// <param name="pagingFields">Top-level paging fields of the metrics response.</param>
    [Theory]
    [InlineData("\"total\":2,\"ps\":1")]
    [InlineData("\"total\":2,\"p\":\"1\",\"ps\":1")]
    [InlineData("\"total\":2,\"p\":1.5,\"ps\":1")]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsPageIndexMissingOrInvalid_TreatsAsLastPage(
        string pagingFields)
    {
        // Arrange - project and quality gate responses
        var handler = new MockHttpMessageHandler();
        EnqueueProjectAndQualityGateResponses(handler);

        // Metrics - total and ps indicate a second page, but p is missing or invalid
        handler.EnqueueResponse(OkJson(
            $$"""{"metrics":[{"key":"coverage","name":"Coverage"}],{{pagingFields}}}"""));

        EnqueueEmptyIssuesAndHotSpotsResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which reads the metric names
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - one metrics request was made and its metric name returned
        Assert.Equal(1, CountRequests(handler, "/api/metrics/search"));
        Assert.Equal("Coverage", result.MetricNames["coverage"]);
    }

    /// <summary>
    ///     Test that an HTTP error on the second metrics page surfaces as the standard HTTP error
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_MetricsSecondPageHttpError_ThrowsInvalidOperationException()
    {
        // Arrange - project and quality gate responses
        var handler = new MockHttpMessageHandler();
        EnqueueProjectAndQualityGateResponses(handler);

        // Metrics page 1 - paging fields indicate a second page
        handler.EnqueueResponse(OkJson("""
            {"metrics":[{"key":"coverage","name":"Coverage"}],"total":2,"p":1,"ps":1}
            """));

        // Metrics page 2 - server error without a body
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            ReasonPhrase = "Internal Server Error"
        });

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result and capture the exception
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await client.GetQualityResultByBranchAsync(
                "https://sonar.example.com",
                "my-project",
                cancellationToken: TestContext.Current.CancellationToken));

        // Assert - the error is the standard HTTP error message for the failed page
        Assert.Equal("HTTP 500 error from server: Internal Server Error", ex.Message);
        Assert.Equal(2, CountRequests(handler, "/api/metrics/search"));
    }

    /// <summary>
    ///     Queues the project-name and quality gate responses that precede the metrics requests.
    /// </summary>
    /// <param name="handler">Mock handler to queue the responses on.</param>
    private static void EnqueueProjectAndQualityGateResponses(MockHttpMessageHandler handler)
    {
        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response — no conditions
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));
    }

    /// <summary>
    ///     Queues empty issues and hot-spots responses that follow the metrics requests.
    /// </summary>
    /// <param name="handler">Mock handler to queue the responses on.</param>
    private static void EnqueueEmptyIssuesAndHotSpotsResponses(MockHttpMessageHandler handler)
    {
        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));
    }

    /// <summary>
    ///     Counts the captured requests sent to an endpoint.
    /// </summary>
    /// <param name="handler">Mock handler that captured the requests.</param>
    /// <param name="pathFragment">Part of the endpoint path to look for.</param>
    /// <returns>Number of captured requests whose path contains <paramref name="pathFragment"/>.</returns>
    private static int CountRequests(MockHttpMessageHandler handler, string pathFragment) =>
        handler.CapturedRequests.Count(
            r => r != null && r.AbsolutePath.Contains(pathFragment, StringComparison.Ordinal));

    /// <summary>
    ///     Creates an <see cref="HttpResponseMessage"/> with HTTP 200 OK and JSON body content.
    /// </summary>
    /// <param name="json">JSON string to use as response body.</param>
    /// <returns>Configured HTTP response message with <c>application/json</c> content type.</returns>
    private static HttpResponseMessage OkJson(string json) =>
        SonarIntegrationTestHelpers.OkJson(json);

    /// <summary>
    ///     Test that null server URL throws ArgumentNullException
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_NullServerUrl_ThrowsArgumentNullException()
    {
        // Arrange
        using var client = new SonarQubeClient(new HttpClient(), false);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await client.GetQualityResultByBranchAsync(null!, "my-project", cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that whitespace server URL throws ArgumentException
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_WhitespaceServerUrl_ThrowsArgumentException()
    {
        // Arrange
        using var client = new SonarQubeClient(new HttpClient(), false);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await client.GetQualityResultByBranchAsync("   ", "my-project", cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that null project key throws ArgumentNullException
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_NullProjectKey_ThrowsArgumentNullException()
    {
        // Arrange
        using var client = new SonarQubeClient(new HttpClient(), false);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await client.GetQualityResultByBranchAsync("https://sonar.example.com", null!, cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that whitespace project key throws ArgumentException
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_WhitespaceProjectKey_ThrowsArgumentException()
    {
        // Arrange
        using var client = new SonarQubeClient(new HttpClient(), false);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await client.GetQualityResultByBranchAsync("https://sonar.example.com", "   ", cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that when a branch is specified the branch-scoped endpoints include exactly that branch as the
    ///     branch query parameter, and the project-name and metrics requests carry no branch parameter
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_WithBranch_IncludesBranchInAllRequests()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();
        EnqueueEmptyQualityResultResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - call with an explicit branch name
        await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            branch: "feature-branch",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - all five requests were made
        Assert.Equal(5, handler.CapturedRequests.Count);

        // Assert - the quality gate, issues, and hot-spots requests carry exactly the requested branch
        foreach (var endpoint in ScopedEndpoints)
        {
            Assert.Equal("feature-branch", GetQueryValue(FindRequest(handler.CapturedRequests, endpoint), "branch"));
        }

        // Assert - the project-name and metrics requests are not scoped to the branch
        foreach (var endpoint in UnscopedEndpoints)
        {
            Assert.DoesNotContain("branch=", FindRequest(handler.CapturedRequests, endpoint).Query, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Test that when a pull request is specified the analysis-scoped endpoints include exactly that key as the
    ///     pull request query parameter in place of a branch, the project-name and metrics requests carry no pull
    ///     request parameter, and the result carries the pull request key
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_WithPullRequest_IncludesPullRequestInAllRequests()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();
        EnqueueEmptyQualityResultResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - call with an explicit pull request key
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            pullRequest: "42",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - all five requests were made
        Assert.Equal(5, handler.CapturedRequests.Count);

        // Assert - the quality gate, issues, and hot-spots requests carry exactly the requested key
        // (parsed, so a key such as 420 would not pass)
        foreach (var endpoint in ScopedEndpoints)
        {
            Assert.Equal("42", GetQueryValue(FindRequest(handler.CapturedRequests, endpoint), "pullRequest"));
        }

        // Assert - the project-name and metrics requests are not scoped to the pull request
        foreach (var endpoint in UnscopedEndpoints)
        {
            Assert.DoesNotContain("pullRequest=", FindRequest(handler.CapturedRequests, endpoint).Query, StringComparison.Ordinal);
        }

        // Assert - no request reads a branch, and the result identifies the pull request
        Assert.DoesNotContain(
            handler.CapturedRequests,
            r => r != null && r.Query.Contains("branch=", StringComparison.Ordinal));
        Assert.Equal("42", result.PullRequest);
    }

    /// <summary>
    ///     Test that a pull request key containing a reserved character is URL-encoded on every request it scopes
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_PullRequestWithReservedCharacter_UrlEncodesPullRequest()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();
        EnqueueEmptyQualityResultResponses(handler);
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - call with a pull request key containing a slash, which is reserved in URLs
        await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            pullRequest: "pr/42",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - the quality gate, issues, and hot-spots requests carry the encoded key pr%2F42
        foreach (var endpoint in ScopedEndpoints)
        {
            var query = FindRequest(handler.CapturedRequests, endpoint).Query.TrimStart('?').Split('&');
            Assert.Contains("pullRequest=pr%2F42", query);
        }
    }

    /// <summary>
    ///     Endpoints whose requests are scoped to the requested branch or pull request.
    /// </summary>
    private static readonly string[] ScopedEndpoints =
    [
        "/api/qualitygates/project_status",
        "/api/issues/search",
        "/api/hotspots/search"
    ];

    /// <summary>
    ///     Endpoints whose requests are the same for every analysis and so are never scoped.
    /// </summary>
    private static readonly string[] UnscopedEndpoints =
    [
        "/api/components/show",
        "/api/metrics/search"
    ];

    /// <summary>
    ///     Queues the five responses of a quality result with no conditions, issues, or hot-spots, in the order
    ///     the client requests them.
    /// </summary>
    /// <param name="handler">Mock handler to queue the responses on.</param>
    private static void EnqueueEmptyQualityResultResponses(MockHttpMessageHandler handler)
    {
        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response — no conditions
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"OK","conditions":[]}}
            """));

        // Metrics search response
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));
    }

    /// <summary>
    ///     Finds the captured request sent to an endpoint.
    /// </summary>
    /// <param name="requests">Captured request URIs.</param>
    /// <param name="pathFragment">Part of the endpoint path to look for.</param>
    /// <returns>The first captured request whose path contains <paramref name="pathFragment"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no request was sent to the endpoint.</exception>
    private static Uri FindRequest(IReadOnlyList<Uri?> requests, string pathFragment)
    {
        foreach (var requestUri in requests)
        {
            if (requestUri != null &&
                requestUri.AbsolutePath.Contains(pathFragment, StringComparison.Ordinal))
            {
                return requestUri;
            }
        }

        throw new InvalidOperationException($"Expected request for '{pathFragment}' was not sent.");
    }

    /// <summary>
    ///     Gets the decoded value of one query parameter of a request, so tests compare exact values rather
    ///     than substrings.
    /// </summary>
    /// <param name="requestUri">Request URI to read.</param>
    /// <param name="name">Query parameter name.</param>
    /// <returns>The decoded parameter value, or null when the parameter is absent.</returns>
    private static string? GetQueryValue(Uri requestUri, string name) =>
        System.Web.HttpUtility.ParseQueryString(requestUri.Query)[name];
    /// <summary>
    ///     Test that giving both a branch and a pull request throws ArgumentException before any request
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_BranchAndPullRequest_ThrowsArgumentException()
    {
        // Arrange - a handler with no responses: any request would fail the test
        var handler = new MockHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act & Assert - the combination is rejected
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await client.GetQualityResultByBranchAsync(
                "https://sonar.example.com",
                "my-project",
                branch: "main",
                pullRequest: "42",
                cancellationToken: TestContext.Current.CancellationToken));

        // Assert - no request was sent
        Assert.Empty(handler.CapturedRequests);
    }

    /// <summary>
    ///     Test that quality gate conditions are present in the result with all fields correctly mapped
    /// </summary>
    [Fact]
    public async Task SonarQubeClient_GetQualityResultByBranchAsync_WithConditions_ReturnsConditionsInResult()
    {
        // Arrange - build mock handler that serves all required API responses
        var handler = new MockHttpMessageHandler();

        // Component show response
        handler.EnqueueResponse(OkJson("""
            {"component":{"key":"my-project","name":"My Project"}}
            """));

        // Quality gate status response — one failing condition
        handler.EnqueueResponse(OkJson("""
            {"projectStatus":{"status":"ERROR","conditions":[{"metricKey":"coverage","comparator":"LT","errorThreshold":"80","actualValue":"65","status":"ERROR"}]}}
            """));

        // Metrics search response
        handler.EnqueueResponse(OkJson("""
            {"metrics":[]}
            """));

        // Issues — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"issues":[]}
            """));

        // Hot-spots — none
        handler.EnqueueResponse(OkJson("""
            {"paging":{"pageIndex":1,"pageSize":100,"total":0},"hotspots":[]}
            """));

        using var httpClient = new HttpClient(handler);
        using var client = new SonarQubeClient(httpClient, false);

        // Act - fetch quality result which includes quality gate conditions
        var result = await client.GetQualityResultByBranchAsync(
            "https://sonar.example.com",
            "my-project",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert - the single condition must be present with all fields mapped correctly
        Assert.NotNull(result.Conditions);
        Assert.Single(result.Conditions);
        var condition = result.Conditions[0];
        Assert.Equal("coverage", condition.Metric);
        Assert.Equal("LT", condition.Comparator);
        Assert.Equal("80", condition.ErrorThreshold);
        Assert.Equal("65", condition.ActualValue);
        Assert.Equal("ERROR", condition.Status);
    }
}

