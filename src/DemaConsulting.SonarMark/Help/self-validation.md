---
title: Self-validation
summary: Prove that the installed tool works, and save the evidence as test results.
aliases:
  - validate
tags:
  - reference
order: 6
see-also:
  - command-line
examples:
  - name: run
    kind: command
    language: shell
    description: Run the self-tests. Prints one line per test and exits 0 when all pass.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: trx
    kind: command
    language: shell
    description: Also write the results as a TRX file.
    content: '{{tool}} --validate --results validation.trx'
    expect: 'Results written to validation.trx'
  - name: junit
    kind: command
    language: shell
    description: Write the results as JUnit XML instead.
    content: '{{tool}} --validate --results validation.xml'
    expect: 'Results written to validation.xml'
  - name: depth
    kind: command
    language: shell
    description: Start the report at heading level 2 to embed it in a larger document.
    content: '{{tool}} --validate --depth 2'
    expect: '## DEMA Consulting SonarMark'
  - name: bad-extension
    kind: command
    language: shell
    description: Any other extension is an error. Exits 1.
    content: '{{tool}} --validate --results validation.txt'
    exit: 1
    expect: 'Unsupported results file format'
---
--validate runs a short set of tests of the tool itself against server answers built into the tool, in a temporary
folder. It needs no server, token, or network, so a regulated project can show that the installed version works on
its build machine. Add --results to record the outcome:

```shell
{{tool}} --validate
{{tool}} --validate --results validation.trx
```

The output is Markdown: a heading, a table of the tool version, machine name, operating system, .NET runtime, and
time stamp, one line per test that ends in `Passed`, or in `Failed` and the reason, and then `Total Tests`, `Passed`,
and `Failed` lines. The exit code is 0 only when every test passes. --depth N sets the level of the heading
(example: [[#depth]]).

## Results file

The extension of --results FILE chooses the format: .trx writes a Visual Studio TRX file and .xml writes JUnit XML,
both readable by CI test-report tasks. A missing folder of the file is created. Any other extension is an error
after the tests ran (example: [[#bad-extension]]). --result is an older name of --results.

## Evidence

The tests have stable names, `SonarMark_QualityGateRetrieval`, `SonarMark_IssuesRetrieval`,
`SonarMark_HotSpotsRetrieval`, and `SonarMark_MarkdownReportGeneration`, so a requirements file can list them as
the tests that prove the tool works in its environment.
