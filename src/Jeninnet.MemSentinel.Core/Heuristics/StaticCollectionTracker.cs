//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Tracks a static collection and detects monotonic growth over a bounded sample window.
/// </summary>
public sealed class StaticCollectionTracker : ILeakHeuristic {
    private readonly string _declaringType;
    private readonly string _fieldName;
    private readonly int[] _counts;
    private readonly int[] _capacities;
    private readonly int _window;
    private int _index;
    private int _count;

    /// <summary>
    /// Initializes a new instance of the <see cref="StaticCollectionTracker"/> class.
    /// </summary>
    /// <param name="declaringType">The declaring type name.</param>
    /// <param name="fieldName">The field name.</param>
    /// <param name="window">The number of samples to retain.</param>
    /// <exception cref="ArgumentException"><paramref name="declaringType"/> or <paramref name="fieldName"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="window"/> is less than 2.</exception>
    public StaticCollectionTracker(string declaringType, string fieldName, int window) {
        if(string.IsNullOrWhiteSpace(declaringType)) {
            throw new ArgumentException("Declaring type is required.", nameof(declaringType));
        }

        if(string.IsNullOrWhiteSpace(fieldName)) {
            throw new ArgumentException("Field name is required.", nameof(fieldName));
        }

        if(window < 2) {
            throw new ArgumentOutOfRangeException(nameof(window), window, "Window must be 2 or greater.");
        }

        _declaringType = declaringType;
        _fieldName = fieldName;
        _window = window;
        _counts = new int[window];
        _capacities = new int[window];
    }

    /// <inheritdoc />
    public string Name => "StaticCollectionGrowth";

    /// <inheritdoc />
    public LeakCategory Category => LeakCategory.StaticCollectionGrowth;

    /// <summary>
    /// Gets the target name (DeclaringType.FieldName).
    /// </summary>
    public string TargetName => _declaringType + "." + _fieldName;

    /// <summary>
    /// Records a sample. Sampling cost is O(1) and bounded (fixed window).
    /// </summary>
    /// <param name="count">The collection count.</param>
    /// <param name="capacity">The collection capacity.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> or <paramref name="capacity"/> is negative.</exception>
    public void Observe(int count, int capacity) {
        if(count < 0) {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must be zero or greater.");
        }

        if(capacity < 0) {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be zero or greater.");
        }

        _counts[_index] = count;
        _capacities[_index] = capacity;
        _index = (_index + 1) % _window;
        if(_count < _window) {
            _count++;
        }
    }

    /// <summary>
    /// Evaluates the sample window for monotonic growth.
    /// </summary>
    /// <returns>An alert when Count or Capacity grows monotonically across the full window; otherwise <see langword="null"/>.</returns>
    public MemoryAlert? Evaluate() {
        if(_count < _window) {
            return null;
        }

        var countGrowing = IsStrictlyIncreasing(_counts);
        var capacityGrowing = IsStrictlyIncreasing(_capacities);

        if(!countGrowing && !capacityGrowing) {
            return null;
        }

        var firstIndex = _index;
        var lastIndex = (_index - 1 + _window) % _window;
        var metric = GetGrowthMetric(countGrowing, capacityGrowing);
        var description = string.Format(
            CultureInfo.InvariantCulture,
            "Static collection shows monotonic growth: {0}.{1} {2} grew over {3} samples (count {4}->{5}, capacity {6}->{7}).",
            _declaringType,
            _fieldName,
            metric,
            _window,
            _counts[firstIndex],
            _counts[lastIndex],
            _capacities[firstIndex],
            _capacities[lastIndex]);

        return new MemoryAlert(
            DateTimeOffset.UtcNow,
            LeakSeverity.Warning,
            LeakCategory.StaticCollectionGrowth,
            TargetName,
            description,
            null);
    }

    private static string GetGrowthMetric(bool countGrowing, bool capacityGrowing) {
        if(countGrowing && capacityGrowing) {
            return "Count and Capacity";
        }

        return countGrowing ? "Count" : "Capacity";
    }

    private bool IsStrictlyIncreasing(int[] values) {
        for(var i = 1; i < _window; i++) {
            var previous = values[(_index + i - 1) % _window];
            var current = values[(_index + i) % _window];
            if(current <= previous) {
                return false;
            }
        }

        return true;
    }
}
