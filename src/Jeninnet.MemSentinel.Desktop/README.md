# Jeninnet.MemSentinel.Desktop

WPF/WinForms desktop lifecycle and handle tracking for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Desktop
```

## Features

- `WpfWindowLifecycleTracker` — observes WPF window close and verifies DataContext/view-model release.
- `WinFormsLifecycleTracker` — observes WinForms form close/dispose and verifies view-model release.
- `GdiUserHandleMonitor` — reports GDI/USER handle growth.

## Notes

- Windows-only (`net8.0-windows`, `net10.0-windows`, `net11.0-windows`).
- Desktop dependencies are isolated to this package.
- `Track(...)` returns a `LifecycleRegistration`: the engine watches the window/form weakly, and
  `Verify()` checks the view model only after the owner itself is released (verifying while the
  window/form is alive would always look like a leak). Call it from a teardown path or a test.
- Pre-1.0: the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## License

MIT.
