### PathHelpers

#### Verification Approach

`PathHelpers` is verified by unit tests in
`test/DemaConsulting.SonarMark.Tests/Utilities/PathHelpersTests.cs`. Each test calls
`PathHelpers.CreateParentDirectory` with a path below a temporary directory created per test and
asserts on the folders created or the exception raised. The temporary directory is removed by
`Dispose`.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests in `PathHelpersTests` pass with zero failures.
- Every missing folder of the path is created; an existing folder and its content are unchanged.
- A bare file name needs no folder and raises no exception.
- A blank path raises `ArgumentException`; a folder blocked by a file raises `IOException`.

#### Test Scenarios

**MissingFoldersCreatesFolders**: A path below two missing folders creates both folders and not the
file itself.
This scenario is tested by `PathHelpers_CreateParentDirectory_MissingFolders_CreatesFolders`.

**ExistingFolderLeavesFolderUnchanged**: A path in an existing folder leaves the folder and the file
it holds unchanged.
This scenario is tested by `PathHelpers_CreateParentDirectory_ExistingFolder_LeavesFolderUnchanged`.

**BareFileNameDoesNotThrow**: A bare file name refers to the current folder and raises no exception.
This scenario is tested by `PathHelpers_CreateParentDirectory_BareFileName_DoesNotThrow`.

**BlankPathThrowsArgumentException**: An empty or blank path raises `ArgumentException`.
This scenario is tested by `PathHelpers_CreateParentDirectory_BlankPath_ThrowsArgumentException`.

**FolderBlockedByFileThrowsIOException**: A path whose folder is an existing file raises an
`IOException`, which the callers report as an error.
This scenario is tested by `PathHelpers_CreateParentDirectory_FolderBlockedByFile_ThrowsIOException`.
