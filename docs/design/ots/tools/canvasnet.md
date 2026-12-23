## CanvasNet

This document describes the integration and usage design for the `CanvasNet` OTS software item.

### Purpose

CanvasNet (`DemaConsulting.CanvasNet.Tool`) is chosen to draw the README banner at authoring time: it renders
the SVG source of the banner (`docs/images/hero.svg`) to the PNG image that the README shows
(`docs/images/hero.png`), and compares a fresh drawing with the committed PNG. The documents of the
repository are compiled by PrintMark, which draws their diagrams itself, so the CanvasNet command-line tool is
not a part of the document pipeline.

### Features Used

- **Rendering**: `docs/images/render-hero.ps1` renders `docs/images/hero.svg` to PNG (`canvasnet render`).
- **Image comparison**: `docs/images/render-hero.ps1 -Check` compares the committed PNG with a fresh drawing
  against difference thresholds (`canvasnet compare`).
- **Self-validation**: runs its built-in test suite and writes the results (`--validate --results`).

### Integration Pattern

CanvasNet is installed as a `dotnet` tool via the `dotnet-tools.json` manifest. `docs/images/render-hero.ps1`
runs `dotnet canvasnet render` to draw the banner, and with `-Check` runs `dotnet canvasnet compare` to check
that the committed banner is current. Two project scripts call it:

- `lint.ps1` runs the check, which fails when the committed `hero.png` is missing or differs from a fresh
  drawing of `hero.svg`.
- `fix.ps1` runs the check and, when it fails, redraws `hero.png` from `hero.svg`. Running the check first
  keeps a drawing that differs only within the tolerance (for example on another operating system) from
  rewriting the committed PNG.

Tool qualification evidence is produced in the CI build-docs job by
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`. Each invocation is a single
process call with no persistent state.
