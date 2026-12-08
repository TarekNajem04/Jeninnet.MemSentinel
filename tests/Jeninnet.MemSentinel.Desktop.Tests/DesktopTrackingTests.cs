//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Windows;

namespace Jeninnet.MemSentinel.Desktop.Tests;

/// <summary>
/// Tests for desktop lifecycle and handle tracking.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class DesktopTrackingTests {
    private static object? s_winFormsRootedViewModel;
    private static object? s_wpfRootedViewModel;

    /// <summary>
    /// The form tracker gives no verdict while the form still owns the view model.
    /// </summary>
    [TestMethod]
    public void WinFormsTrackerIsSilentWhileOwnerAlive() {
        var sink = new CapturingSink();
        var tracker = new WinFormsLifecycleTracker(new NoopSentinel(), sink);
        var viewModel = new ViewModel();
        using var form = new Form();

        var registration = tracker.Track(form, viewModel);

        registration.Verify().Should().BeTrue();
        registration.HasLeaked.Should().BeFalse();
        sink.Alerts.Count.Should().Be(0);
        GC.KeepAlive(viewModel);
    }

    /// <summary>
    /// A view model still rooted after the form was released is reported exactly once.
    /// </summary>
    [TestMethod]
    public void WinFormsTrackerReportsLeakAfterOwnerReleased() {
        var sink = new CapturingSink();
        var tracker = new WinFormsLifecycleTracker(new NoopSentinel(), sink);

        var registration = TrackDisposedFormWithRootedViewModel(tracker);

        registration.Verify().Should().BeFalse();
        registration.Verify().Should().BeFalse();
        registration.HasLeaked.Should().BeTrue();
        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Description.Should().Contain("view model was not released");
        var rooted = s_winFormsRootedViewModel;
        s_winFormsRootedViewModel = null;
        GC.KeepAlive(rooted);
    }

    /// <summary>
    /// The form tracker stays silent when both the form and the view model are released.
    /// </summary>
    [TestMethod]
    public void WinFormsTrackerAllowsFixWhenViewModelReleased() {
        var sink = new CapturingSink();
        var tracker = new WinFormsLifecycleTracker(new NoopSentinel(), sink);

        var registration = TrackDisposedFormWithTransientViewModel(tracker);

        registration.Verify().Should().BeTrue();
        sink.Alerts.Count.Should().Be(0);
    }

    /// <summary>
    /// The window tracker gives no verdict while the window still owns the DataContext.
    /// </summary>
    [TestMethod]
    public void WpfTrackerIsSilentWhileOwnerAlive() => RunSta(() => {
        var sink = new CapturingSink();
        var tracker = new WpfWindowLifecycleTracker(new NoopSentinel(), sink);
        var viewModel = new ViewModel();
        var window = new Window { DataContext = viewModel };

        var registration = tracker.Track(window);

        registration.Verify().Should().BeTrue();
        sink.Alerts.Count.Should().Be(0);
        GC.KeepAlive(window);
        GC.KeepAlive(viewModel);
    });

    /// <summary>
    /// A DataContext still rooted after the window was released is reported.
    /// </summary>
    [TestMethod]
    public void WpfTrackerReportsLeakAfterOwnerReleased() => RunSta(() => {
        var sink = new CapturingSink();
        var tracker = new WpfWindowLifecycleTracker(new NoopSentinel(), sink);

        var registration = TrackWindowWithRootedDataContext(tracker);

        registration.Verify().Should().BeFalse();
        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Description.Should().Contain("WPF window");
        var rooted = s_wpfRootedViewModel;
        s_wpfRootedViewModel = null;
        GC.KeepAlive(rooted);
    });

    /// <summary>
    /// GDI/USER handle monitor reports growth.
    /// </summary>
    [TestMethod]
    public void GdiUserHandleMonitorReportsGrowth() {
        var sink = new CapturingSink();
        var monitor = new GdiUserHandleMonitor(sink);
        var gdi = GdiUserHandleMonitor.GetGdiHandleCount();
        var user = GdiUserHandleMonitor.GetUserHandleCount();

        (gdi >= 0).Should().BeTrue();
        (user >= 0).Should().BeTrue();

        monitor.CheckGrowth(baselineGdi: gdi - 100, baselineUser: user - 100, threshold: 50);

        sink.Alerts.Count.Should().Be(2);
        sink.Alerts.Any(static a => a.TargetName == "GDI handles").Should().BeTrue();
        sink.Alerts.Any(static a => a.TargetName == "USER handles").Should().BeTrue();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifecycleRegistration TrackDisposedFormWithRootedViewModel(WinFormsLifecycleTracker tracker) {
        var form = new Form();
        var viewModel = new ViewModel();
        s_winFormsRootedViewModel = viewModel;
        var registration = tracker.Track(form, viewModel);
        form.Dispose();
        return registration;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifecycleRegistration TrackDisposedFormWithTransientViewModel(WinFormsLifecycleTracker tracker) {
        var form = new Form();
        var registration = tracker.Track(form, new ViewModel());
        form.Dispose();
        return registration;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifecycleRegistration TrackWindowWithRootedDataContext(WpfWindowLifecycleTracker tracker) {
        var window = new Window { DataContext = new ViewModel() };
        s_wpfRootedViewModel = window.DataContext;
        return tracker.Track(window);
    }

    /// <summary>
    /// Runs WPF work on a dedicated STA thread and rethrows its failure on the test thread.
    /// </summary>
    /// <param name="action">The WPF work.</param>
    private static void RunSta(Action action) {
        Exception? failure = null;
        var thread = new Thread(() => {
            try {
                action();
            }
#pragma warning disable CA1031 // The STA thread must forward any failure to the test thread.
            catch(Exception ex) {
                failure = ex;
            }
#pragma warning restore CA1031
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(failure is not null) {
            throw new InvalidOperationException("WPF test failed on the STA thread.", failure);
        }
    }

    private sealed class ViewModel {
        public override string ToString() => nameof(ViewModel);
    }

    private sealed class CapturingSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }

    private sealed class NoopSentinel : IMemSentinel {
        public void Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null) { }
    }
}
