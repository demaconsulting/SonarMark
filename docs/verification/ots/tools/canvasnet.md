## CanvasNet Verification

This document provides the verification evidence for the `CanvasNet` OTS software item.

### Required Functionality

Every document definition runs `docs/filters/canvasnet.lua`, which starts `canvasnet pandoc-filter` to
draw diagram blocks into the HTML that WeasyPrint turns into PDF. A broken filter would break or
silently degrade every release document.

`docs/images/render-hero.ps1` draws the README hero image with `canvasnet render` and checks the
committed PNG against a fresh drawing with `canvasnet compare`.

### Verification Approach

CanvasNet is verified by its self-validation. The CI build-docs job runs
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx` before the first document is
compiled, which exercises the built-in test suite and records the results for ReqStream. Every Pandoc step of
the job then runs the CanvasNet filter, and FileAssert checks each generated document.

### Test Scenarios

#### CanvasNetTool_PandocFilter

**Scenario**: Self-validation runs `canvasnet pandoc-filter` on a Pandoc document with a diagram block.

**Expected**: The filter replaces the block with the drawn image and exits 0.

**Requirement coverage**: `SonarMark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderMermaid

**Scenario**: Self-validation renders a Mermaid diagram.

**Expected**: A non-empty image is written and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderSvg

**Scenario**: Self-validation renders a drawing to SVG.

**Expected**: A well-formed SVG file is written and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderPng

**Scenario**: Self-validation renders an SVG drawing to PNG.

**Expected**: A PNG file of the requested size is written and the tool exits 0.

**Requirement coverage**: `SonarMark-OTS-CanvasNet-Render`.

#### CanvasNetTool_Compare

**Scenario**: Self-validation compares two images against difference thresholds.

**Expected**: Identical images pass and differing images are reported with a non-zero exit code.

**Requirement coverage**: `SonarMark-OTS-CanvasNet-Render`.
