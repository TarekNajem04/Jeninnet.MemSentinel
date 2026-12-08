//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="DisposeEventSubscriptionCodeFixProvider"/>.
/// </summary>
[TestClass]
public sealed class DisposeEventSubscriptionCodeFixProviderTests {
    /// <summary>
    /// Adds missing unsubscribe to existing Dispose method.
    /// </summary>
    [TestMethod]
    public async Task AddsUnsubscribeToExistingDispose() {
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

        const string fixedCode = """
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
                    _publisher.Changed -= OnChanged;
                }
            }
            """;

        var expected = VerifyEventSubscriptionCodeFix.Diagnostic(DiagnosticDescriptors.EventSubscriptionMayLeak)
            .WithLocation(0)
            .WithArguments("Changed");
        await VerifyEventSubscriptionCodeFix.VerifyCodeFixAsync(test, expected, fixedCode);
    }
}
