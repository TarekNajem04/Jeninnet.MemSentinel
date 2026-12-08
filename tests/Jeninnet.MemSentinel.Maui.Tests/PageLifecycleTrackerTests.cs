//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Maui.Tests;

/// <summary>
/// Tests for MAUI page lifecycle tracking: page registration and BindingContext release verification.
/// </summary>
/// <remarks>
/// MAUI controls are plain .NET objects on the platform-neutral net11.0 asset, so pages are
/// constructed directly; no device, handler, or MAUI application host is needed.
/// </remarks>
[TestClass]
public sealed class PageLifecycleTrackerTests {
    /// <summary>
    /// Tracking a page registers it with the engine using its runtime type name.
    /// </summary>
    [TestMethod]
    public void TrackPageWatchesPageByName() {
        var sentinel = new RecordingSentinel();
        var tracker = new PageLifecycleTracker(sentinel, new RecordingSink());
        var page = new ContentPage();

        var registration = tracker.TrackPage(page);

        sentinel.Watched.Count.Should().Be(1);
        sentinel.Watched[0].Target.TryGetTarget(out var watched).Should().BeTrue();
        (ReferenceEquals(watched, page)).Should().BeTrue();
        sentinel.Watched[0].Tag.Should().Be("ContentPage");
        registration.PageName.Should().Be("ContentPage");
    }

    /// <summary>
    /// An explicit page name overrides the runtime type name.
    /// </summary>
    [TestMethod]
    public void ExplicitPageNameOverridesTypeName() {
        var sentinel = new RecordingSentinel();
        var tracker = new PageLifecycleTracker(sentinel, new RecordingSink());

        var registration = tracker.Track(new object(), null, "OrdersPage");

        registration.PageName.Should().Be("OrdersPage");
        sentinel.Watched[0].Tag.Should().Be("OrdersPage");
    }

    /// <summary>
    /// The BindingContext type is captured for the alert, and a null context verifies as released.
    /// </summary>
    [TestMethod]
    public void NullBindingContextVerifiesReleased() {
        var sink = new RecordingSink();
        var tracker = new PageLifecycleTracker(new RecordingSentinel(), sink);
        var page = new ContentPage();

        var registration = tracker.TrackPage(page);

        registration.BindingContextTypeName.Should().BeNull();
        registration.Verify().Should().BeTrue();
        sink.Alerts.Count.Should().Be(0);
    }

    /// <summary>
    /// A view model with no remaining root is collected: the registration is not a leak source.
    /// </summary>
    [TestMethod]
    public void VerifyReportsReleaseWhenBindingContextIsCollected() {
        var sink = new RecordingSink();
        var tracker = new PageLifecycleTracker(new RecordingSentinel(), sink);

        var registration = TrackTransientViewModel(tracker);

        registration.BindingContextTypeName.Should().Be("ViewModel");
        registration.Verify().Should().BeTrue();
        registration.HasLeaked.Should().BeFalse();
        sink.Alerts.Count.Should().Be(0);
    }

    /// <summary>
    /// A retained view model fails verification and publishes exactly one alert once the page is gone.
    /// </summary>
    [TestMethod]
    public void VerifyAlertsOnceWhenBindingContextIsRetained() {
        var sink = new RecordingSink();
        var tracker = new PageLifecycleTracker(new RecordingSentinel(), sink);
        var registration = TrackViewModelRootedElsewhere(tracker);

        registration.Verify().Should().BeFalse();
        registration.Verify().Should().BeFalse();

        registration.HasLeaked.Should().BeTrue();
        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].TargetName.Should().Be("ViewModel");
        sink.Alerts[0].Category.Should().Be(LeakCategory.ObjectSurvival);
        sink.Alerts[0].Description.Should().Contain("ContentPage");
        var retained = s_retainedViewModel;
        s_retainedViewModel = null;
        GC.KeepAlive(retained);
    }

    /// <summary>
    /// While the page itself is alive it owns the BindingContext, so verification gives no verdict.
    /// </summary>
    [TestMethod]
    public void VerifyIsInconclusiveWhilePageIsAlive() {
        var sink = new RecordingSink();
        var tracker = new PageLifecycleTracker(new RecordingSentinel(), sink);
        var page = new ContentPage { BindingContext = new ViewModel() };
        var registration = tracker.TrackPage(page);

        registration.Verify().Should().BeTrue();
        sink.Alerts.Count.Should().Be(0);
        GC.KeepAlive(page);
    }

    /// <summary>
    /// A null page is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void TrackRejectsNullPage() {
        var tracker = new PageLifecycleTracker(new RecordingSentinel(), new RecordingSink());
        var caught = Catch<ArgumentNullException>(() => tracker.Track(null!, null));
        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("page");
    }

    /// <summary>
    /// The tracker rejects null dependencies.
    /// </summary>
    [TestMethod]
    public void TrackerRejectsNullDependencies() {
        PageLifecycleTracker? missingSentinel = null;
        PageLifecycleTracker? missingSink = null;
        Catch<ArgumentNullException>(() => missingSentinel = new PageLifecycleTracker(null!, new RecordingSink())).Should().NotBeNull();
        Catch<ArgumentNullException>(() => missingSink = new PageLifecycleTracker(new RecordingSentinel(), null!)).Should().NotBeNull();
        missingSentinel.Should().BeNull();
        missingSink.Should().BeNull();
    }

    /// <summary>
    /// The MAUI extension rejects null arguments.
    /// </summary>
    [TestMethod]
    public void TrackPageRejectsNulls() {
        var tracker = new PageLifecycleTracker(new RecordingSentinel(), new RecordingSink());
        var pageCaught = Catch<ArgumentNullException>(() => tracker.TrackPage(null!));
        pageCaught.Should().NotBeNull();
        pageCaught!.ParamName.Should().Be("page");
        Catch<ArgumentNullException>(() => MauiPageExtensions.TrackPage(null!, new ContentPage())).Should().NotBeNull();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static PageLifecycleRegistration TrackTransientViewModel(PageLifecycleTracker tracker) {
        var page = new ContentPage { BindingContext = new ViewModel() };
        return tracker.TrackPage(page);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static PageLifecycleRegistration TrackViewModelRootedElsewhere(PageLifecycleTracker tracker) {
        var page = new ContentPage { BindingContext = new ViewModel() };
        s_retainedViewModel = page.BindingContext;
        return tracker.TrackPage(page);
    }

    private static object? s_retainedViewModel;

    private static TException? Catch<TException>(Action action)
        where TException : Exception {
        try {
            action();
        }
        catch(TException ex) {
            return ex;
        }

        return null;
    }
}
