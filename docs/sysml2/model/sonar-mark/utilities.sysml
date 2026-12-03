package SonarMark_UtilitiesSubsystem {
    private import SoftwareItemMetadata::*;
    public import SonarMark_PathHelpers::*;

    part def UtilitiesSubsystem {
        doc /* Shared helper functions used by the other subsystems and Program. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.SonarMark.Tests/Utilities/UtilitiesSubsystemTests.cs");
            designFiles = ("docs/design/sonar-mark/utilities.md");
            verificationFiles = ("docs/verification/sonar-mark/utilities.md");
            requirementFiles = ("docs/reqstream/sonar-mark/utilities/utilities.yaml");
        }

        part pathHelpers : PathHelpers;
    }
}
