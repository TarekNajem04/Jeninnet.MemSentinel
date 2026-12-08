//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents a reverse reference edge (referent to referrer).
/// </summary>
/// <param name="ReferentAddress">The referenced object address.</param>
/// <param name="ReferrerAddress">The referring object address.</param>
public readonly record struct ReferenceGraphEdge(ulong ReferentAddress, ulong ReferrerAddress);
