# ADR 008 — `Jeninnet.MemSentinel.Maui` package identity and platform scope

- **Status:** Accepted
- **Date:** 2026-12-07
- **Decision owners:** Jeninnet

## Context

MAUI page and ViewModel lifecycle tracking is a new capability. LeakDetectorSuite
proves the demand on MAUI, and the Desktop integration already solved the same shape for
WPF/WinForms: register the UI object weakly, capture the BindingContext weakly, and verify
release after the UI object closes. A new package identity is a public-surface decision and
needs this record.

The practical constraint is the reference assembly. `Microsoft.Maui.Controls` 11 publishes a
**platform-neutral `net11.0` asset** next to its platform heads (`net11.0-windows…`,
`net11.0-android…`, `net11.0-ios…`). The neutral asset contains the full controls object model
(`Page`, `ContentPage`, `VisualElement.Unloaded`, `BindableObject.BindingContext`) and is the
documented unit-testing surface. Platform heads only add handlers and native interop.

## Decision

Create `Jeninnet.MemSentinel.Maui`:

- **Target:** `net11.0` only. MAUI 11 ships its neutral asset for `net11.0`; there is no
  `net8.0`/`net10.0` MAUI 11 reference assembly to compile against, and the repository never
  claims a framework it cannot build (Article 11).
- **Dependencies:** `Jeninnet.MemSentinel.Core` (engine contracts and alert model) and
  `Microsoft.Maui.Controls` 11.0.0 (MIT, pinned centrally in `Directory.Packages.props`).
- **No `UseMaui`, no workload requirement.** The neutral asset is a normal NuGet dependency;
  the MAUI SDK workload is only needed to build platform heads, which this package does not
  contain.
- **Surface:** `PageLifecycleTracker` (registers a page weakly and captures the BindingContext
  weakly), `PageLifecycleRegistration` (`Verify()` forces collections, returns the release
  verdict, and publishes one alert when the view model leaked), and `MauiPageExtensions.TrackPage`
  (the MAUI glue that hooks `Page.Unloaded`).
- **Out of scope, with reasons:** platform heads and device runs. Windows needs the WinUI
  application host; Android/iOS/MacCatalyst need devices or emulators and the mobile workloads.
  None of them can be exercised in this repository's CI matrix, so none is claimed. The tracker
  observes managed release, which the neutral asset models faithfully.

## Alternatives considered

| Alternative | Why not |
|---|---|
| Multi-target with `UseMaui` platform heads and the MAUI workload | CI is Windows/Ubuntu/macOS with a Linux devcontainer; only Windows could build a head, iOS needs macOS, and device runs stay impossible. It would add a large workload to CI for a package that never executes a handler. |
| Put MAUI tracking in the existing Desktop package | Desktop is Windows-only WPF/WinForms; MAUI is cross-platform and has a different lifecycle model. Mixing them would force MAUI dependencies on desktop consumers. |
| No package; document a user-written adapter | the capability would stay a gap; the tracker logic (weak capture + release verdict + alert) is the valuable, testable part. |
| Reference the MAUI platform-head TFM only | Cannot construct a `Page` in a test host without a WinUI application context (verified: COM class-not-registered in `VisualElement`'s static constructor), so the logic would be unverifiable. |

## Consequences

- **Positive:** the tracker is testable without devices: MAUI controls are plain objects on the
  neutral asset, and `tests/Jeninnet.MemSentinel.Maui.Tests` constructs real `ContentPage`
  instances, sets BindingContexts, and proves release and leak verdicts.
- **Positive:** no workload is added to `.devcontainer` or CI; the package builds anywhere.
- **Negative:** `net11.0`-only until MAUI ships neutral assets for older TFMs; the package README
  states this.
- **Negative:** the `Unloaded` hookup itself is compile-verified glue, not runtime-tested (the
  event cannot be raised from outside MAUI); `Verify()` is the tested contract.

## Compliance

- PublicAPI baselines, XML docs, a package README, and DocFX metadata cover the package.
- The MAUI capability is now covered; app-model reach stays partial because Unity is an `ADR-BOUNDARY` (see ADR 009).
- The package joins the central package version list and the validate/publish package lists; no
  publish action happens in this task.
