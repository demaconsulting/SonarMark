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
///     Subsystem tests for the Utilities subsystem (PathHelpers preparing output folders).
/// </summary>
public sealed class UtilitiesSubsystemTests : IDisposable
{
    private readonly string _testDirectory;

    /// <summary>
    ///     Initialize test by creating a temporary test directory.
    /// </summary>
    public UtilitiesSubsystemTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), $"sonarmark_utilities_{Guid.NewGuid()}");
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
    ///     Test that an output file can be written after the subsystem prepares its missing folder.
    /// </summary>
    [Fact]
    public void Utilities_CreateParentDirectory_ThenWriteFile_WritesFileInNewFolder()
    {
        // Arrange - an output file below folders that do not exist
        var filePath = Path.Combine(_testDirectory, "artifacts", "logs", "output.log");

        // Act - prepare the folder the way every output writer does, then write the file
        PathHelpers.CreateParentDirectory(filePath);
        File.WriteAllText(filePath, "content");

        // Assert - the file was written in the new folder
        Assert.Equal("content", File.ReadAllText(filePath));
    }
}
