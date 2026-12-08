//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents a GC root used by retention-path analysis.
/// </summary>
/// <param name="Address">The root object address.</param>
/// <param name="Kind">The root kind name.</param>
/// <param name="Name">A human-readable root name.</param>
public readonly record struct RetentionRoot(ulong Address, string Kind, string Name);
