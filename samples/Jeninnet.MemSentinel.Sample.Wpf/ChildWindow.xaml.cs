//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.Wpf;

/// <summary>
/// Child window that demonstrates leaking vs fixed event subscription.
/// </summary>
public partial class ChildWindow : Window {
    private readonly NotificationHub _hub;
    private readonly bool _fixedMode;
    private readonly byte[] _buffer = new byte[256 * 1024];

    public ChildWindow(NotificationHub hub, bool fixedMode) {
        InitializeComponent();
        _hub = hub;
        _fixedMode = fixedMode;
        ModeText.Text = fixedMode ? "Mode: fixed (unsubscribes on Closed)" : "Mode: leak (missing unsubscribe)";
        _hub.Changed += OnChanged;
        Closed += OnClosed;
    }

    private void OnChanged(object? sender, string message) {
        MessageText.Text = message;
        _buffer[0] = 1;
    }

    private void OnClosed(object? sender, EventArgs e) {
        Closed -= OnClosed;
        if(_fixedMode) {
            _hub.Changed -= OnChanged; // fixed pattern
        }
        // leaking pattern: handler remains attached to singleton hub
    }
}
