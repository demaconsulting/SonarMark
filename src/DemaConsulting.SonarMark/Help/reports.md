---
title: Markdown reports
summary: Write the quality results as a Markdown report, and set its heading depth.
aliases:
  - report
  - markdown
tags:
  - reference
order: 4
see-also:
  - sonar-server
  - quality-gates
examples:
  - name: report
    kind: snippet
    language: shell
    save-as: report.sh
    description: Write the quality results of a project as a Markdown report. Needs the server.
    content: '{{tool}} --server https://sonar.example.com --project-key my-project --report quality.md'
  - name: depth
    kind: snippet
    language: shell
    save-as: depth.sh
    description: Start the report at heading level 2 to embed it in a larger document. Needs the server.
    content: '{{tool}} --server https://sonar.example.com --project-key my-project --report quality.md --depth 2'
  - name: bad-depth
    kind: command
    language: shell
    description: A depth outside 1 to 6 is an error. Exits 1.
    content: '{{tool}} --depth 7'
    exit: 1
    expect: '--depth requires a depth between 1 and 6'
---
--report FILE writes the results that the tool read from the server to a Markdown file, to be read in build notes
or a pull request:

```shell
{{tool}} --server https://sonar.example.com --project-key my-project --report quality.md
```

An existing file is overwritten, and a missing folder is created. The tool prints
`Quality report generated successfully.` when the file is written. The report is written also when the quality gate
fails ([[quality-gates]]).

## Layout

The report has, in order:

- A heading at level --depth (default 1) with the text `PROJECT Sonar Analysis`, where PROJECT is the project name.
- The line `**Dashboard:**` with the link to the project on the server, or to the pull request with --pull-request.
- The line `**Quality Gate Status:**` with the status, such as OK or ERROR.
- A Conditions table of the quality gate conditions (metric, status, comparator, threshold, and actual value), only
  when the gate has any.
- An Issues section that starts with `Found no issues`, `Found 1 issue`, or `Found N issues`, then one line per open
  or confirmed issue: `FILE(LINE): SEVERITY TYPE [RULE] MESSAGE`.
- A Security Hot-Spots section that starts with `Found no security hot-spots`, `Found 1 security hot-spot`, or
  `Found N security hot-spots`, then one line per hot-spot: `FILE(LINE): PROBABILITY [CATEGORY] MESSAGE`.

The section headings are one level deeper than the first heading, at most level 6. File paths are shown without
the project key prefix, and without (LINE) when the finding has no line.

Text from the server, such as names, file paths, rules, and messages, is written so that it shows exactly as the
server reported it: Markdown characters such as `*`, `_`, `<`, and `>` are preceded by a backslash, and line breaks
become spaces. For example, `IReadOnlyList<int>` is written as `IReadOnlyList\<int\>`.

## Depth

--depth N sets the level of the first heading, so the report can be included in a larger document (example:
[[#depth]]). A value outside 1 to 6 is an error (example: [[#bad-depth]]). --report-depth is an older name of
--depth.

The [snippet] examples need a live server ([[sonar-server]]).
