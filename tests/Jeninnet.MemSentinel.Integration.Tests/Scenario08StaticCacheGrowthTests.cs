//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Integration.Tests;

/// <summary>
/// Scenario 08: unbounded static cache growth.
/// </summary>
[TestClass]
public sealed class Scenario08StaticCacheGrowthTests {
    private static readonly ConcurrentDictionary<string, byte[]> _leakyCache = new();

    /// <summary>
    /// Static dictionary growing by unique keys is reported with declaring type and field.
    /// </summary>
    [TestMethod]
    public void UnboundedStaticCacheReportsMonotonicGrowth() {
        try {
            var monitor = new StaticCollectionMonitor();
            var tracker = monitor.Register(
                typeof(Scenario08StaticCacheGrowthTests).FullName!,
                nameof(_leakyCache),
                window: 5);

            for(var sample = 0; sample < 5; sample++) {
                for(var i = 0; i < 100; i++) {
                    var key = "k-" + sample.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    _leakyCache[key] = new byte[128];
                }

                tracker.Observe(_leakyCache.Count, _leakyCache.Count);
            }

            var alerts = monitor.EvaluateAll();

            alerts.Count.Should().Be(1);
            alerts[0].Category.Should().Be(LeakCategory.StaticCollectionGrowth);
            alerts[0].TargetName.Should().Contain(nameof(Scenario08StaticCacheGrowthTests));
            alerts[0].TargetName.Should().Contain(nameof(_leakyCache));
            alerts[0].Description.Should().Contain("monotonic growth");
            alerts[0].Description.Should().Contain(nameof(Scenario08StaticCacheGrowthTests));
            alerts[0].Description.Should().Contain(nameof(_leakyCache));
        }
        finally {
            _leakyCache.Clear();
        }
    }

    /// <summary>
    /// A bounded cache with eviction does not report monotonic growth.
    /// </summary>
    [TestMethod]
    public void BoundedCacheWithEvictionDoesNotReport() {
        var cache = new ConcurrentDictionary<int, byte[]>();
        var monitor = new StaticCollectionMonitor();
        var tracker = monitor.Register("MyApp.Cache", "Bounded", window: 5);

        try {
            for(var sample = 0; sample < 5; sample++) {
                for(var i = 0; i < 50; i++) {
                    cache[i] = new byte[16];
                }

                // Evict to keep bounded.
                foreach(var key in cache.Keys) {
                    if(key >= 10) {
                        _ = cache.TryRemove(key, out _);
                    }
                }

                tracker.Observe(cache.Count, cache.Count);
            }

            var alerts = monitor.EvaluateAll();
            alerts.Count.Should().Be(0);
        }
        finally {
            cache.Clear();
        }
    }
}
