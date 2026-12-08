//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="EventSubscriptionAnalyzer"/> (MEM001).
/// </summary>
[TestClass]
public sealed class EventSubscriptionAnalyzerTests {
    /// <summary>
    /// Reports when a class subscribes to an instance event but does not implement IDisposable.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenNoDisposableAndInstanceEventSubscribed() {
        const string test = """
            using System;

            public class Publisher {
                public event EventHandler? Changed;
            }

            public class Subscriber {
                public Subscriber(Publisher publisher) {
                    publisher.Changed += {|#0:OnChanged|};
                }

                private void OnChanged(object? sender, EventArgs e) {
                }
            }
            """;

        var expected = VerifyEventSubscriptionAnalyzer.Diagnostic(DiagnosticDescriptors.EventSubscriptionMayLeak)
            .WithLocation(0)
            .WithArguments("Changed");
        await VerifyEventSubscriptionAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Reports when a disposable class subscribes but does not unsubscribe in Dispose.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenDisposableMissingUnsubscribeInDispose() {
        const string test = """
            using System;

            public class Publisher {
                public event EventHandler? Changed;
            }

            public class Subscriber : IDisposable {
                private readonly Publisher _publisher;

                public Subscriber(Publisher publisher) {
                    _publisher = publisher;
                    _publisher.Changed += {|#0:OnChanged|};
                }

                private void OnChanged(object? sender, EventArgs e) {
                }

                public void Dispose() {
                }
            }
            """;

        var expected = VerifyEventSubscriptionAnalyzer.Diagnostic(DiagnosticDescriptors.EventSubscriptionMayLeak)
            .WithLocation(0)
            .WithArguments("Changed");
        await VerifyEventSubscriptionAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when disposable class unsubscribes matching event in Dispose.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenMatchingUnsubscribeInDispose() {
        const string test = """
            using System;

            public class Publisher {
                public event EventHandler? Changed;
            }

            public class Subscriber : IDisposable {
                private readonly Publisher _publisher;

                public Subscriber(Publisher publisher) {
                    _publisher = publisher;
                    _publisher.Changed += OnChanged;
                }

                private void OnChanged(object? sender, EventArgs e) {
                }

                public void Dispose() {
                    _publisher.Changed -= OnChanged;
                }
            }
            """;

        await VerifyEventSubscriptionAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports when static event is subscribed without unsubscribe.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenStaticEventSubscribedWithoutUnsubscribe() {
        const string test = """
            using System;

            public static class Publisher {
                public static event EventHandler? Changed;
            }

            public class Subscriber : IDisposable {
                public Subscriber() {
                    Publisher.Changed += {|#0:OnChanged|};
                }

                private void OnChanged(object? sender, EventArgs e) {
                }

                public void Dispose() {
                }
            }
            """;

        var expected = VerifyEventSubscriptionAnalyzer.Diagnostic(DiagnosticDescriptors.EventSubscriptionMayLeak)
            .WithLocation(0)
            .WithArguments("Changed");
        await VerifyEventSubscriptionAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when static event is unsubscribed in Dispose.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenStaticEventUnsubscribedInDispose() {
        const string test = """
            using System;

            public static class Publisher {
                public static event EventHandler? Changed;
            }

            public class Subscriber : IDisposable {
                public Subscriber() {
                    Publisher.Changed += OnChanged;
                }

                private void OnChanged(object? sender, EventArgs e) {
                }

                public void Dispose() {
                    Publisher.Changed -= OnChanged;
                }
            }
            """;

        await VerifyEventSubscriptionAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when there is no event subscription.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenNoEventSubscription() {
        const string test = """
            using System;

            public class Subscriber : IDisposable {
                public void Dispose() {
                }
            }
            """;

        await VerifyEventSubscriptionAnalyzer.VerifyAnalyzerAsync(test);
    }
}
