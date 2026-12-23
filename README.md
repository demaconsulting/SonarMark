# ![SonarMark: Code quality reports from SonarQube or SonarCloud][hero]

[![GitHub forks][badge-forks]][link-forks]
[![GitHub stars][badge-stars]][link-stars]
[![GitHub contributors][badge-contributors]][link-contributors]
[![License][badge-license]][link-license]
[![Build][badge-build]][link-build]
[![Quality Gate][badge-quality]][link-quality]
[![Security][badge-security]][link-security]
[![NuGet][badge-nuget]][link-nuget]

## Overview

SonarMark is a .NET command-line tool that generates comprehensive markdown reports from SonarQube/SonarCloud
analysis results. It fetches quality gate status, issues, and security hot-spots directly from the
SonarQube/SonarCloud API, making it easy to integrate code quality reporting into your CI/CD pipelines and
documentation workflows.

The workflow below shows how to use it: analyze your project with SonarCloud or SonarQube, run SonarMark from the
command line or a CI pipeline, and use the generated quality report and exit code as a quality gate and compliance
evidence.

![SonarMark workflow: analyze your project with SonarCloud or SonarQube, run sonarmark with the server, project key,
branch, and token options, get a markdown quality report with the quality gate status, issues, and security hot-spots
plus a pass/fail exit code, then use them as a CI quality gate, code quality documents, compliance evidence, or in pull
request reviews][workflow]

## Features

- 📊 **Quality Gate Reports** - Retrieve and report quality gate status with detailed conditions
- 🐛 **Issue Analysis** - Fetch and list issues by type and severity
- 🔒 **Security Hot-Spots** - Identify and report security vulnerabilities requiring review
- 📝 **Markdown Output** - Generate human-readable markdown reports for easy sharing
- 🚀 **CI/CD Integration** - Enforce quality gates and fail builds on quality issues
- 🌐 **Multi-Platform** - Support for .NET 10 and 11 across Windows, Linux, and macOS
- ✅ **Self-Validation** - Built-in tests to verify functionality without requiring a live server
- 🔗 **API Integration** - Direct integration with SonarQube and SonarCloud REST APIs
- 💡 **Built-in Help** - `sonarmark help` serves help topics with runnable examples, search, and JSON output for
  AI agents

### Repository Practices

- 🔍 **Linting Enforcement** - LintMark, TextLint, and yamllint enforced on every CI run
- 📋 **Continuous Compliance** - Compliance evidence generated automatically on every CI run, following
  the [Continuous Compliance][link-continuous-compliance] methodology
- 🗂️ **Requirements Traceability** - Requirements linked to passing tests with auto-generated trace matrix

## Installation

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) 10.0 or 11.0

### Global Installation

Install SonarMark as a global .NET tool for system-wide use:

```bash
dotnet tool install --global DemaConsulting.SonarMark
```

Verify the installation:

```bash
sonarmark --version
```

### Local Installation

Install SonarMark as a local tool in your project (recommended for team projects):

```bash
dotnet new tool-manifest  # if you don't have a tool manifest already
dotnet tool install DemaConsulting.SonarMark
```

Run the tool:

```bash
dotnet sonarmark --version
```

## Usage

### Basic Usage

Run the tool with the `--help` option to see available commands and options:

```bash
sonarmark --help
```

This will display:

```text
Usage: sonarmark [options]
       sonarmark help [topic]

Options:
  -v, --version              Display version information
  -?, -h, --help             Display this help message
  --silent                   Suppress console output
  --validate                 Run self-validation
  --results <file>           Write validation results to file (.trx or .xml)
  --enforce                  Return non-zero exit code if quality gate fails
  --log <file>               Write output to log file
  --server <url>             SonarQube/SonarCloud server URL
  --project-key <key>        SonarQube/SonarCloud project key
  --branch <name>            Branch name to query (default: main branch)
  --pull-request <key>       Pull request key to query (not with --branch)
  --token <token>            Personal access token for SonarQube/SonarCloud
  --report <file>            Export quality results to markdown file
  --depth <depth>            Markdown header depth for report (default: 1)
  --report-depth <depth>     Alias for --depth (deprecated)

Run 'sonarmark help' for topics and examples.
```

### Quick Start Examples

**Generate a report for the main branch:**

```bash
sonarmark --server https://sonarcloud.io \
  --project-key my-org_my-project \
  --token $SONAR_TOKEN \
  --report quality-report.md
```

**Generate a report for a specific branch:**

```bash
sonarmark --server https://sonarcloud.io \
  --project-key my-org_my-project \
  --branch feature/new-feature \
  --token $SONAR_TOKEN \
  --report quality-report.md
```

**Generate a report for a pull request:**

```bash
sonarmark --server https://sonarcloud.io \
  --project-key my-org_my-project \
  --pull-request 42 \
  --token $SONAR_TOKEN \
  --report pr-quality-report.md
```

`--pull-request` cannot be combined with `--branch`. A pull request report lists only issues and security hot-spots
on new code, and its quality gate uses only conditions on new code. Pull request analysis requires SonarCloud or
SonarQube Server Developer Edition or higher.

**Enforce quality gate in CI/CD:**

```bash
sonarmark --server https://sonarcloud.io \
  --project-key my-org_my-project \
  --token $SONAR_TOKEN \
  --enforce
```

**Run self-validation:**

```bash
sonarmark --validate
```

**Run self-validation with test results output:**

```bash
sonarmark --validate --results validation-results.trx
```

**List the built-in help topics, then read one:**

```bash
sonarmark help
sonarmark help getting-started
```

## Self Validation

Running self-validation produces a report containing the following information:

```text
# DEMA Consulting SonarMark

| Information         | Value                                              |
| :------------------ | :------------------------------------------------- |
| SonarMark Version   | <version>                                          |
| Machine Name        | <machine-name>                                     |
| OS Version          | <os-version>                                       |
| DotNet Runtime      | <dotnet-runtime-version>                           |
| Time Stamp          | <timestamp> UTC                                    |

✓ SonarMark_QualityGateRetrieval - Passed
✓ SonarMark_IssuesRetrieval - Passed
✓ SonarMark_HotSpotsRetrieval - Passed
✓ SonarMark_MarkdownReportGeneration - Passed

Total Tests: 4
Passed: 4
Failed: 0
```

Each test in the report proves:

- **`SonarMark_QualityGateRetrieval`** - Verifies fetching and processing quality gate status from SonarQube/SonarCloud.
- **`SonarMark_IssuesRetrieval`** - Verifies fetching and processing code issues with severity classification.
- **`SonarMark_HotSpotsRetrieval`** - Verifies fetching and processing security hot-spots and vulnerabilities.
- **`SonarMark_MarkdownReportGeneration`** - Verifies generating markdown reports with quality metrics and findings.

See the [User Guide][link-guide] for more details on the self-validation tests.

On validation failure the tool will exit with a non-zero exit code.

## Report Format

The generated markdown report includes:

1. **Project Header** - Project name and dashboard link
2. **Quality Gate Status** - Overall pass/fail status (OK, ERROR, WARN, or NONE)
3. **Conditions** - Detailed quality gate conditions with metrics, comparators, thresholds, and actual values
4. **Issues** - Count and list of issues in compiler-style format with file, line, severity, type, rule, and message
5. **Security Hot-Spots** - Count and list of security vulnerabilities requiring review in compiler-style format

Example report structure:

```markdown
# Example Project Sonar Analysis

**Dashboard:** <https://sonarcloud.io/dashboard?id=my_project>

**Quality Gate Status:** ERROR

## Conditions

| Metric | Status | Comparator | Threshold | Actual |
|:-------------------------------|:-----:|:--:|--------:|-------:|
| Coverage on New Code | ERROR | LT | 80 | 65.5 |
| New Bugs | ERROR | GT | 0 | 3 |

## Issues

Found 2 issues

src/Program.cs(42): MAJOR CODE\_SMELL [csharpsquid:S1234] Remove this unused variable
src/Helper.cs(15): MINOR CODE\_SMELL [csharpsquid:S5678] Refactor this method

## Security Hot-Spots

Found 1 security hot-spot

src/Database.cs(88): HIGH [sql-injection] Make sure using this SQL query is safe
```

## Building

```pwsh
pwsh ./build.ps1 -All
```

## User Guide

The SonarMark User Guide is available on the
[SonarMark releases page](https://github.com/demaconsulting/SonarMark/releases).

## Contributing

Contributions are welcome! We appreciate your interest in improving SonarMark.

Please see our [Contributing Guide](https://github.com/demaconsulting/SonarMark/blob/main/CONTRIBUTING.md) for
development setup, coding standards, and submission guidelines. Also review our
[Code of Conduct](https://github.com/demaconsulting/SonarMark/blob/main/CODE_OF_CONDUCT.md) for community guidelines.

For bug reports, feature requests, and questions, please use
[GitHub Issues](https://github.com/demaconsulting/SonarMark/issues).

## License

This project is licensed under the MIT License - see the
[LICENSE](https://github.com/demaconsulting/SonarMark/blob/main/LICENSE) file for details.

By contributing to this project, you agree that your contributions will be licensed under the MIT License.

## Support

- 🐛 **Report Bugs**: [GitHub Issues](https://github.com/demaconsulting/SonarMark/issues)
- 💡 **Request Features**: [GitHub Issues](https://github.com/demaconsulting/SonarMark/issues)
- ❓ **Ask Questions**: [GitHub Discussions](https://github.com/demaconsulting/SonarMark/discussions)
- 📖 **Documentation**: [User Guide](https://github.com/demaconsulting/SonarMark/releases)
- 🤝 **Contributing**: [Contributing Guide](https://github.com/demaconsulting/SonarMark/blob/main/CONTRIBUTING.md)

## Security

For security concerns and vulnerability reporting, please see our
[Security Policy](https://github.com/demaconsulting/SonarMark/blob/main/SECURITY.md).

## Acknowledgments

SonarMark is built with the following open-source projects:

- [.NET](https://dotnet.microsoft.com/) - Cross-platform framework for building applications
- [SonarQube](https://www.sonarqube.org/) - Continuous code quality inspection
- [SonarCloud](https://sonarcloud.io/) - Cloud-based code quality and security service
- [DemaConsulting.TestResults](https://github.com/demaconsulting/TestResults) - Test results parsing library

<!-- Badge References -->
[badge-forks]: https://img.shields.io/github/forks/demaconsulting/SonarMark?style=plastic
[badge-stars]: https://img.shields.io/github/stars/demaconsulting/SonarMark?style=plastic
[badge-contributors]: https://img.shields.io/github/contributors/demaconsulting/SonarMark?style=plastic
[badge-license]: https://img.shields.io/github/license/demaconsulting/SonarMark?style=plastic
[badge-build]: https://img.shields.io/github/actions/workflow/status/demaconsulting/SonarMark/build_on_push.yaml?style=plastic
[badge-quality]: https://sonarcloud.io/api/project_badges/measure?project=demaconsulting_SonarMark&metric=alert_status
[badge-security]: https://sonarcloud.io/api/project_badges/measure?project=demaconsulting_SonarMark&metric=security_rating
[badge-nuget]: https://img.shields.io/nuget/v/DemaConsulting.SonarMark?style=plastic

<!-- Link References -->
[link-forks]: https://github.com/demaconsulting/SonarMark/network/members
[hero]: https://raw.githubusercontent.com/demaconsulting/SonarMark/main/docs/images/hero.png
[workflow]: https://raw.githubusercontent.com/demaconsulting/SonarMark/main/docs/images/workflow.png
[link-guide]: https://github.com/demaconsulting/SonarMark/releases
[link-stars]: https://github.com/demaconsulting/SonarMark/stargazers
[link-contributors]: https://github.com/demaconsulting/SonarMark/graphs/contributors
[link-license]: https://github.com/demaconsulting/SonarMark/blob/main/LICENSE
[link-build]: https://github.com/demaconsulting/SonarMark/actions/workflows/build_on_push.yaml
[link-quality]: https://sonarcloud.io/dashboard?id=demaconsulting_SonarMark
[link-security]: https://sonarcloud.io/dashboard?id=demaconsulting_SonarMark
[link-nuget]: https://www.nuget.org/packages/DemaConsulting.SonarMark
[link-continuous-compliance]: https://github.com/demaconsulting/ContinuousCompliance
