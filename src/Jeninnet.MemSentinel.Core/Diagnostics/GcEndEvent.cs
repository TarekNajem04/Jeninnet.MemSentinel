//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Diagnostics;

/// <summary>
/// Represents a GC end runtime event.
/// </summary>
/// <param name="Generation">The GC generation.</param>
public readonly record struct GcEndEvent(int Generation);
