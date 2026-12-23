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

using DemaConsulting.SonarMark.SonarIntegration;

namespace DemaConsulting.SonarMark.ReportGeneration;

/// <summary>
///     Aggregates all data returned by a SonarQube/SonarCloud quality gate query and renders it as a markdown
///     report via <see cref="ToMarkdown"/>; serves as the hand-off point between the SonarIntegration and
///     ReportGeneration subsystems.
/// </summary>
/// <param name="ServerUrl">Server URL</param>
/// <param name="ProjectKey">Project key</param>
/// <param name="ProjectName">Project name</param>
/// <param name="QualityGateStatus">Quality gate status (OK, WARN, ERROR, or NONE)</param>
/// <param name="Conditions">Quality gate conditions and their statuses</param>
/// <param name="MetricNames">Dictionary mapping metric keys to friendly names</param>
/// <param name="Issues">List of issues found in the project</param>
/// <param name="HotSpots">List of security hot-spots found in the project</param>
internal sealed record SonarQualityResult(
    string ServerUrl,
    string ProjectKey,
    string ProjectName,
    string QualityGateStatus,
    IReadOnlyList<SonarQualityCondition> Conditions,
    IReadOnlyDictionary<string, string> MetricNames,
    IReadOnlyList<SonarIssue> Issues,
    IReadOnlyList<SonarHotSpot> HotSpots)
{
    /// <summary>
    ///     ASCII punctuation characters that are backslash-escaped in server-supplied text by
    ///     <see cref="EscapeMarkdown"/>.
    /// </summary>
    /// <remarks>
    ///     Each character can start Markdown formatting, raw HTML, an entity, or a table cell boundary when it
    ///     appears in inline text: <c>\</c> (escapes), <c>`</c> (code spans), <c>*</c> and <c>_</c>
    ///     (emphasis), <c>[</c> and <c>]</c> (links), <c>&lt;</c> and <c>&gt;</c> (inline HTML, automatic
    ///     links, block quotes), <c>&amp;</c> (entity references), <c>#</c> (headings), <c>|</c> (table cells),
    ///     <c>~</c> (strikethrough), and <c>$</c> (math on renderers that support it). CommonMark allows any
    ///     ASCII punctuation to be backslash-escaped, so escaping these is always safe and renders the
    ///     original character.
    /// </remarks>
    private const string MarkdownSpecialCharacters = "\\`*_[]<>&#|~$";

    /// <summary>
    ///     Gets the key of the pull request the result was read for.
    /// </summary>
    /// <remarks>
    ///     Null (the default) when the result is for a branch or the main branch. When non-null and not empty
    ///     or whitespace, the report's dashboard link opens that pull request rather than the main branch; an
    ///     empty or whitespace value is treated like null. Kept out of the positional parameters because it is
    ///     optional and only affects the dashboard link.
    /// </remarks>
    public string? PullRequest { get; init; }

    /// <summary>
    ///     Converts the quality result to markdown format
    /// </summary>
    /// <remarks>
    ///     All text supplied by the server (project name, statuses, metric names, condition values, component
    ///     paths, rule keys, security categories, and messages) is escaped so it renders literally and the
    ///     report stays valid Markdown.
    /// </remarks>
    /// <param name="depth">The heading depth level (1-6) for the report title</param>
    /// <returns>Markdown representation of the quality result</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when depth is not between 1 and 6</exception>
    public string ToMarkdown(int depth)
    {
        // Validate that depth is in valid range for markdown headers
        if (depth < 1 || depth > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "Depth must be between 1 and 6");
        }

        // Calculate heading strings based on requested depth
        var heading = new string('#', depth);
        var subHeadingDepth = Math.Min(depth + 1, 6);
        var subHeading = new string('#', subHeadingDepth);
        var sb = new System.Text.StringBuilder();

        // Build markdown document by appending all sections
        AppendHeader(sb, heading);
        AppendConditionsSection(sb, subHeading);
        AppendIssuesSection(sb, subHeading);
        AppendHotSpotsSection(sb, subHeading);

        return sb.ToString();
    }

    /// <summary>
    ///     Builds the top-level heading, dashboard hyperlink, and quality gate status summary — the three
    ///     constant elements every report must open with to orient the reader and provide a direct link to
    ///     the live project dashboard.
    /// </summary>
    /// <remarks>
    ///     When <see cref="PullRequest"/> is non-null and not empty or whitespace, the dashboard link carries the
    ///     URL-encoded pull request key so it opens the pull request analysis the report describes.
    /// </remarks>
    /// <param name="sb">String builder to append to</param>
    /// <param name="heading">Heading prefix (e.g., "#" or "##")</param>
    private void AppendHeader(System.Text.StringBuilder sb, string heading)
    {
        // Add project name as main heading
        sb.AppendLine($"{heading} {EscapeMarkdown(ProjectName)} Sonar Analysis");
        sb.AppendLine();

        // Add dashboard link, pointing at the pull request when the result is for one (a blank key is ignored)
        var dashboardUrl = $"{ServerUrl.TrimEnd('/')}/dashboard?id={Uri.EscapeDataString(ProjectKey)}";
        if (!string.IsNullOrWhiteSpace(PullRequest))
        {
            dashboardUrl += $"&pullRequest={Uri.EscapeDataString(PullRequest)}";
        }

        sb.AppendLine($"**Dashboard:** <{dashboardUrl}>");
        sb.AppendLine();

        // Add quality gate status as text content
        sb.AppendLine($"**Quality Gate Status:** {EscapeMarkdown(QualityGateStatus)}");
        sb.AppendLine();
    }

    /// <summary>
    ///     Renders the quality gate conditions as a markdown table providing metric names, thresholds,
    ///     actual values, and per-condition status; skipped entirely when no conditions are defined so
    ///     reports for projects without a configured quality gate remain uncluttered.
    /// </summary>
    /// <param name="sb">String builder to append to</param>
    /// <param name="subHeading">Sub-heading prefix (e.g., "##" or "###")</param>
    private void AppendConditionsSection(System.Text.StringBuilder sb, string subHeading)
    {
        if (Conditions.Count == 0)
        {
            return;
        }

        sb.AppendLine($"{subHeading} Conditions");
        sb.AppendLine();

        // Add table header with alignment and appropriate column widths
        sb.AppendLine("| Metric | Status | Comparator | Threshold | Actual |");
        sb.AppendLine("|:-------------------------------|:-----:|:--:|--------:|-------:|");

        // Add table rows
        foreach (var condition in Conditions)
        {
            AppendConditionRow(sb, condition);
        }

        sb.AppendLine();
    }

    /// <summary>
    ///     Formats one quality gate condition as a markdown table row, substituting the human-readable
    ///     metric name from <see cref="MetricNames"/> when available so the report is readable without
    ///     knowledge of internal SonarQube metric keys.
    /// </summary>
    /// <param name="sb">String builder to append to</param>
    /// <param name="condition">Condition to format</param>
    private void AppendConditionRow(System.Text.StringBuilder sb, SonarQualityCondition condition)
    {
        // Use friendly name if available, otherwise fall back to metric key
        var metricName = MetricNames.TryGetValue(condition.Metric, out var friendlyName)
            ? friendlyName
            : condition.Metric;

        // Escape every server-supplied cell so it cannot break the table or add formatting
        sb.Append($"| {EscapeMarkdown(metricName)} ");
        sb.Append($"| {EscapeMarkdown(condition.Status)} ");
        sb.Append($"| {EscapeMarkdown(condition.Comparator)} ");
        sb.Append($"| {EscapeMarkdown(condition.ErrorThreshold)} ");
        sb.AppendLine($"| {EscapeMarkdown(condition.ActualValue)} |");
    }

    /// <summary>
    ///     Renders the issues section with a summary count followed by per-issue compiler-style location
    ///     lines; always emits the count line (even when zero) so the section is never absent from the
    ///     report and consumers can rely on its presence.
    /// </summary>
    /// <param name="sb">String builder to append to</param>
    /// <param name="subHeading">Sub-heading prefix (e.g., "##" or "###")</param>
    private void AppendIssuesSection(System.Text.StringBuilder sb, string subHeading)
    {
        sb.AppendLine($"{subHeading} Issues");
        sb.AppendLine();

        sb.AppendLine(FormatFoundText(Issues.Count, "issue"));
        sb.AppendLine();

        if (Issues.Count > 0)
        {
            foreach (var issue in Issues)
            {
                // Escape the server-supplied fields; the brackets around the rule and the trailing
                // two-space line break are SonarMark's own Markdown and are left as-is
                var component = EscapeMarkdown(CleanComponent(issue.Component));
                var lineInfo = issue.Line.HasValue ? $"({issue.Line})" : "";
                sb.AppendLine(
                    $"{component}{lineInfo}: {EscapeMarkdown(issue.Severity)} {EscapeMarkdown(issue.Type)} " +
                    $"[{EscapeMarkdown(issue.Rule)}] {EscapeMarkdown(issue.Message)}  ");
            }

            sb.AppendLine();
        }
    }

    /// <summary>
    ///     Renders the security hot-spots section with a summary count followed by per-hot-spot
    ///     compiler-style location lines, following the same layout contract as the issues section for
    ///     consistency.
    /// </summary>
    /// <param name="sb">String builder to append to</param>
    /// <param name="subHeading">Sub-heading prefix (e.g., "##" or "###")</param>
    private void AppendHotSpotsSection(System.Text.StringBuilder sb, string subHeading)
    {
        sb.AppendLine($"{subHeading} Security Hot-Spots");
        sb.AppendLine();

        sb.AppendLine(FormatFoundText(HotSpots.Count, "security hot-spot"));
        sb.AppendLine();

        if (HotSpots.Count > 0)
        {
            foreach (var hotSpot in HotSpots)
            {
                // Escape the server-supplied fields; the brackets around the category and the trailing
                // two-space line break are SonarMark's own Markdown and are left as-is
                var component = EscapeMarkdown(CleanComponent(hotSpot.Component));
                var lineInfo = hotSpot.Line.HasValue ? $"({hotSpot.Line})" : "";
                sb.AppendLine(
                    $"{component}{lineInfo}: {EscapeMarkdown(hotSpot.VulnerabilityProbability)} " +
                    $"[{EscapeMarkdown(hotSpot.SecurityCategory)}] {EscapeMarkdown(hotSpot.Message)}  ");
            }

            sb.AppendLine();
        }
    }

    /// <summary>
    ///     Centralizes the 'Found N item(s)' phrasing so all count lines use consistent wording and correct
    ///     pluralization without duplicating logic across callers.
    /// </summary>
    /// <param name="count">The count value</param>
    /// <param name="singularNoun">The singular form of the noun</param>
    /// <returns>Formatted text like "Found no issues", "Found 1 issue", or "Found 5 issues"</returns>
    private static string FormatFoundText(int count, string singularNoun)
    {
        return count switch
        {
            0 => $"Found no {singularNoun}s",
            1 => $"Found 1 {singularNoun}",
            _ => $"Found {count} {singularNoun}s"
        };
    }

    /// <summary>
    ///     Strips the SonarQube project-key prefix from a component path so report consumers see relative
    ///     source paths rather than opaque compound keys (e.g., <c>src/File.cs</c> instead of
    ///     <c>my-project:src/File.cs</c>).
    /// </summary>
    /// <param name="component">Component path from SonarQube</param>
    /// <returns>Cleaned component path</returns>
    private string CleanComponent(string component)
    {
        var prefix = $"{ProjectKey}:";
        if (component.StartsWith(prefix, StringComparison.Ordinal))
        {
            return component[prefix.Length..];
        }

        return component;
    }

    /// <summary>
    ///     Escapes server-supplied text so it renders literally when inserted into the inline text of the
    ///     Markdown report.
    /// </summary>
    /// <remarks>
    ///     SonarQube/SonarCloud text such as <c>IReadOnlyList&lt;int&gt;</c> would otherwise be parsed by
    ///     CommonMark renderers as raw HTML (and dropped), as emphasis, links, entities, or table cell
    ///     boundaries. Every character in <see cref="MarkdownSpecialCharacters"/> is prefixed with a
    ///     backslash, and each run of carriage-return and line-feed characters is replaced by a single space
    ///     so the text cannot end a report line or table row early. All other characters, including
    ///     punctuation such as <c>-</c>, <c>.</c>, <c>:</c>, and <c>/</c>, are kept as-is for readability.
    ///     Only the text supplied by the server is escaped; the Markdown that SonarMark writes around it is
    ///     not. Stateless and thread-safe.
    /// </remarks>
    /// <param name="text">Server-supplied text; null is treated as an empty string.</param>
    /// <returns>The escaped text, or an empty string when <paramref name="text"/> is null or empty.</returns>
    private static string EscapeMarkdown(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new System.Text.StringBuilder(text.Length);
        var previousWasLineBreak = false;
        foreach (var c in text)
        {
            // Collapse each run of line-break characters into a single space to keep the item on one line
            if (c is '\r' or '\n')
            {
                if (!previousWasLineBreak)
                {
                    sb.Append(' ');
                }

                previousWasLineBreak = true;
                continue;
            }

            // Backslash-escape characters that would otherwise be interpreted as Markdown or HTML
            previousWasLineBreak = false;
            if (MarkdownSpecialCharacters.Contains(c))
            {
                sb.Append('\\');
            }

            sb.Append(c);
        }

        return sb.ToString();
    }
}

/// <summary>
///     Represents a single quality gate condition within a <see cref="SonarQualityResult"/>; carries the raw
///     metric key, comparator, threshold, and actual value that the rendering pipeline maps into one table row.
/// </summary>
/// <param name="Metric">Metric key (e.g., "new_coverage", "new_bugs")</param>
/// <param name="Comparator">Comparison operator (e.g., "LT", "GT")</param>
/// <param name="ErrorThreshold">Error threshold value</param>
/// <param name="ActualValue">Actual value from analysis</param>
/// <param name="Status">Condition status (OK, WARN, ERROR)</param>
internal sealed record SonarQualityCondition(
    string Metric,
    string Comparator,
    string? ErrorThreshold,
    string? ActualValue,
    string Status);
