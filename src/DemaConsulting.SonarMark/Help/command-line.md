---
title: Command-line options
summary: Every option of the tool, and the order in which a run handles them.
aliases:
  - options
  - flags
tags:
  - reference
order: 2
see-also:
  - sonar-server
  - troubleshooting
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output and keep it in a log file.
    content: '{{tool}} --silent --log output.log --version'
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown argument is an error, printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: branch-and-pull-request
    kind: command
    language: shell
    description: A branch and a pull request cannot be read together. Exits 1.
    content: '{{tool}} --branch develop --pull-request 42'
    exit: 1
    expect: 'Error: --branch and --pull-request cannot be used together'
---
Every operation is an option, and options may come in any order. The only command is `{{tool}} help`, which must be
the first argument and takes topic names. Common runs:

```shell
{{tool}} --server https://sonarcloud.io --project-key my-org_my-project --report quality.md
{{tool}} --server https://sonarcloud.io --project-key my-org_my-project --enforce
{{tool}} --validate --results validation.trx
```

## Options

- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text.
- --silent: Hide console output. Errors still exit 1.
- --log FILE: Also write the output to a file, replacing it. A missing folder is created.
- --server URL: The server to read from ([[sonar-server]]).
- --project-key KEY: The key of the project on the server.
- --branch NAME: The branch to read. The default is the main branch.
- --pull-request KEY: The pull request to read, by its key. Cannot be combined with --branch.
- --token TOKEN: The token. The default is the SONAR_TOKEN environment variable.
- --report FILE: Write a Markdown report ([[reports]]).
- --depth N: First heading level of the report and of the self-test output, 1 to 6. The default is 1.
  --report-depth is an older name that still works.
- --enforce: Exit 1 when the quality gate fails ([[quality-gates]]).
- --validate: Run the self-tests ([[self-validation]]).
- --results FILE: Write the self-test results as .trx or .xml. --result is an older name that still works.

## Order

--version, when all arguments are valid, prints only the version and skips everything else. Otherwise the tool
prints a banner, then handles the first of --help, --validate, or reading the server.

## Errors

An unknown argument, an option without its value, or a --depth outside 1 to 6 prints `Error: ...` and exits 1
(example: [[#unknown-option]]). Another option of the tool in place of a value counts as missing, so
--server --enforce is an error. --branch together with --pull-request is also an error (example:
[[#branch-and-pull-request]]). These errors are found before --silent and --log take effect, so they are always
printed and never logged. Errors found later, such as a report that cannot be written, follow --silent and --log,
and also exit 1. With --silent and --log, the output goes to the log file only (example: [[#silent-log]]).

The help command is not an option and must be the first argument. --silent and --log do not apply to it, and an
unknown topic exits 2.
