//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Diagnostics;

/// <summary>
/// Represents GC heap statistics from the runtime event source.
/// </summary>
/// <param name="GenerationSize0">Generation 0 size in bytes.</param>
/// <param name="GenerationSize1">Generation 1 size in bytes.</param>
/// <param name="GenerationSize2">Generation 2 size in bytes.</param>
/// <param name="LohSize">Large object heap size in bytes.</param>
/// <param name="PinnedObjectCount">Pinned object count.</param>
public readonly record struct GcHeapStatsEvent(ulong GenerationSize0, ulong GenerationSize1, ulong GenerationSize2, ulong LohSize, uint PinnedObjectCount);
