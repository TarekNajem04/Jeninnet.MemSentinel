# WPF sample

Minimal WPF sample using `Jeninnet.MemSentinel.Desktop`: a child window that subscribes to a
long-lived hub and closes without unsubscribing versus one that detaches on `Closed`.

| Item | Value |
|---|---|
| App model | WPF desktop |
| Package | `Jeninnet.MemSentinel.Desktop` (+ `Jeninnet.MemSentinel.Core`) |
| Leak pattern | Closed child window stays reachable through a hub event handler |
| Fixed pattern | Child window unsubscribes on `Closed` |
| Framework | `net10.0-windows` (Windows only) |

## What it shows

- **Leaking pattern**: every closed child window remains alive via the hub.
- **Fixed pattern**: the hub releases the handler when the window closes.

## Run

```powershell
dotnet run --project samples/Jeninnet.MemSentinel.Sample.Wpf
```

Click **Open child window** in both modes, close the child windows, and repeat several times.

## What to expect

- Leaky mode: the hub's handler count keeps growing after windows close.
- Fixed mode: the count returns to its baseline.
- Real apps use `WpfWindowLifecycleTracker`/`WinFormsLifecycleTracker` together with the
  `LifecycleRegistration.Verify()` verdict after a window/form is released to check view-model release.

## Related

- [Samples overview](../../docs/samples.md)
- [Scenarios](../../docs/scenarios.md)
