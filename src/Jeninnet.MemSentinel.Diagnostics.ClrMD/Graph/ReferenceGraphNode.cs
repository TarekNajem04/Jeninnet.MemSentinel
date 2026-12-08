//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents a node in a reference graph.
/// </summary>
/// <param name="Address">The object address.</param>
/// <param name="TypeName">The object type name.</param>
/// <param name="Size">The object size in bytes.</param>
public readonly record struct ReferenceGraphNode(ulong Address, string? TypeName, ulong Size);
