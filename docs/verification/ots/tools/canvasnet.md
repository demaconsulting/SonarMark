## CanvasNet Verification

This document provides the verification evidence for the `CanvasNet` OTS software item.

### Required Functionality

DemaConsulting.CanvasNet.Tool renders SVG drawings (such as the README banner) to PNG images and compares
images, which `docs/images/render-hero.ps1` uses to draw the README banner and to check that the committed
banner is current.

### Verification Approach

CanvasNet is verified by its self-validation. The CI build-docs job runs
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`, which exercises the built-in
test suite and records the results for ReqStream. In addition, `lint.ps1` runs
`docs/images/render-hero.ps1 -Check`, which draws `docs/images/hero.svg` with `canvasnet render`, compares the
drawing with the committed `hero.png` with `canvasnet compare` (within a small pixel-difference tolerance), and
fails when the committed PNG is missing or differs. A passing check shows that the renderer and the comparison
work on the real banner and that the committed banner is current.

### Test Scenarios

#### CanvasNetTool_RenderSvg

**Scenario**: Self-validation renders a drawing to SVG.

**Expected**: A well-formed SVG file is written and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-CanvasNet`.

#### CanvasNetTool_RenderPng

**Scenario**: Self-validation renders an SVG drawing to PNG.

**Expected**: A PNG file of the requested size is written and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-CanvasNet`.

#### CanvasNetTool_Compare

**Scenario**: Self-validation compares two images against difference thresholds.

**Expected**: Identical images pass and differing images are reported with a non-zero exit code.

**Requirement coverage**: `SonarMark-OTS-CanvasNet`.
