using System.Net;
using System.Text;
using System.Text.Json;
using DemaConsulting.SonarMark.Cli;
using DemaConsulting.SonarMark.SonarIntegration;
using Xunit;

namespace DemaConsulting.SonarMark.Tests;

/// <summary>
///     Tests for Program class
/// </summary>
[Collection("NonParallelTests")]
public class ProgramTests
{
    /// <summary>
    ///     Test that Version property is not empty
    /// </summary>
    [Fact]
    public void Program_Version_WhenAccessed_ReturnsNonEmptyString()
    {
        // Arrange - no setup needed

        // Act - access the Version property
        var version = Program.Version;

        // Assert - verify version is not empty
        // This test proves that the Program.Version property returns a valid non-empty version string
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that Run method with version flag outputs only version
    /// </summary>
    [Fact]
    public void Program_Run_WithVersionFlag_OutputsVersionString()
    {
        // Arrange - capture console output
        var originalOut = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);

        try
        {
            using var context = Context.Create(["--version"]);
            // Act - run the program with version flag
            Program.Run(context);

            // Assert - verify only version is output
            // This test proves that --version flag outputs the version string and nothing else
            Assert.Equal(Program.Version + Environment.NewLine, output.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run method with help flag outputs banner and help
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_OutputsBannerAndHelpText()
    {
        // Arrange - capture console output
        var originalOut = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);

        try
        {
            using var context = Context.Create(["--help"]);
            // Act - run the program with help flag
            Program.Run(context);

            // Assert - verify banner and help text are present
            // This test proves that --help flag outputs the banner and complete help information
            var outputText = output.ToString();
            Assert.Contains("SonarMark version", outputText);
            Assert.Contains("Usage: sonarmark", outputText);
            Assert.Contains("Options:", outputText);
            Assert.Contains("--pull-request <key>", outputText);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", outputText);
            Assert.EndsWith(HelpCommand.Default.Footer, outputText.TrimEnd());
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_WithHelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            Assert.Contains($"{HelpCommand.ToolName} help {HelpCommand.RootCardIds[0]}", output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run method with validate flag runs validation successfully
    /// </summary>
    [Fact]
    public void Program_Run_WithValidateFlag_RunsValidationSuccessfully()
    {
        // Arrange - capture console output to verify the pass count
        var originalOut = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);

        try
        {
            using var context = Context.Create(["--validate"]);

            // Act - run the program with validate flag
            Program.Run(context);

            // Assert - verify validation completes successfully and all 4 internal tests pass
            // This test proves that --validate flag triggers self-validation and all 4 scenarios pass
            Assert.Equal(0, context.ExitCode);
            Assert.Contains("DEMA Consulting SonarMark", output.ToString());
            Assert.Contains("Passed: 4", output.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run method with no flags outputs banner and error for missing server
    /// </summary>
    [Fact]
    public void Program_Run_WithNoArguments_OutputsBannerAndRequiresServerError()
    {
        // Arrange - capture console output (stdout for banner, stderr for error messages)
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var errorOutput = new StringWriter();
        Console.SetOut(output);
        Console.SetError(errorOutput);

        try
        {
            using var context = Context.Create([]);
            // Act - run the program with no arguments
            Program.Run(context);

            // Assert - verify banner is shown on stdout and error about missing --server parameter on stderr
            // This test proves that running without required parameters shows appropriate error
            Assert.Contains("SonarMark version", output.ToString());
            Assert.Contains("--server parameter is required", errorOutput.ToString());
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run method with server but no project key outputs error
    /// </summary>
    [Fact]
    public void Program_Run_WithServerButNoProjectKey_OutputsProjectKeyRequiredError()
    {
        // Arrange - capture console error output
        var originalError = Console.Error;
        using var errorOutput = new StringWriter();
        Console.SetError(errorOutput);

        try
        {
            using var context = Context.Create(["--server", "https://sonarcloud.io"]);
            // Act - run the program with server but no project key
            Program.Run(context);

            // Assert - verify error about missing --project-key parameter
            // This test proves that --server requires --project-key to also be specified
            Assert.Contains("--project-key parameter is required", errorOutput.ToString());
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run method with silent flag suppresses banner
    /// </summary>
    [Fact]
    public void Program_Run_WithSilentFlag_SuppressesBannerOutput()
    {
        // Arrange - capture console output
        var originalOut = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);

        try
        {
            using var context = Context.Create(["--silent"]);
            // Act - run the program with silent flag
            Program.Run(context);

            // Assert - verify banner is not shown
            // This test proves that --silent flag suppresses the banner output
            var outputText = output.ToString();
            Assert.DoesNotContain("SonarMark version", outputText);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run method with --report flag writes a markdown file
    /// </summary>
    [Fact]
    public void Program_Run_WithReportFile_WritesMarkdownToFile()
    {
        // Arrange - create a temporary report file path and a mock HTTP client factory
        var reportPath = Path.Combine(Path.GetTempPath(), $"sonarmark_report_{Guid.NewGuid()}.md");
        var mockFactory = (string? _) => new SonarQubeClient(CreateMockFailingQualityGateHttpClient(), false);

        try
        {
            using var context = Context.Create(
                ["--server", "https://mock.sonarqube.example", "--project-key", "test-project", "--report", reportPath],
                mockFactory);

            // Act - run the program with --report flag; it should write a markdown file
            Program.Run(context);

            // Assert - verify the report file was created and contains markdown content
            // This test proves that --report writes a markdown file to the specified path
            Assert.True(File.Exists(reportPath), $"Expected report file at {reportPath}");
            var content = File.ReadAllText(reportPath);
            Assert.False(string.IsNullOrWhiteSpace(content));
            Assert.Contains("test-project", content);
        }
        finally
        {
            // Clean up temp file
            if (File.Exists(reportPath))
            {
                File.Delete(reportPath);
            }
        }
    }

    /// <summary>
    ///     Test that Run method with --report-depth flag writes a markdown file with the correct heading level.
    /// </summary>
    [Fact]
    public void Program_Run_WithReportDepth_WritesReportWithDepthHeadings()
    {
        // Arrange - create a temporary report file path and a mock HTTP client factory
        var reportPath = Path.Combine(Path.GetTempPath(), $"sonarmark_report_{Guid.NewGuid()}.md");
        var mockFactory = (string? _) => new SonarQubeClient(CreateMockFailingQualityGateHttpClient(), false);

        try
        {
            using var context = Context.Create(
                [
                    "--server", "https://mock.sonarqube.example",
                    "--project-key", "test-project",
                    "--report", reportPath,
                    "--report-depth", "2"
                ],
                mockFactory);

            // Act - run the program with --report-depth 2; report headings must start at level 2
            Program.Run(context);

            // Assert - verify the report file uses level-2 headings (##) not level-1 headings (#)
            // This test proves that --report-depth controls the markdown heading level in the output
            Assert.True(File.Exists(reportPath), $"Expected report file at {reportPath}");
            var content = File.ReadAllText(reportPath);
            Assert.Contains("## ", content);
            Assert.False(content.StartsWith("# "), "Report must not start with a level-1 heading when --report-depth 2 is used");
        }
        finally
        {
            // Clean up temp file
            if (File.Exists(reportPath))
            {
                File.Delete(reportPath);
            }
        }
    }

    /// <summary>
    ///     Test that Run method with --depth flag (primary option) writes a markdown file with the correct heading level.
    /// </summary>
    [Fact]
    public void Program_Run_WithDepth_WritesReportWithDepthHeadings()
    {
        // Arrange - create a temporary report file path and a mock HTTP client factory
        var reportPath = Path.Combine(Path.GetTempPath(), $"sonarmark_report_{Guid.NewGuid()}.md");
        var mockFactory = (string? _) => new SonarQubeClient(CreateMockFailingQualityGateHttpClient(), false);

        try
        {
            using var context = Context.Create(
                [
                    "--server", "https://mock.sonarqube.example",
                    "--project-key", "test-project",
                    "--report", reportPath,
                    "--depth", "2"
                ],
                mockFactory);

            // Act - run the program with --depth 2; report headings must start at level 2
            Program.Run(context);

            // Assert - the report file must exist and contain level-2 headings
            Assert.True(File.Exists(reportPath), $"Expected report file at {reportPath}");
            var content = File.ReadAllText(reportPath);
            Assert.Contains("## ", content);

            // This test proves that --depth controls the markdown heading level in the output
            Assert.False(content.StartsWith("# "), "Report must not start with a level-1 heading when --depth 2 is used");
        }
        finally
        {
            // Clean up temp file
            if (File.Exists(reportPath))
            {
                File.Delete(reportPath);
            }
        }
    }

    /// <summary>
    ///     Test that Run method with a token passes an Authorization header to server requests.
    /// </summary>
    [Fact]
    public void Program_Run_WithToken_AddsAuthorizationHeaderToServerRequests()
    {
        // Arrange - create a capturing mock handler so we can inspect outgoing request headers
        var capturingHandler = new CapturingMockHandler();
        var mockFactory = (string? token) =>
        {
            // Build an HttpClient that both records requests and applies the supplied token as Basic auth
            var httpClient = new HttpClient(capturingHandler);
            if (!string.IsNullOrWhiteSpace(token))
            {
                var authValue = Convert.ToBase64String(
                    Encoding.ASCII.GetBytes($"{token}:"));
                httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authValue);
            }

            return new SonarQubeClient(httpClient, false);
        };

        using var context = Context.Create(
            [
                "--server", "https://mock.sonarqube.example",
                "--project-key", "test-project",
                "--token", "my-test-token",
                "--silent"
            ],
            mockFactory);

        // Act - run the program with a token flag
        Program.Run(context);

        // Assert - verify that all captured requests included a Basic Authorization header,
        // proving that --token causes authentication to be forwarded to server requests
        Assert.True(
            capturingHandler.CapturedRequests.Count > 0,
            "Expected at least one request to be made to the server");
        Assert.True(
            capturingHandler.CapturedRequests.All(r =>
                r.Authorization != null && r.Authorization.StartsWith("Basic ", StringComparison.Ordinal)),
            "Expected all server requests to include a Basic Authorization header");
    }

    /// <summary>
    ///     Test that Run method with a branch flag includes the branch in server requests.
    /// </summary>
    [Fact]
    public void Program_Run_WithBranchFlag_IncludesBranchInServerRequest()
    {
        // Arrange - create a capturing mock handler so we can inspect outgoing request URIs
        var capturingHandler = new CapturingMockHandler();
        var mockFactory = (string? _) =>
            new SonarQubeClient(new HttpClient(capturingHandler), false);

        using var context = Context.Create(
            [
                "--server", "https://mock.sonarqube.example",
                "--project-key", "test-project",
                "--branch", "feature-test",
                "--silent"
            ],
            mockFactory);

        // Act - run the program with a branch flag
        Program.Run(context);

        // Assert - verify that at least one request included the branch as a query parameter,
        // proving that --branch is forwarded to the SonarQube API requests
        Assert.True(
            capturingHandler.CapturedRequests.Any(
                r => r.Uri != null && r.Uri.Contains("branch=feature-test", StringComparison.Ordinal)),
            "Expected at least one request URI to include the branch query parameter");
    }

    /// <summary>
    ///     Test that Run method with a pull request flag reports the pull request and scopes the
    ///     quality gate, issues, and hot-spots requests to it.
    /// </summary>
    [Fact]
    public void Program_Run_WithPullRequestFlag_IncludesPullRequestInServerRequest()
    {
        // Arrange - create a capturing mock handler so we can inspect outgoing request URIs,
        // and capture console output so the reported pull request line can be checked
        var capturingHandler = new CapturingMockHandler();
        var mockFactory = (string? _) =>
            new SonarQubeClient(new HttpClient(capturingHandler), false);
        var originalOut = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);

        try
        {
            using var context = Context.Create(
                [
                    "--server", "https://mock.sonarqube.example",
                    "--project-key", "test-project",
                    "--pull-request", "42"
                ],
                mockFactory);

            // Act - run the program with a pull request flag
            Program.Run(context);

            // Assert - the run succeeds and reports the pull request it reads
            Assert.Equal(0, context.ExitCode);
            Assert.Contains("Pull Request: 42", output.ToString());

            // Assert - each quality gate, issues, and hot-spots request carries exactly pullRequest=42,
            // and no request reads a branch, proving that --pull-request is forwarded in place of a branch
            string[] scopedEndpoints =
                ["/api/qualitygates/project_status", "/api/issues/search", "/api/hotspots/search"];
            foreach (var endpoint in scopedEndpoints)
            {
                var requests = capturingHandler.CapturedRequests
                    .Where(r => r.Uri != null && r.Uri.Contains(endpoint, StringComparison.Ordinal))
                    .ToList();
                Assert.NotEmpty(requests);
                Assert.All(requests, r => Assert.Equal(
                    "42",
                    System.Web.HttpUtility.ParseQueryString(new Uri(r.Uri!).Query)["pullRequest"]));
            }

            Assert.DoesNotContain(
                capturingHandler.CapturedRequests,
                r => r.Uri != null && r.Uri.Contains("branch=", StringComparison.Ordinal));
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run method with a server fetch failure routes the error and returns non-zero exit code
    /// </summary>
    [Fact]
    public void Program_Run_WithServerFetchFailure_OutputsErrorAndReturnsNonZeroExitCode()
    {
        // Arrange - create mock factory with a handler that throws InvalidOperationException on every request
        var mockFactory = (string? _) => new SonarQubeClient(new HttpClient(new ThrowingMockHandler()), false);
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var errorOutput = new StringWriter();
        Console.SetOut(output);
        Console.SetError(errorOutput);

        try
        {
            using var context = Context.Create(
                ["--server", "https://mock.sonarqube.example", "--project-key", "test-project"],
                mockFactory);

            // Act - run the program; the fetch will throw InvalidOperationException
            Program.Run(context);

            // Assert - verify error is routed to context.WriteError (stderr) and exit code is non-zero
            // This test proves that Program handles SonarQube fetch failures gracefully without crashing
            Assert.Contains("Failed to get quality results", errorOutput.ToString());
            Assert.NotEqual(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run method with enforce flag and failing quality gate returns non-zero exit code.
    ///     This variant also verifies the error message text written when enforcement triggers.
    /// </summary>
    [Fact]
    public void Program_Run_WithEnforceFlagAndFailingQualityGate_ReturnsNonZeroExitCode()
    {
        // Arrange - capture stderr to verify the enforcement error message text
        var originalError = Console.Error;
        using var errorOutput = new StringWriter();
        Console.SetError(errorOutput);

        try
        {
            // Create mock HTTP client factory that returns failing quality gate (ERROR status)
            var mockFactory = (string? _) => new SonarQubeClient(CreateMockFailingQualityGateHttpClient(), false);
            using var context = Context.Create(
                ["--server", "https://mock.sonarqube.example", "--project-key", "test-project", "--enforce"],
                mockFactory);

            // Act - run the program with enforce flag and a server that reports quality gate ERROR
            Program.Run(context);

            // Assert - verify exit code is 1 AND the enforcement error message was emitted
            // This test proves that Program returns a non-zero exit code when quality gate fails
            // in enforcement mode and that the failure reason is surfaced as an error message
            Assert.Equal(1, context.ExitCode);
            Assert.Contains("Quality gate failed", errorOutput.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }


    /// <summary>
    ///     Test that Run writes the --report file into a folder that does not exist yet.
    /// </summary>
    [Fact]
    public void Program_Run_WithReportFileInMissingFolder_WritesReport()
    {
        // Arrange - a report path below a folder that does not exist, and a mock HTTP client factory
        var rootDir = Path.Combine(Path.GetTempPath(), $"sonarmark_report_{Guid.NewGuid()}");
        var reportPath = Path.Combine(rootDir, "missing", "report.md");
        var mockFactory = (string? _) => new SonarQubeClient(CreateMockFailingQualityGateHttpClient(), false);
        try
        {
            using var context = Context.Create(
                ["--silent", "--server", "https://mock.sonarqube.example", "--project-key", "test-project", "--report", reportPath],
                mockFactory);

            // Act - run the program with the report file in the missing folder
            Program.Run(context);

            // Assert - the folder and the report were created, and no error was reported
            Assert.Contains("test-project", File.ReadAllText(reportPath));
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run reports an error and sets exit code 1 when the folder of the --report file cannot be created.
    /// </summary>
    [Fact]
    public void Program_Run_WithReportFolderBlockedByFile_ReportsError()
    {
        // Arrange - a file that stands where the folder of the report must be, and a log to capture errors
        var blockingFile = Path.Combine(Path.GetTempPath(), $"sonarmark_report_{Guid.NewGuid()}.txt");
        var logFile = Path.Combine(Path.GetTempPath(), $"sonarmark_report_{Guid.NewGuid()}.log");
        File.WriteAllText(blockingFile, "not a folder");
        var mockFactory = (string? _) => new SonarQubeClient(CreateMockFailingQualityGateHttpClient(), false);
        try
        {
            using (var context = Context.Create(
                ["--silent", "--log", logFile, "--server", "https://mock.sonarqube.example", "--project-key", "test-project", "--report", Path.Combine(blockingFile, "report.md")],
                mockFactory))
            {
                // Act - run the program with the report file below the blocking file
                Program.Run(context);

                // Assert - the error sets exit code 1
                Assert.Equal(1, context.ExitCode);
            }

            // Assert - the error is reported in the usual form
            Assert.Contains("Error: Failed to write report:", File.ReadAllText(logFile));
        }
        finally
        {
            File.Delete(blockingFile);
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that Main prints an argument error as exactly 'Error: ' and the intended message.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName()
    {
        // Arrange - capture stderr
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act - invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert - exit code 1 and the message carries no "(Parameter 'args')" suffix
            Assert.Equal(1, result);
            Assert.Equal("Error: Unsupported argument '--invalid-argument'", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a file failure (a log file that cannot be opened) as one 'Error:' line with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne()
    {
        // Arrange - a file that stands where the folder of the log file must be; capture stderr
        var blockingFile = Path.Combine(Path.GetTempPath(), $"program_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act - invoke Main with a log file that cannot be created
            var result = Program.Main(["--log", Path.Combine(blockingFile, "tool.log")]);

            // Assert - Main's expected-error catch printed one 'Error:' line and returned 1
            var error = errWriter.ToString().Trim();
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", error);
            Assert.Single(error.Split('\n'));
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that the classification used by Main's expected-error catch includes every argument, file, data,
    ///     and server-communication failure type.
    /// </summary>
    /// <remarks>
    ///     Only the classification is verified here. Main's catch, stderr format, and exit code are verified
    ///     end to end by the Program_Main_* tests, with an argument failure and a file failure.
    /// </remarks>
    [Fact]
    public void Program_IsExpectedError_ExpectedFailure_ReturnsTrue()
    {
        // Arrange - one failure of every expected kind, including IOException subclasses
        Exception[] failures =
        [
            new ArgumentException("message"),
            new InvalidOperationException("message"),
            new IOException("message"),
            new FileNotFoundException("message"),
            new DirectoryNotFoundException("message"),
            new UnauthorizedAccessException("message"),
            new FormatException("message"),
            new InvalidDataException("message"),
            new JsonException("message"),
            new HttpRequestException("message")
        ];

        // Act & Assert - each is classed as an expected error
        Assert.All(failures, failure => Assert.True(Program.IsExpectedError(failure), failure.GetType().Name));
    }

    /// <summary>
    ///     Test that a programming fault is not classed as an expected error.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UnexpectedFailure_ReturnsFalse()
    {
        // Arrange - a failure that indicates a defect, not bad input
        var exception = new NullReferenceException("message");

        // Act - classify the failure
        var expected = Program.IsExpectedError(exception);

        // Assert - it is not classed as expected, so it stays on the unexpected-error path
        Assert.False(expected);
    }

    /// <summary>
    ///     Creates a mock HttpClient that reports a failing quality gate result, for use in
    ///     enforcement-mode testing.
    /// </summary>
    /// <returns>Mock HttpClient for enforcement testing.</returns>
    private static HttpClient CreateMockFailingQualityGateHttpClient()
    {
        return new HttpClient(new FailingQualityGateMockHandler());
    }

    /// <summary>
    ///     Mock HTTP handler that always throws <see cref="InvalidOperationException"/> to simulate a
    ///     server fetch failure, proving that <see cref="Program"/> routes the error to the context
    ///     and does not crash the process.
    /// </summary>
    private sealed class ThrowingMockHandler : HttpMessageHandler
    {
        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Simulated server fetch failure");
        }
    }

    /// <summary>
    ///     Mock HTTP handler that returns a failing (ERROR) quality gate status.
    /// </summary>
    private sealed class FailingQualityGateMockHandler : HttpMessageHandler
    {
        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var requestUri = request.RequestUri?.ToString() ?? string.Empty;

            if (requestUri.Contains("/api/components/show"))
            {
                var json = """{"component": {"key": "test-project", "name": "Test Project"}}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/qualitygates/project_status"))
            {
                var json = """{"projectStatus": {"status": "ERROR", "conditions": []}}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/issues/search"))
            {
                var json = """{"issues": []}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/hotspots/search"))
            {
                var json = """{"hotspots": []}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/metrics/search"))
            {
                var json = """{"metrics": []}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    /// <summary>
    ///     Mock HTTP handler that records requests and returns appropriate stub responses.
    ///     Used to verify outgoing request properties (URI, headers) during Program unit tests.
    /// </summary>
    private sealed class CapturingMockHandler : HttpMessageHandler
    {
        /// <summary>
        ///     Recorded (URI, Authorization-header) pairs for each request sent.
        /// </summary>
        public List<(string? Uri, string? Authorization)> CapturedRequests { get; } = [];

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            // Capture URI and Authorization header before the request is disposed
            CapturedRequests.Add((
                request.RequestUri?.ToString(),
                request.Headers.Authorization?.ToString()));

            var requestUri = request.RequestUri?.ToString() ?? string.Empty;

            if (requestUri.Contains("/api/components/show"))
            {
                var json = """{"component": {"key": "test-project", "name": "Test Project"}}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/qualitygates/project_status"))
            {
                var json = """{"projectStatus": {"status": "OK", "conditions": []}}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/issues/search"))
            {
                var json = """{"issues": []}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/hotspots/search"))
            {
                var json = """{"hotspots": []}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            if (requestUri.Contains("/api/metrics/search"))
            {
                var json = """{"metrics": []}""";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
