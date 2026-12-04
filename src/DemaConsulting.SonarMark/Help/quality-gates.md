---
title: Quality gates
summary: Fail a build when the quality gate of the project fails.
aliases:
  - enforce
  - quality-gate
  - gate
tags:
  - reference
order: 5
see-also:
  - reports
  - troubleshooting
examples:
  - name: enforce
    kind: snippet
    language: shell
    save-as: enforce.sh
    description: Exit 1 when the quality gate fails. Needs the server.
    content: '{{tool}} --server https://sonar.example.com --project-key my-project --enforce'
  - name: enforce-report
    kind: snippet
    language: shell
    save-as: enforce-report.sh
    description: Write the report and fail the build when the gate fails. Needs the server.
    content: '{{tool}} --server https://sonar.example.com --project-key my-project --enforce --report quality.md'
---
The server computes the quality gate of the project from its analysis. {{tool}} reads the status of the gate and
prints it as `Quality Gate Status: STATUS`. Add --enforce to fail the build when the gate fails:

```shell
{{tool}} --server https://sonar.example.com --project-key my-project --enforce
```

With --enforce, a status of ERROR prints `Error: Quality gate failed` and the run exits 1. Any other status, such as
OK or NONE, passes. Without --enforce the gate status does not change the exit code.

## Report

The --report file is still written when the gate fails (example: [[#enforce-report]]), so a failed build keeps the
reasons: the Conditions table of the report shows each condition of the gate with its threshold and actual value
([[reports]]).

## In a pipeline

Run {{tool}} after the analysis has finished on the server. Publish the report as a build artifact or in the job
summary. With --silent the exit code still reports a failed gate, and --log keeps the error message.

Both examples need a live server and a token ([[sonar-server]]).
