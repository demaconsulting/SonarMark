// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.SonarMark.Utilities;
using Xunit;

namespace DemaConsulting.SonarMark.Tests.Utilities;

/// <summary>
///     Unit tests for the PathHelpers class.
/// </summary>
public sealed class PathHelpersTests : IDisposable
{
    private readonly string _testDirectory;

    /// <summary>
    ///     Initialize test by creating a temporary test directory.
    /// </summary>
    public PathHelpersTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), $"sonarmark_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(_testDirectory);
    }

    /// <summary>
    ///     Clean up test by deleting the temporary test directory.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     Test that CreateParentDirectory creates every missing folder of an output file.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_MissingFolders_CreatesFolders()
    {
        // Arrange - an output file below two folders that do not exist
        var folder = Path.Combine(_testDirectory, "a", "b");
        var filePath = Path.Combine(folder, "output.md");

        // Act - create the folder of the file
        PathHelpers.CreateParentDirectory(filePath);

        // Assert - the folders exist and the file was not created
        Assert.True(Directory.Exists(folder));
        Assert.False(File.Exists(filePath));
    }

    /// <summary>
    ///     Test that CreateParentDirectory leaves an existing folder as it is.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_ExistingFolder_LeavesFolderUnchanged()
    {
        // Arrange - an output file in an existing folder that already holds a file
        var existingFile = Path.Combine(_testDirectory, "keep.txt");
        File.WriteAllText(existingFile, "keep");

        // Act - create the folder of a new file in the same folder
        PathHelpers.CreateParentDirectory(Path.Combine(_testDirectory, "output.md"));

        // Assert - the folder and its content are unchanged
        Assert.Equal("keep", File.ReadAllText(existingFile));
    }

    /// <summary>
    ///     Test that CreateParentDirectory accepts a bare file name, whose folder is the current folder.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_BareFileName_DoesNotThrow()
    {
        // Arrange - a file name with no folder part
        const string filePath = "output.md";

        // Act - create the folder of the file
        var exception = Record.Exception(() => PathHelpers.CreateParentDirectory(filePath));

        // Assert - nothing to create and no failure
        Assert.Null(exception);
    }

    /// <summary>
    ///     Test that CreateParentDirectory rejects an empty or blank path.
    /// </summary>
    /// <param name="filePath">The empty or blank path.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void PathHelpers_CreateParentDirectory_BlankPath_ThrowsArgumentException(string filePath)
    {
        // Arrange - the blank path is supplied by the theory data

        // Act - create the folder of a blank path
        var exception = Record.Exception(() => PathHelpers.CreateParentDirectory(filePath));

        // Assert - the path is rejected as an argument error
        Assert.IsType<ArgumentException>(exception);
    }

    /// <summary>
    ///     Test that CreateParentDirectory reports an IOException when a file has the name of the folder.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_FolderBlockedByFile_ThrowsIOException()
    {
        // Arrange - a file that stands where the folder of the output file must be
        var blockingFile = Path.Combine(_testDirectory, "blocking.txt");
        File.WriteAllText(blockingFile, "not a folder");

        // Act - create the folder of a file below the blocking file
        var exception = Record.Exception(() =>
            PathHelpers.CreateParentDirectory(Path.Combine(blockingFile, "output.md")));

        // Assert - the folder cannot be created
        Assert.IsAssignableFrom<IOException>(exception);
    }
}
