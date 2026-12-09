# Jeninnet.MemSentinel.Maui

MAUI page and BindingContext lifecycle tracking for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Maui
```

## Usage

```csharp
using Jeninnet.MemSentinel.Maui;

var tracker = new PageLifecycleTracker(sentinel, sink);
var registration = tracker.TrackPage(page); // watches the page, hooks Unloaded
// later, or automatically on page.Unloaded:
if(!registration.Verify()) {
    // the BindingContext/view model was still reachable after unload
}
```

- `PageLifecycleTracker` — registers a page with the engine through a weak reference and captures its BindingContext weakly.
- `PageLifecycleRegistration` — `Verify()` forces full collections once the page is gone, returns whether the view model was released, and publishes one alert if it leaked.
- `MauiPageExtensions.TrackPage(...)` — the MAUI glue: passes the page and its BindingContext.

The tracker logic is framework-neutral (`Track(object page, object? bindingContext, string? pageName)`), so
it is fully unit-testable without a device. Call `Verify()` after the page has been released: while the
page is alive it owns its BindingContext, so verification reports no verdict instead of a false leak.

## Supported frameworks

`net11.0` (MAUI 11 platform-neutral controls asset). Platform heads (Windows, Android, iOS, MacCatalyst)
and on-device runs are explicitly out of scope for CI: the tracker only observes page/view-model release,
which needs no device, and the platform-neutral assembly is enough for that. See the package ADR.

## License

MIT.
