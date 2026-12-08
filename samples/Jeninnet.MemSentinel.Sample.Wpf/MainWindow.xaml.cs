//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.Wpf;

/// <summary>
/// Main window showing leaking/fixed event subscription pattern.
/// </summary>
public partial class MainWindow : Window {
    private readonly NotificationHub _hub = new();

    public MainWindow() => InitializeComponent();

    private void OnOpenChildClick(object sender, RoutedEventArgs e) {
        var fixedMode = FixedModeCheckBox.IsChecked == true;
        var child = new ChildWindow(_hub, fixedMode);
        child.Show();
        StatusText.Text = fixedMode
            ? "Status: opened child in fixed mode (will unsubscribe on close)."
            : "Status: opened child in leaking mode (event handler remains attached).";
    }
}
