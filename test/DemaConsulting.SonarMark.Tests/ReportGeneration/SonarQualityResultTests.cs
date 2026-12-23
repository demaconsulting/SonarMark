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

using DemaConsulting.SonarMark.ReportGeneration;
using DemaConsulting.SonarMark.SonarIntegration;
using Xunit;

namespace DemaConsulting.SonarMark.Tests.ReportGeneration;

/// <summary>
///     Tests for SonarQualityResult class
/// </summary>
public class SonarQualityResultTests
{
    /// <summary>
    ///     Test that SonarQualityResult can be created with all required properties
    /// </summary>
    [Fact]
    public void SonarQualityResult_Constructor_AllProperties_CreatesInstance()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions = [new("new_coverage", "LT", "80", "75.5", "ERROR")];

        var metricNames = new Dictionary<string, string>
        {
            { "new_coverage", "Coverage on New Code" }
        };

        // Act
        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project Name",
            "ERROR",
            conditions,
            metricNames,
            [],
            []);
        // Assert - verify all properties are set correctly
        Assert.Equal("https://sonarcloud.io", result.ServerUrl);
        Assert.Equal("test_project", result.ProjectKey);
        Assert.Equal("Test Project Name", result.ProjectName);
        Assert.Equal("ERROR", result.QualityGateStatus);
        Assert.Single(result.Conditions);
        Assert.Single(result.MetricNames);
    }

    /// <summary>
    ///     Test ToMarkdown with depth 1 produces correct output
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_Depth1_ProducesCorrectOutput()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions =
        [
            new("new_coverage", "LT", "80", "75.5", "ERROR"),
            new("new_bugs", "GT", "0", "2", "ERROR")
        ];

        var metricNames = new Dictionary<string, string>
        {
            { "new_coverage", "Coverage on New Code" },
            { "new_bugs", "New Bugs" }
        };

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "ERROR",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify the markdown contains expected elements; the exact dashboard line proves that a
        // result without a pull request links to the project with no pullRequest suffix
        Assert.NotNull(markdown);
        Assert.Contains("# Test Project Sonar Analysis", markdown);
        Assert.Contains(
            "**Dashboard:** <https://sonarcloud.io/dashboard?id=test_project>" + Environment.NewLine,
            markdown);
        Assert.Contains("**Quality Gate Status:** ERROR", markdown);
        Assert.Contains("## Conditions", markdown);
        Assert.Contains("| Metric | Status | Comparator | Threshold | Actual |", markdown);
        Assert.Contains("|:-------------------------------|:-----:|:--:|--------:|-------:|", markdown);
        Assert.Contains("| Coverage on New Code | ERROR | LT | 80 | 75.5 |", markdown);
        Assert.Contains("| New Bugs | ERROR | GT | 0 | 2 |", markdown);
        Assert.Contains("Found no issues", markdown);
        Assert.Contains("Found no security hot-spots", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown for a pull request result links the dashboard to the URL-encoded pull request
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithPullRequest_IncludesPullRequestInDashboardLink()
    {
        // Arrange - a pull request key with a reserved character, to prove it is URL-encoded
        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            [],
            [])
        {
            PullRequest = "pr/42"
        };

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - the dashboard link opens the pull request
        Assert.Contains("**Dashboard:** <https://sonarcloud.io/dashboard?id=test_project&pullRequest=pr%2F42>", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with depth 3 uses correct heading levels
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_Depth3_UsesCorrectHeadingLevels()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions = [new("new_coverage", "LT", "80", "75.5", "ERROR")];

        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "ERROR",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(3);

        // Assert - verify heading levels
        Assert.Contains("### Test Project Sonar Analysis", markdown);
        Assert.Contains("#### Conditions", markdown);
        Assert.Contains("#### Issues", markdown);
        Assert.Contains("#### Security Hot-Spots", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with empty conditions list
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_NoConditions_ExcludesConditionsSection()
    {
        // Arrange
        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify conditions section is not present but Issues and Hot-Spots are
        Assert.Contains("# Test Project Sonar Analysis", markdown);
        Assert.Contains("**Quality Gate Status:** OK", markdown);
        Assert.DoesNotContain("## Conditions", markdown);
        Assert.Contains("## Issues", markdown);
        Assert.Contains("## Security Hot-Spots", markdown);
        Assert.Contains("Found no issues", markdown);
        Assert.Contains("Found no security hot-spots", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with null threshold and actual values
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_NullThresholdAndActual_RendersEmptyCells()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions = [new("new_coverage", "LT", null, null, "OK")];

        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify null values are shown as empty in table (the metric key's underscore is escaped)
        Assert.Contains("| Metric | Status | Comparator | Threshold | Actual |", markdown);
        Assert.Contains(@"| new\_coverage | OK | LT |  |  |", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with depth less than 1 throws exception
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_DepthLessThan1_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            metricNames,
            [],
            []);

        // Act / Assert: depth 0 must throw ArgumentOutOfRangeException
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => result.ToMarkdown(0));
        Assert.Equal("depth", ex.ParamName);
        Assert.Contains("Depth must be between 1 and 6", ex.Message);
    }

    /// <summary>
    ///     Test ToMarkdown with depth greater than 6 throws exception
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_DepthGreaterThan6_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            metricNames,
            [],
            []);

        // Act / Assert: depth 7 must throw ArgumentOutOfRangeException
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => result.ToMarkdown(7));
        Assert.Equal("depth", ex.ParamName);
        Assert.Contains("Depth must be between 1 and 6", ex.Message);
    }

    /// <summary>
    ///     Test ToMarkdown with maximum depth of 6
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_Depth6_ProducesCorrectOutput()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions = [new("new_coverage", "LT", "80", "75.5", "ERROR")];

        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "ERROR",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(6);

        // Assert - verify heading levels (subheading is capped at 6)
        Assert.Contains("###### Test Project Sonar Analysis", markdown);
        Assert.Contains("###### Conditions", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with WARN status
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WarnStatus_ProducesCorrectOutput()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions = [new("new_coverage", "LT", "80", "78.5", "WARN")];

        var metricNames = new Dictionary<string, string>();

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "WARN",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert
        Assert.Contains("# Test Project Sonar Analysis", markdown);
        Assert.Contains("**Quality Gate Status:** WARN", markdown);
        Assert.Contains(@"| new\_coverage | WARN | LT | 80 | 78.5 |", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown uses friendly metric names when available
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithFriendlyNames_UsesFriendlyNames()
    {
        // Arrange
        IReadOnlyList<SonarQualityCondition> conditions =
        [
            new("new_coverage", "LT", "80", "75.5", "ERROR"),
            new("unknown_metric", "GT", "0", "5", "ERROR")
        ];

        var metricNames = new Dictionary<string, string>
        {
            { "new_coverage", "Coverage on New Code" }
            // unknown_metric not in dictionary - should fall back to key
        };

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "ERROR",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify friendly name is used when available, key used as fallback (underscore escaped)
        Assert.Contains("| Coverage on New Code | ERROR | LT | 80 | 75.5 |", markdown);
        Assert.Contains(@"| unknown\_metric | ERROR | GT | 0 | 5 |", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with issues produces compiler-style output and cleans component paths
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithIssues_ProducesCompilerStyleOutput()
    {
        // Arrange
        IReadOnlyList<SonarIssue> issues =
        [
            new("key1", "csharpsquid:S1234", "MAJOR", "test_project:src/File.cs", 42, "Issue message", "BUG"),
            new("key2", "csharpsquid:S5678", "MINOR", "test_project:src/Another.cs", null, "Another issue", "CODE_SMELL")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify compiler-style output and cleaned component paths
        Assert.Contains("Found 2 issues", markdown);
        Assert.Contains("src/File.cs(42): MAJOR BUG [csharpsquid:S1234] Issue message", markdown);
        Assert.Contains(@"src/Another.cs: MINOR CODE\_SMELL [csharpsquid:S5678] Another issue", markdown);
        // Verify component paths are cleaned (no "test_project:" prefix in file paths)
        var issuesSection = markdown.Split("## Issues")[1].Split("## Security Hot-Spots")[0];
        Assert.DoesNotContain("test_project:src/", issuesSection);
    }

    /// <summary>
    ///     Test ToMarkdown with hot-spots produces compiler-style output and cleans component paths
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithHotSpots_ProducesCompilerStyleOutput()
    {
        // Arrange
        IReadOnlyList<SonarHotSpot> hotSpots =
        [
            new("key1", "test_project:src/Secure.cs", 10, "Security issue", "sql-injection", "HIGH"),
            new("key2", "test_project:src/Auth.cs", null, "Auth issue", "weak-cryptography", "MEDIUM")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            [],
            hotSpots);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify compiler-style output and cleaned component paths
        Assert.Contains("Found 2 security hot-spots", markdown);
        Assert.Contains("src/Secure.cs(10): HIGH [sql-injection] Security issue", markdown);
        Assert.Contains("src/Auth.cs: MEDIUM [weak-cryptography] Auth issue", markdown);
        // Verify component paths are cleaned (no "test_project:" prefix in file paths)
        var hotSpotsSection = markdown.Split("## Security Hot-Spots")[1];
        Assert.DoesNotContain("test_project:src/", hotSpotsSection);
    }

    /// <summary>
    ///     Test ToMarkdown with singular counts shows correct text
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithSingularCounts_ShowsCorrectText()
    {
        // Arrange
        IReadOnlyList<SonarIssue> issues =
        [
            new("key1", "csharpsquid:S1234", "MAJOR", "test_project:src/File.cs", 42, "Issue message", "BUG")
        ];

        IReadOnlyList<SonarHotSpot> hotSpots =
        [
            new("hs1", "test_project:src/Secure.cs", 10, "Security issue", "sql-injection", "HIGH")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            hotSpots);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify singular forms are used
        Assert.Contains("Found 1 issue", markdown);
        Assert.Contains("Found 1 security hot-spot", markdown);
        Assert.DoesNotContain("Found 1 issues", markdown);
        Assert.DoesNotContain("Found 1 security hot-spots", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with multiple issues includes line breaks between items
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithMultipleIssues_IncludesLineBreaksBetweenItems()
    {
        // Arrange
        IReadOnlyList<SonarIssue> issues =
        [
            new("key1", "rule1", "MAJOR", "test_project:src/File1.cs", 10, "First issue", "BUG"),
            new("key2", "rule2", "MINOR", "test_project:src/File2.cs", 20, "Second issue", "CODE_SMELL"),
            new("key3", "rule3", "CRITICAL", "test_project:src/File3.cs", 30, "Third issue", "VULNERABILITY")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify each issue ends with two spaces immediately before line ending
        Assert.Contains($"src/File1.cs(10): MAJOR BUG [rule1] First issue  {Environment.NewLine}", markdown);
        Assert.Contains($@"src/File2.cs(20): MINOR CODE\_SMELL [rule2] Second issue  {Environment.NewLine}", markdown);
        Assert.Contains($"src/File3.cs(30): CRITICAL VULNERABILITY [rule3] Third issue  {Environment.NewLine}", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown with multiple hot-spots includes line breaks between items
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_WithMultipleHotSpots_IncludesLineBreaksBetweenItems()
    {
        // Arrange
        IReadOnlyList<SonarHotSpot> hotSpots =
        [
            new("hs1", "test_project:src/Secure1.cs", 10, "First hot-spot", "sql-injection", "HIGH"),
            new("hs2", "test_project:src/Secure2.cs", 20, "Second hot-spot", "weak-cryptography", "MEDIUM"),
            new("hs3", "test_project:src/Secure3.cs", 30, "Third hot-spot", "xss", "LOW")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            [],
            hotSpots);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - verify each hot-spot ends with two spaces immediately before line ending
        Assert.Contains($"src/Secure1.cs(10): HIGH [sql-injection] First hot-spot  {Environment.NewLine}", markdown);
        Assert.Contains($"src/Secure2.cs(20): MEDIUM [weak-cryptography] Second hot-spot  {Environment.NewLine}", markdown);
        Assert.Contains($"src/Secure3.cs(30): LOW [xss] Third hot-spot  {Environment.NewLine}", markdown);
    }

    /// <summary>
    ///     Test CleanComponent fall-through path where component has no project key prefix
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_ComponentWithoutProjectKeyPrefix_PassesThroughUnchanged()
    {
        // Arrange - component does not start with "{ProjectKey}:"
        IReadOnlyList<SonarIssue> issues =
        [
            new("key1", "rule:S1234", "MAJOR", "external-component", null, "Some issue", "BUG")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - component without prefix is passed through unchanged
        Assert.Contains("external-component: MAJOR BUG [rule:S1234] Some issue", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown escapes the angle brackets of a generic type in an issue message so renderers do
    ///     not drop them as inline HTML tags
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_IssueMessageWithGenericType_EscapesAngleBrackets()
    {
        // Arrange - a real SonarQube message whose generic type arguments look like HTML tags
        IReadOnlyList<SonarIssue> issues =
        [
            new(
                "key1",
                "csharpsquid:S6608",
                "MINOR",
                "test_project:src/Help.cs",
                12,
                "Change return type of method 'BuildCodePoints' from " +
                "'System.Collections.Generic.IReadOnlyList<int>' to " +
                "'System.Collections.Generic.List<int>' for improved performance",
                "CODE_SMELL")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - every angle bracket is backslash-escaped and no raw tag remains
        Assert.Contains(
            @"src/Help.cs(12): MINOR CODE\_SMELL [csharpsquid:S6608] Change return type of method " +
            @"'BuildCodePoints' from 'System.Collections.Generic.IReadOnlyList\<int\>' to " +
            @"'System.Collections.Generic.List\<int\>' for improved performance  " + Environment.NewLine,
            markdown);
        Assert.DoesNotContain("<int>", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown escapes Markdown-significant characters in the fields of an issue
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_IssueWithSpecialCharacters_EscapesMarkdownCharacters()
    {
        // Arrange - an issue whose component, rule, and message contain emphasis, code, entity, link,
        // heading, table, strikethrough, math, and escape characters
        IReadOnlyList<SonarIssue> issues =
        [
            new(
                "key1",
                "rule_[x]",
                "MAJOR",
                "test_project:src/My_File.cs",
                7,
                @"Use *args* or __name__ in `call` & avoid [link](url) #1 a|b ~~old~~ $5 C:\path",
                "BUG")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - each special character is backslash-escaped while SonarMark's own brackets around the
        // rule and the trailing two-space line break are unchanged
        Assert.Contains(
            @"src/My\_File.cs(7): MAJOR BUG [rule\_\[x\]] Use \*args\* or \_\_name\_\_ in \`call\` \& " +
            @"avoid \[link\](url) \#1 a\|b \~\~old\~\~ \$5 C:\\path  " + Environment.NewLine,
            markdown);
    }

    /// <summary>
    ///     Test ToMarkdown replaces line breaks in an issue message with a single space so each issue stays on
    ///     one report line
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_IssueMessageWithLineBreaks_KeepsIssueOnOneLine()
    {
        // Arrange - a message containing CRLF, LF, and a blank line
        IReadOnlyList<SonarIssue> issues =
        [
            new("key1", "rule1", "MAJOR", "test_project:src/File.cs", 3, "First\r\nSecond\n\n# Third", "BUG")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            issues,
            []);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - each run of line breaks becomes one space and the would-be heading marker is escaped
        Assert.Contains(
            $@"src/File.cs(3): MAJOR BUG [rule1] First Second \# Third  {Environment.NewLine}",
            markdown);
    }

    /// <summary>
    ///     Test ToMarkdown escapes Markdown-significant characters in the fields of a security hot-spot
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_HotSpotWithSpecialCharacters_EscapesMarkdownCharacters()
    {
        // Arrange - a hot-spot whose component, probability, category, and message contain special characters
        IReadOnlyList<SonarHotSpot> hotSpots =
        [
            new(
                "hs1",
                "test_project:src/Web_App.cs",
                9,
                "Make sure <script> & `eval` usage is safe",
                "insecure_conf",
                "HIGH*")
        ];

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "test_project",
            "Test Project",
            "OK",
            [],
            new Dictionary<string, string>(),
            [],
            hotSpots);

        // Act
        var markdown = result.ToMarkdown(1);

        // Assert - server-supplied text is escaped while SonarMark's own brackets are unchanged
        Assert.Contains(
            @"src/Web\_App.cs(9): HIGH\* [insecure\_conf] Make sure \<script\> \& \`eval\` usage is safe  " +
            Environment.NewLine,
            markdown);
        Assert.DoesNotContain("<script>", markdown);
    }

    /// <summary>
    ///     Test ToMarkdown escapes Markdown-significant characters in the header and the conditions table
    /// </summary>
    [Fact]
    public void SonarQualityResult_ToMarkdown_HeaderAndConditionsWithSpecialCharacters_EscapesMarkdownCharacters()
    {
        // Arrange - a project name, gate status, metric name, and condition values with special characters
        IReadOnlyList<SonarQualityCondition> conditions = [new("new_metric", "<", "8|0", "7*5", "ERROR_X")];

        var metricNames = new Dictionary<string, string>
        {
            { "new_metric", "Bugs | <New> Code" }
        };

        var result = new SonarQualityResult(
            "https://sonarcloud.io",
            "my_project",
            "C# *Tools* & <More>",
            "ERROR_X",
            conditions,
            metricNames,
            [],
            []);

        // Act
        var markdown = result.ToMarkdown(2);

        // Assert - the heading, status, and every table cell are escaped; the dashboard URL stays URI-escaped
        Assert.Contains(@"## C\# \*Tools\* \& \<More\> Sonar Analysis" + Environment.NewLine, markdown);
        Assert.Contains(@"**Quality Gate Status:** ERROR\_X" + Environment.NewLine, markdown);
        Assert.Contains(@"| Bugs \| \<New\> Code | ERROR\_X | \< | 8\|0 | 7\*5 |", markdown);
        Assert.Contains("**Dashboard:** <https://sonarcloud.io/dashboard?id=my_project>", markdown);
    }

    /// <summary>
    ///     Test SonarQualityCondition can be created with all properties
    /// </summary>
    [Fact]
    public void SonarQualityCondition_Constructor_AllProperties_CreatesInstance()
    {
        // Arrange - no setup required

        // Act
        var condition = new SonarQualityCondition(
            "new_coverage",
            "LT",
            "80",
            "75.5",
            "ERROR");

        // Assert
        Assert.Equal("new_coverage", condition.Metric);
        Assert.Equal("LT", condition.Comparator);
        Assert.Equal("80", condition.ErrorThreshold);
        Assert.Equal("75.5", condition.ActualValue);
        Assert.Equal("ERROR", condition.Status);
    }
}
