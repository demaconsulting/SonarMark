## Utilities

![Utilities Structure](UtilitiesView.svg)

### Overview

The Utilities subsystem holds shared helper functions that the other subsystems and `Program`
use. It contains a single unit, `PathHelpers`, which creates the missing folder of an output file
so that every output the tool writes (log file, results file, report) handles a missing folder the
same way.

### Interfaces

**PathHelpers.CreateParentDirectory**: Creates the folder of an output file when it is missing.

- *Type*: In-process .NET internal static method.
- *Role*: Provider — called by `Context` (log file), `Validation` (results file), and `Program`
  (report file) before each write.
- *Contract*: Accepts the path of an output file and creates every missing folder on it; an
  existing folder is left as it is.
- *Constraints*: Throws `ArgumentException` for a blank path, and `IOException` or
  `UnauthorizedAccessException` when the folder cannot be created. Callers report these as errors.

### Design

1. A caller that is about to write an output file passes its path to
   `PathHelpers.CreateParentDirectory`.
2. The helper resolves the full path, takes its folder, and calls `Directory.CreateDirectory`,
   which creates every missing folder and does nothing for an existing one.
3. The caller then writes the file; a failure in either step goes through the caller's existing
   error path.
