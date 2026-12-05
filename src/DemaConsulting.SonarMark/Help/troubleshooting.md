---
title: Errors and exit codes
summary: What the exit codes mean, and how to fix the common error messages.
aliases:
  - errors
  - exit-codes
tags:
  - troubleshooting
order: 7
see-also:
  - command-line
  - sonar-server
  - quality-gates
examples:
  - name: no-server
    kind: command
    language: shell
    description: A run without a server. Exits 1.
    content: '{{tool}} --project-key my-project'
    exit: 1
    expect: 'Error: --server parameter is required'
  - name: no-scheme
    kind: command
    language: shell
    description: A server address without https://, found before any request. Exits 1.
    content: '{{tool}} --server sonar.example.com --project-key my-project'
    exit: 1
    expect: 'Failed to get quality results'
  - name: bad-log
    kind: command
    language: shell
    description: A log file path that names a folder. Exits 1.
    content: '{{tool}} --silent --log . --version'
    exit: 1
    expect: 'Failed to open log file'
  - name: unknown-topic
    kind: command
    language: shell
    description: A help topic that does not exist. Exits 2.
    content: '{{tool}} help no-such-topic'
    exit: 2
    expect: "Unknown help card 'no-such-topic'"
---
Read the exit code first, then find the message you see below and apply the fix after it.

- 0: Success, also for a failed quality gate without --enforce.
- 1: An error, a failed self-test, or a failed gate with --enforce.
- 2: A wrong help argument or an unknown help topic.

## Messages

- `--server parameter is required`, `--project-key parameter is required`: Add the option ([[sonar-server]]).
- `HTTP 401 error from server`: The token is missing or wrong.
- `HTTP 403 error from server`, `HTTP 404 error from server`: Usually the token is missing or its user cannot see
  the project, or the project key, branch, or pull request is wrong.
- `An invalid request URI was provided`: Add https:// to --server (example: [[#no-scheme]]).
- `Invalid ... response: missing ...`, `Invalid response: missing ...`: The address is usually not that of a
  SonarQube or SonarCloud server.
- `Quality gate failed`: --enforce found the gate status ERROR ([[quality-gates]]).
- `Failed to write report`: A file stands where the folder of --report must be, or the file is locked. A missing
  folder is created.
- `Failed to open log file`: The --log path names a folder, a file stands where its folder must be, or the file is
  locked (example: [[#bad-log]]).
- `Unsupported argument`: A misspelled option, a stray value, or a help command that is not the first argument
  ([[command-line]]).
- `requires a ... argument`: The option before it needs a value.
- `requires a depth between 1 and 6`: --depth takes a whole number from 1 to 6.
- `--pull-request requires a non-empty pull request key`: The key is empty or blank, often an unset CI variable.
- `--branch and --pull-request cannot be used together`: Give only one of them ([[sonar-server]]).
- `Unknown help card`: The topic does not exist. The message lists the topics (example: [[#unknown-topic]]).

## Server failures

When the server cannot be reached, or answers with something that is not JSON, the tool prints `Error: ...` and
exits 1. Check the address, the network, and any proxy. Like an argument error, this message is always printed and
never logged.

## Silent runs and the log file

Errors are printed to standard error and set the exit code. Errors found during a run, such as a failed request,
are hidden by --silent and kept in the --log file. Errors in the arguments, and a log file that cannot be opened,
are found before the run starts: they are always printed and never reach the log file.

Any other failure prints `Unexpected error: ...` followed by a stack trace, and exits with a code other than 0, 1,
or 2.
