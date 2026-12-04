---
title: Getting started
summary: Install the tool, check that it works, and write a first report.
aliases:
  - start
  - quickstart
  - examples
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - sonar-server
  - reports
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.SonarMark
  - name: run-in-ci
    kind: snippet
    language: shell
    save-as: run-in-ci.sh
    description: Restore the manifest tools in CI, then run the tool.
    content: |
      dotnet tool restore
      dotnet {{tool}} --version
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: validate
    kind: command
    language: shell
    description: Run the built-in self-tests. Exits 0 when every test passes.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: first-report
    kind: snippet
    language: shell
    save-as: first-report.sh
    description: Read a SonarCloud project and write its quality report. Needs the server.
    content: 'dotnet {{tool}} --server https://sonarcloud.io --project-key my-org_my-project --report quality.md'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the list of options.
    content: '{{tool}} help command-line'
    expect: '--server'
---
{{tool}} reads the quality gate, issues, and security hot-spots of a project from a SonarQube or SonarCloud server,
writes them as a Markdown report, and can fail a build when the quality gate fails.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or later). A local tool runs as
   `dotnet {{tool}}`, as in every command below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.SonarMark
   ```

2. Check that it works. This runs the built-in self-tests without a server and exits 0 when all pass (more in
   [[self-validation]]):

   ```shell
   dotnet {{tool}} --validate
   ```

3. Set the SONAR_TOKEN environment variable to a token of the server (more in [[sonar-server]]), then read your
   project and write its report (more in [[reports]]). The tool prints the quality gate status and the numbers of
   issues and hot-spots:

   ```shell
   dotnet {{tool}} --server https://sonarcloud.io --project-key my-org_my-project --report quality.md
   ```

4. To fail the build when the quality gate fails, add --enforce: the run then exits 1 when the gate status is ERROR
   (more in [[quality-gates]]).

The other topics write commands as `{{tool}} ...`, the global form; with a local tool, start them with
`dotnet {{tool}}`. Print a topic with `dotnet {{tool}} help TOPIC`, find one with
`dotnet {{tool}} help --search WORDS`, and add --json to get any help answer as JSON.

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already exists, and commit that file. In CI, set up
.NET 10 first when the runner has an older one (for example actions/setup-dotnet with `dotnet-version: 10.x`), then
restore the tools and run them with the `dotnet` prefix:

```shell
dotnet tool restore
dotnet {{tool}} --version
```

For one machine, install it globally with `dotnet tool install -g DemaConsulting.SonarMark` and run it as {{tool}},
without the `dotnet` prefix.

{{tool}} reads only from the server that --server names, and writes only the files that options name, apart from a
temporary folder that --validate uses. This help describes {{tool}} {{version}}.
