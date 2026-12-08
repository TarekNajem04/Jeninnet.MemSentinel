//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents one segment in a retention path.
/// </summary>
/// <param name="Address">The object address.</param>
/// <param name="Description">A readable description (type/root name).</param>
/// <param name="Source">The optional PDB source location (file and line) for this segment.</param>
public readonly record struct RetentionPathSegment(ulong Address, string Description, SourceLocation? Source = null);
