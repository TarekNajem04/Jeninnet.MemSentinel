//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Diagnostics;

/// <summary>
/// Listens to .NET runtime GC events from EventSource.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="RuntimeDiagnosticsListener"/> class.
/// </remarks>
/// <param name="onGcEnd">Callback invoked for GC end events.</param>
/// <param name="onHeapStats">Callback invoked for GC heap stats events.</param>
/// <param name="sourceName">The event source name to subscribe to.</param>
/// <param name="onSampledAllocation">Callback invoked for sampled allocation events. Requires <paramref name="enableAllocationSampling"/>.</param>
/// <param name="enableAllocationSampling">Opt-in sampled allocation tracking. Off by default: no allocation keyword is enabled and no sampling cost is incurred.</param>
public sealed class RuntimeDiagnosticsListener(
    Action<GcEndEvent>? onGcEnd = null,
    Action<GcHeapStatsEvent>? onHeapStats = null,
    string sourceName = RuntimeDiagnosticsListener.DEFAULT_SOURCE_NAME,
    Action<SampledAllocationEvent>? onSampledAllocation = null,
    bool enableAllocationSampling = false) : EventListener {
    private const string DEFAULT_SOURCE_NAME = "Microsoft-Windows-DotNETRuntime";
    private const EventKeywords GC_KEYWORD = (EventKeywords)0x1;
    private const string GC_END_EVENT_NAME = "GCEnd_V1";
    private const string GC_HEAP_STATS_EVENT_NAME = "GCHeapStats_V1";
    private const string ALLOCATION_SAMPLED_EVENT_NAME = "AllocationSampled";

    /// <summary>AllocationSampling keyword (0x80000000000) from the runtime manifest. Runtimes that do not emit AllocationSampled events ignore it.</summary>
    private const EventKeywords ALLOCATION_SAMPLING_KEYWORD = (EventKeywords)0x80000000000L;
    private const int MAX_SAMPLED_STACK_FRAMES = 8;
    private const int MAX_CALL_STACK_LENGTH = 2048;

    private readonly Action<GcEndEvent>? _onGcEnd = onGcEnd;
    private readonly Action<GcHeapStatsEvent>? _onHeapStats = onHeapStats;
    private readonly string _sourceName = string.IsNullOrWhiteSpace(sourceName) ? DEFAULT_SOURCE_NAME : sourceName;
    private readonly Action<SampledAllocationEvent>? _onSampledAllocation = onSampledAllocation;
    private readonly bool _enableAllocationSampling = enableAllocationSampling;
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private EventSource? _source;
    private bool _enabled;

    /// <summary>
    /// Enables event listening.
    /// </summary>
    public void Enable() {
        lock(_sync) {
            if(_enabled) {
                return;
            }

            _enabled = true;
            if(_source is not null) {
                EnableEvents(_source, EventLevel.Informational, GetEnabledKeywords());
            }
        }
    }

    /// <summary>
    /// Disables event listening.
    /// </summary>
    public void Disable() {
        lock(_sync) {
            if(!_enabled) {
                return;
            }

            _enabled = false;
            if(_source is not null) {
                DisableEvents(_source);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnEventSourceCreated(EventSource eventSource) {
        if(eventSource is null) {
            return;
        }

        if(!string.Equals(eventSource.Name, _sourceName, StringComparison.Ordinal)) {
            return;
        }

        lock(_sync) {
            _source = eventSource;
            if(_enabled) {
                EnableEvents(eventSource, EventLevel.Informational, GetEnabledKeywords());
            }
        }
    }

    private EventKeywords GetEnabledKeywords() {
        var keywords = GC_KEYWORD;
        if(_enableAllocationSampling) {
            keywords |= ALLOCATION_SAMPLING_KEYWORD;
        }

        return keywords;
    }

    /// <inheritdoc />
    protected override void OnEventWritten(EventWrittenEventArgs eventData) {
        if(eventData is null) {
            return;
        }

        try {
            var name = eventData.EventName;
            if(string.Equals(name, GC_END_EVENT_NAME, StringComparison.Ordinal)) {
                HandleGcEnd(eventData);
                return;
            }

            if(string.Equals(name, GC_HEAP_STATS_EVENT_NAME, StringComparison.Ordinal)) {
                HandleGcHeapStats(eventData);
                return;
            }

            if(string.Equals(name, ALLOCATION_SAMPLED_EVENT_NAME, StringComparison.Ordinal)) {
                HandleSampledAllocation(eventData);
            }
        }
#pragma warning disable CA1031, RCS1075 // Listener must not crash the monitored process.
        catch(Exception) {
            // Intentionally swallowed: diagnostics listener isolation.
        }
#pragma warning restore CA1031, RCS1075
    }

    /// <inheritdoc />
    public override void Dispose() {
        Disable();
        base.Dispose();
    }

    private void HandleGcEnd(EventWrittenEventArgs eventData) {
        var callback = _onGcEnd;
        if(callback is null) {
            return;
        }

        var generation = ReadInt32(eventData, "Depth");
        callback(new GcEndEvent(generation));
    }

    private void HandleGcHeapStats(EventWrittenEventArgs eventData) {
        var callback = _onHeapStats;
        if(callback is null) {
            return;
        }

        var gen0 = ReadUInt64(eventData, "GenerationSize0");
        var gen1 = ReadUInt64(eventData, "GenerationSize1");
        var gen2 = ReadUInt64(eventData, "GenerationSize2");
        var loh = ReadUInt64(eventData, "GenerationSize3");
        var pinned = ReadUInt32(eventData, "PinnedObjectCount");

        callback(new GcHeapStatsEvent(gen0, gen1, gen2, loh, pinned));
    }

    private void HandleSampledAllocation(EventWrittenEventArgs eventData) {
        if(!_enableAllocationSampling) {
            return;
        }

        var callback = _onSampledAllocation;
        if(callback is null) {
            return;
        }

        var typeName = ReadPayloadString(eventData, "TypeName") ?? string.Empty;
        if(typeName.Length == 0) {
            return;
        }

        var size = ReadInt64(eventData, "ObjectSize");
        var callStack = CaptureSampledStackTrace();
        callback(new SampledAllocationEvent(typeName, size, callStack));
    }

    private static string? CaptureSampledStackTrace() {
        var trace = new StackTrace(2, false);
        var frames = trace.GetFrames();
        if(frames is null || frames.Length == 0) {
            return null;
        }

        // Method names only: no file paths (privacy), and frame order is innermost first.
        // The top frames may include runtime dispatch plumbing; the allocation site follows them.
        // JIT inlining can hide or merge frames, so call sites are approximate by design.
        var builder = new StringBuilder(MAX_CALL_STACK_LENGTH);
        var captured = 0;
        foreach(var frame in frames) {
            if(captured >= MAX_SAMPLED_STACK_FRAMES || builder.Length >= MAX_CALL_STACK_LENGTH) {
                break;
            }

            var method = frame.GetMethod();
            if(method is null) {
                continue;
            }

            if(captured > 0) {
                builder.Append(" <- ");
            }

            var owner = method.DeclaringType?.FullName;
            if(!string.IsNullOrEmpty(owner)) {
                builder.Append(owner).Append('.');
            }

            builder.Append(method.Name);
            captured++;
        }

        return captured == 0 ? null : builder.ToString();
    }

    private static int ReadInt32(EventWrittenEventArgs eventData, string name) {
        var value = ReadPayloadValue(eventData, name);
        return value switch {
            int i => i,
            _ => value switch {
                uint u => (int)u,
                ushort us => us,
                byte b => b,
                long l => (int)l,
                _ => 0
            }
        };
    }

    private static long ReadInt64(EventWrittenEventArgs eventData, string name) {
        var value = ReadPayloadValue(eventData, name);
        return value switch {
            long l => l,
            ulong ul => (long)ul,
            uint u => u,
            int i => i,
            _ => 0L
        };
    }

    private static string? ReadPayloadString(EventWrittenEventArgs eventData, string name) => ReadPayloadValue(eventData, name) as string;

    private static uint ReadUInt32(EventWrittenEventArgs eventData, string name) {
        var value = ReadPayloadValue(eventData, name);
        return value switch {
            uint u => u,
            int i => (uint)i,
            ulong ul => (uint)ul,
            long l => (uint)l,
            _ => 0
        };
    }

    private static ulong ReadUInt64(EventWrittenEventArgs eventData, string name) {
        var value = ReadPayloadValue(eventData, name);
        return value switch {
            ulong ul => ul,
            long l => (ulong)l,
            uint u => u,
            int i when i >= 0 => (ulong)i,
            _ => 0
        };
    }

    private static object? ReadPayloadValue(EventWrittenEventArgs eventData, string name) {
        var names = eventData.PayloadNames;
        var payload = eventData.Payload;
        if(names is null || payload is null) {
            return null;
        }

        for(var i = 0; i < names.Count && i < payload.Count; i++) {
            if(string.Equals(names[i], name, StringComparison.Ordinal)) {
                return payload[i];
            }
        }

        return null;
    }
}
