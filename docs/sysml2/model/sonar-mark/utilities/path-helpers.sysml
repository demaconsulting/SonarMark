package SonarMark_PathHelpers {
    private import SoftwareItemMetadata::*;

    part def PathHelpers {
        doc /* Creates the missing folder of an output file before it is written. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.SonarMark/Utilities/PathHelpers.cs");
            testFiles = ("test/DemaConsulting.SonarMark.Tests/Utilities/PathHelpersTests.cs");
            designFiles = ("docs/design/sonar-mark/utilities/path-helpers.md");
            verificationFiles = ("docs/verification/sonar-mark/utilities/path-helpers.md");
            requirementFiles = ("docs/reqstream/sonar-mark/utilities/path-helpers.yaml");
        }
    }
}
