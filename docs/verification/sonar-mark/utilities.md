## Utilities

### Verification Approach

The Utilities subsystem is verified by the subsystem test in
`test/DemaConsulting.SonarMark.Tests/Utilities/UtilitiesSubsystemTests.cs`. The test prepares the
folder of an output file below a temporary directory the way every output writer does, writes the
file, and asserts on the file content. The temporary directory is removed by `Dispose`.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All tests in `UtilitiesSubsystemTests` pass with zero failures.
- An output file can be written after the subsystem creates its missing folders.

### Test Scenarios

**CreateParentDirectoryThenWriteFile**: `PathHelpers.CreateParentDirectory` creates the missing
`artifacts/logs` folders of an output file, and the file can then be written and read back.
This scenario is tested by `Utilities_CreateParentDirectory_ThenWriteFile_WritesFileInNewFolder`.
