### PathHelpers

![Utilities Structure](UtilitiesView.svg)

#### Purpose

`PathHelpers` creates the folder that will hold an output file, so writing into a folder that does
not exist yet works the way users expect instead of failing.

#### Data Model

N/A - `PathHelpers` is a static class with no fields.

#### Key Methods

**CreateParentDirectory**: Creates the folder of an output file when it does not exist.

- *Parameters*: `string filePath` — path of the output file, absolute or relative to the current
  folder; must not be null, empty, or blank.
- *Returns*: `void`.
- *Preconditions*: None beyond a valid path.
- *Postconditions*: The folder of `filePath` exists. A bare file name refers to the current folder,
  which already exists.

Resolves `filePath` with `Path.GetFullPath`, takes the folder with `Path.GetDirectoryName`, and
calls `Directory.CreateDirectory`, which creates every missing folder and leaves an existing one as
it is. A root path has no folder, so nothing is created.

#### Error Handling

`ArgumentException.ThrowIfNullOrWhiteSpace` rejects a null, empty, or blank path. An invalid path
raises `ArgumentException`, and a folder that cannot be created (for example because a file has its
name) raises `IOException` or `UnauthorizedAccessException`. The helper does not catch them: each
caller reports them through its own error path.

#### Dependencies

N/A - uses only the .NET base class library.

#### Callers

- **Context.OpenLogFile** — before the log file is opened.
- **Validation.WriteResultsFile** — before the results file is written.
- **Program.ProcessSonarAnalysis** — before the report file is written.
