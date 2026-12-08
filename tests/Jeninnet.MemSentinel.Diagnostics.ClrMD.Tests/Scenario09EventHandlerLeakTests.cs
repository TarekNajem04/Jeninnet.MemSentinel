//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Scenario 09: unsubscribed event handler leak.
/// </summary>
[TestClass]
public sealed class Scenario09EventHandlerLeakTests {
    /// <summary>
    /// Short-lived listener subscribed to long-lived publisher is retained and classified as event handler leak.
    /// </summary>
    [TestMethod]
    public void UnsubscribedEventHandlerIsReported() {
        var publisher = new Publisher();
        WeakReference<Listener>? weakListener = null;

        Subscribe(publisher, wr => weakListener = wr);

#pragma warning disable S1215 // GC required to prove listener is retained only by publisher event.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        (weakListener is not null).Should().BeTrue();
        weakListener!.TryGetTarget(out _).Should().BeTrue();

        var path = new RetentionPath([
            new RetentionPathSegment(1, "EventHandler field: " + typeof(Publisher).FullName + "." + nameof(Publisher.Changed)),
            new RetentionPathSegment(2, "System.MulticastDelegate"),
            new RetentionPathSegment(3, typeof(Listener).FullName ?? nameof(Listener)),
        ]);

        var classification = new EventHandlerLeakClassifier().Classify(path);

        (classification is not null).Should().BeTrue();
        classification!.Category.Should().Be(LeakCategory.EventSubscription);
        path.Render().Should().Contain(nameof(Publisher.Changed));
        path.Render().Should().Contain(typeof(Publisher).FullName!);
        path.Render().Should().Contain("MulticastDelegate");
        path.Render().Should().Contain("EventHandler");

        GC.KeepAlive(publisher);
    }

    /// <summary>
    /// Correctly unsubscribed listener is collectible and no event-handler leak is reported.
    /// </summary>
    [TestMethod]
    public void UnsubscribedControlCaseDoesNotReport() {
        var publisher = new Publisher();
        var weakListener = SubscribeAndUnsubscribe(publisher);

#pragma warning disable S1215 // GC required for control case.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        weakListener.TryGetTarget(out _).Should().BeFalse();

        var cleanPath = new RetentionPath([
            new RetentionPathSegment(1, "Local Variable"),
            new RetentionPathSegment(2, "MyApp.Listener"),
        ]);
        var classification = new EventHandlerLeakClassifier().Classify(cleanPath);
        classification.Should().BeNull();

        GC.KeepAlive(publisher);
    }

    private static void Subscribe(Publisher publisher, Action<WeakReference<Listener>> capture) {
        var listener = new Listener();
        publisher.Changed += listener.OnChanged;
        capture(new WeakReference<Listener>(listener));
    }

    private static WeakReference<Listener> SubscribeAndUnsubscribe(Publisher publisher) {
        var listener = new Listener();
        publisher.Changed += listener.OnChanged;
        publisher.Changed -= listener.OnChanged;
        return new WeakReference<Listener>(listener);
    }

    private sealed class Publisher {
        public event EventHandler? Changed;

    }

    private sealed class Listener {
        private readonly byte[] _buffer = new byte[1024];

        public void OnChanged(object? sender, EventArgs e) => GC.KeepAlive(_buffer);
    }
}
