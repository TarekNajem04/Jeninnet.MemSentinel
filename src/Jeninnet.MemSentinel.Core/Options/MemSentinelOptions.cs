//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Options;

/// <summary>
/// Configures the Jeninnet.MemSentinel watchdog engine.
/// </summary>
/// <remarks>
/// The options are bindable from configuration and can be cloned for snapshotting. The <see cref="Enabled"/>
/// flag may be changed at runtime by the hosting layer to pause or resume monitoring without restarting the host.
/// </remarks>
public sealed class MemSentinelOptions {
    private readonly List<ILeakHeuristicEvaluator> _heuristics = [];

    /// <summary>
    /// Gets or sets a value indicating whether the watchdog is enabled.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. The engine reads this value when it is constructed and on
    /// every <c>Watch</c> call unless its host supplies a live predicate (the ASP.NET Core
    /// registration does), in which case configuration reloads take effect immediately for both
    /// watching and the monitor loop. The middleware reads it per operation either way.
    /// </remarks>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the bounded capacity of the watch-registration channel.
    /// </summary>
    /// <remarks>Defaults to <c>10000</c>. Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int ChannelCapacity {
        get;
        set {
            ValidateChannelCapacity(value);
            field = value;
        }
    } = 10_000;

    /// <summary>
    /// Gets or sets the default maximum number of Gen2 garbage collections a watched object may survive
    /// before an alert is raised.
    /// </summary>
    /// <remarks>Defaults to <c>2</c>. Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int MaxSurvivedGen2Collections {
        get;
        set {
            ValidateMaxSurvivedGen2Collections(value);
            field = value;
        }
    } = 2;

    /// <summary>
    /// Gets or sets the unmanaged memory growth threshold, in bytes.
    /// </summary>
    /// <remarks>Defaults to <c>262144000</c> (250 MiB). Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public long UnmanagedMemoryGrowthThresholdBytes {
        get;
        set {
            ValidateUnmanagedMemoryGrowthThresholdBytes(value);
            field = value;
        }
    } = 250L * 1024L * 1024L;

    /// <summary>
    /// Gets or sets the large object heap growth threshold, in bytes.
    /// </summary>
    /// <remarks>Defaults to <c>104857600</c> (100 MiB). Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public long LohGrowthThresholdBytes {
        get;
        set {
            ValidateLohGrowthThresholdBytes(value);
            field = value;
        }
    } = 100L * 1024L * 1024L;

    /// <summary>
    /// Gets or sets the observation window used to detect static collection growth.
    /// </summary>
    /// <remarks>Defaults to 5 minutes. Must be greater than <see cref="TimeSpan.Zero"/>.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public TimeSpan StaticCollectionGrowthWindow {
        get;
        set {
            ValidateStaticCollectionGrowthWindow(value);
            field = value;
        }
    } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets or sets the number of Gen2 heap samples evaluated by the growth-slope heuristic.
    /// </summary>
    /// <remarks>Defaults to <c>10</c>. Must be at least 2.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 2.</exception>
    public int Gen2GrowthSampleWindow {
        get;
        set {
            ValidateGen2GrowthSampleWindow(value);
            field = value;
        }
    } = 10;

    /// <summary>
    /// Gets or sets the number of leading Gen2 heap samples excluded as cache warm-up.
    /// </summary>
    /// <remarks>Defaults to <c>2</c>. Must be zero or greater.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than zero.</exception>
    public int Gen2GrowthWarmupSamples {
        get;
        set {
            ValidateGen2GrowthWarmupSamples(value);
            field = value;
        }
    } = 2;

    /// <summary>
    /// Gets or sets the minimum positive Gen2 growth slope (bytes per sample) required to raise an alert.
    /// </summary>
    /// <remarks>Defaults to <c>0</c>. Must be zero or greater.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than zero.</exception>
    public long Gen2GrowthSlopeThresholdBytesPerSample {
        get;
        set {
            ValidateGen2GrowthSlopeThresholdBytesPerSample(value);
            field = value;
        }
    }

    /// <summary>
    /// Gets or sets the LOH fragmentation ratio threshold percentage.
    /// </summary>
    /// <remarks>Defaults to <c>40</c> percent. Must be between 1 and 100.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside the valid range.</exception>
    public int LohFragmentationThresholdPercent {
        get;
        set {
            ValidateLohFragmentationThresholdPercent(value);
            field = value;
        }
    } = 40;

    /// <summary>
    /// Gets or sets the pinned object count threshold.
    /// </summary>
    /// <remarks>Defaults to <c>1</c>. Must be zero or greater. A value of 0 disables the check.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public long PinnedObjectCountThreshold {
        get;
        set {
            ValidatePinnedObjectCountThreshold(value);
            field = value;
        }
    } = 1;

    /// <summary>
    /// Gets or sets the number of samples kept for static collection growth analysis.
    /// </summary>
    /// <remarks>Defaults to <c>5</c>. Must be 2 or greater.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 2.</exception>
    public int StaticCollectionSampleWindow {
        get;
        set {
            ValidateStaticCollectionSampleWindow(value);
            field = value;
        }
    } = 5;

    /// <summary>
    /// Gets or sets the maximum number of user-provided heuristics that may be registered.
    /// </summary>
    /// <remarks>Defaults to <c>64</c>. Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int MaxCustomHeuristics {
        get;
        set {
            ValidateMaxCustomHeuristics(value);
            field = value;
        }
    } = 64;

    /// <summary>
    /// Gets or sets the maximum number of entries kept in the active tracking list.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>10000</c>. Must be greater than zero. When the list is full, the oldest
    /// entries are dropped and counted in <c>CoreSentinelEngine.DroppedEntries</c>, so tracking
    /// memory stays bounded while watching a large number of long-lived objects.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int MaxActiveEntries {
        get;
        set {
            ValidateMaxActiveEntries(value);
            field = value;
        }
    } = 10_000;

    /// <summary>
    /// Gets the registered user heuristics, evaluated in registration order after the built-in
    /// survival check declines to alert.
    /// </summary>
    /// <remarks>The returned view is read-only; register heuristics through <see cref="AddHeuristic"/>.</remarks>
    public IReadOnlyList<ILeakHeuristicEvaluator> Heuristics => _heuristics.AsReadOnly();

    /// <summary>
    /// Registers a user-provided heuristic for evaluation on every surviving tracked object.
    /// </summary>
    /// <param name="heuristic">The heuristic to register. It is shared, not cloned.</param>
    /// <exception cref="ArgumentNullException"><paramref name="heuristic"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The heuristic has no name, or its name is already registered.</exception>
    /// <exception cref="InvalidOperationException"><see cref="MaxCustomHeuristics"/> is already reached.</exception>
    public void AddHeuristic(ILeakHeuristicEvaluator heuristic) {
        if(heuristic is null) {
            throw new ArgumentNullException(nameof(heuristic));
        }

        if(string.IsNullOrWhiteSpace(heuristic.Name)) {
            throw new ArgumentException("Heuristic name is required.", nameof(heuristic));
        }

        if(_heuristics.Count >= MaxCustomHeuristics) {
            throw new InvalidOperationException(
                "The maximum of " + MaxCustomHeuristics.ToString(CultureInfo.InvariantCulture) + " user heuristics is already registered.");
        }

        if(_heuristics.Any(existing => string.Equals(existing.Name, heuristic.Name, StringComparison.Ordinal))) {
            throw new ArgumentException("A heuristic named '" + heuristic.Name + "' is already registered.", nameof(heuristic));
        }

        _heuristics.Add(heuristic);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the diagnostics report endpoint is enabled.
    /// </summary>
    /// <remarks>Defaults to <see langword="false"/>. The endpoint should not be exposed without authentication in production.</remarks>
    public bool EnableReportEndpoint { get; set; }

    /// <summary>
    /// Gets or sets the diagnostics report endpoint path.
    /// </summary>
    /// <remarks>Defaults to <c>/memsentinel/report</c>.</remarks>
    /// <exception cref="ArgumentException">The value is null or whitespace.</exception>
    public string ReportPath {
        get;
        set {
            if(string.IsNullOrWhiteSpace(value)) {
                throw new ArgumentException("Report path must not be null or whitespace.", nameof(value));
            }

            field = value;
        }
    } = "/memsentinel/report";

    /// <summary>
    /// Gets or sets the maximum number of recent alerts kept for the report endpoint.
    /// </summary>
    /// <remarks>Defaults to <c>100</c>. Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int ReportMaxRecentAlerts {
        get;
        set {
            if(value <= 0) {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Report max recent alerts must be greater than zero.");
            }

            field = value;
        }
    } = 100;

    /// <summary>
    /// Gets or sets the maximum number of correlated incidents kept for the report endpoint.
    /// </summary>
    /// <remarks>Defaults to <c>100</c>. Must be greater than zero. The least recently seen incident is evicted when the cap is reached.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int ReportMaxIncidents {
        get;
        set {
            if(value <= 0) {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Report max incidents must be greater than zero.");
            }

            field = value;
        }
    } = 100;

    /// <summary>
    /// Gets or sets a value indicating whether the embedded diagnostics dashboard is enabled.
    /// </summary>
    /// <remarks>Defaults to <see langword="false"/>. Protect the dashboard with authentication/authorization in production.</remarks>
    public bool EnableDashboard { get; set; }

    /// <summary>
    /// Gets or sets the embedded diagnostics dashboard path.
    /// </summary>
    /// <remarks>Defaults to <c>/memsentinel</c>.</remarks>
    /// <exception cref="ArgumentException">The value is null or whitespace.</exception>
    public string DashboardPath {
        get;
        set {
            if(string.IsNullOrWhiteSpace(value)) {
                throw new ArgumentException("Dashboard path must not be null or whitespace.", nameof(value));
            }

            field = value;
        }
    } = "/memsentinel";

    /// <summary>
    /// Gets or sets a value indicating whether OpenTelemetry-compatible instrumentation is enabled.
    /// </summary>
    /// <remarks>Defaults to <see langword="false"/>. When enabled, MemSentinel publishes metrics and activities via <c>System.Diagnostics</c>.</remarks>
    public bool EnableTelemetry { get; set; }

    /// <summary>
    /// Creates a copy of the current options instance.
    /// </summary>
    /// <returns>A new <see cref="MemSentinelOptions"/> with the same values.</returns>
    public MemSentinelOptions Clone() {
        var clone = new MemSentinelOptions {
            Enabled = Enabled,
            ChannelCapacity = ChannelCapacity,
            MaxSurvivedGen2Collections = MaxSurvivedGen2Collections,
            UnmanagedMemoryGrowthThresholdBytes = UnmanagedMemoryGrowthThresholdBytes,
            LohGrowthThresholdBytes = LohGrowthThresholdBytes,
            StaticCollectionGrowthWindow = StaticCollectionGrowthWindow,
            Gen2GrowthSampleWindow = Gen2GrowthSampleWindow,
            Gen2GrowthWarmupSamples = Gen2GrowthWarmupSamples,
            Gen2GrowthSlopeThresholdBytesPerSample = Gen2GrowthSlopeThresholdBytesPerSample,
            LohFragmentationThresholdPercent = LohFragmentationThresholdPercent,
            PinnedObjectCountThreshold = PinnedObjectCountThreshold,
            StaticCollectionSampleWindow = StaticCollectionSampleWindow,
            MaxCustomHeuristics = MaxCustomHeuristics,
            MaxActiveEntries = MaxActiveEntries,
            EnableReportEndpoint = EnableReportEndpoint,
            ReportPath = ReportPath,
            ReportMaxRecentAlerts = ReportMaxRecentAlerts,
            ReportMaxIncidents = ReportMaxIncidents,
            EnableDashboard = EnableDashboard,
            DashboardPath = DashboardPath,
            EnableTelemetry = EnableTelemetry,
        };
        // Copy directly: AddHeuristic would throw if MaxCustomHeuristics was lowered after
        // registration, but cloning must stay a pure read. Validate reports that state.
        clone._heuristics.AddRange(_heuristics);
        return clone;
    }

    /// <summary>
    /// Validates the current option values.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">One or more option values are invalid.</exception>
    public void Validate() {
        ValidateChannelCapacity(ChannelCapacity);
        ValidateMaxSurvivedGen2Collections(MaxSurvivedGen2Collections);
        ValidateUnmanagedMemoryGrowthThresholdBytes(UnmanagedMemoryGrowthThresholdBytes);
        ValidateLohGrowthThresholdBytes(LohGrowthThresholdBytes);
        ValidateStaticCollectionGrowthWindow(StaticCollectionGrowthWindow);
        ValidateGen2GrowthSampleWindow(Gen2GrowthSampleWindow);
        ValidateGen2GrowthWarmupSamples(Gen2GrowthWarmupSamples);
        ValidateGen2GrowthSlopeThresholdBytesPerSample(Gen2GrowthSlopeThresholdBytesPerSample);
        ValidateLohFragmentationThresholdPercent(LohFragmentationThresholdPercent);
        ValidatePinnedObjectCountThreshold(PinnedObjectCountThreshold);
        ValidateStaticCollectionSampleWindow(StaticCollectionSampleWindow);
        ValidateMaxCustomHeuristics(MaxCustomHeuristics);
        ValidateMaxActiveEntries(MaxActiveEntries);
        ValidateHeuristics();
        ValidateReportPath(ReportPath);
        ValidateReportMaxRecentAlerts(ReportMaxRecentAlerts);
        ValidateReportMaxIncidents(ReportMaxIncidents);
        ValidateDashboardPath(DashboardPath);
    }

    private void ValidateHeuristics() {
        if(_heuristics.Count > MaxCustomHeuristics) {
            throw new InvalidOperationException(
                "Registered heuristics (" + _heuristics.Count.ToString(CultureInfo.InvariantCulture) + ") exceed MaxCustomHeuristics ("
                + MaxCustomHeuristics.ToString(CultureInfo.InvariantCulture) + ").");
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach(var heuristic in _heuristics) {
            if(heuristic is null || string.IsNullOrWhiteSpace(heuristic.Name)) {
                throw new InvalidOperationException("Every registered heuristic must have a name.");
            }

            if(!names.Add(heuristic.Name)) {
                throw new InvalidOperationException("Duplicate heuristic name '" + heuristic.Name + "'.");
            }
        }
    }

    private static void ValidateMaxActiveEntries(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Max active entries must be greater than zero.");
        }
    }

    private static void ValidateMaxCustomHeuristics(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Max custom heuristics must be greater than zero.");
        }
    }

    private static void ValidateReportPath(string value) {
        if(string.IsNullOrWhiteSpace(value)) {
            throw new ArgumentException("Report path must not be null or whitespace.", nameof(value));
        }
    }

    private static void ValidateDashboardPath(string value) {
        if(string.IsNullOrWhiteSpace(value)) {
            throw new ArgumentException("Dashboard path must not be null or whitespace.", nameof(value));
        }
    }

    private static void ValidateReportMaxRecentAlerts(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Report max recent alerts must be greater than zero.");
        }
    }

    private static void ValidateReportMaxIncidents(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Report max incidents must be greater than zero.");
        }
    }

    private static void ValidateChannelCapacity(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Channel capacity must be greater than zero.");
        }
    }

    private static void ValidateMaxSurvivedGen2Collections(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Max survived Gen2 collections must be greater than zero.");
        }
    }

    private static void ValidateUnmanagedMemoryGrowthThresholdBytes(long value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Unmanaged memory growth threshold must be greater than zero.");
        }
    }

    private static void ValidateLohGrowthThresholdBytes(long value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "LOH growth threshold must be greater than zero.");
        }
    }

    private static void ValidateStaticCollectionGrowthWindow(TimeSpan value) {
        if(value <= TimeSpan.Zero) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Static collection growth window must be greater than zero.");
        }
    }

    private static void ValidateGen2GrowthSampleWindow(int value) {
        if(value < 2) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Gen2 growth sample window must be at least 2.");
        }
    }

    private static void ValidateGen2GrowthWarmupSamples(int value) {
        if(value < 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Gen2 growth warm-up samples must be zero or greater.");
        }
    }

    private static void ValidateGen2GrowthSlopeThresholdBytesPerSample(long value) {
        if(value < 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Gen2 growth slope threshold must be zero or greater.");
        }
    }

    private static void ValidateLohFragmentationThresholdPercent(int value) {
        if(value is < 1 or > 100) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "LOH fragmentation threshold percent must be between 1 and 100.");
        }
    }

    private static void ValidatePinnedObjectCountThreshold(long value) {
        if(value < 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Pinned object count threshold must be zero or greater.");
        }
    }

    private static void ValidateStaticCollectionSampleWindow(int value) {
        if(value < 2) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Static collection sample window must be 2 or greater.");
        }
    }
}
