//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Diagnostics;

/// <summary>
/// Represents one sampled allocation reported by the runtime.
/// </summary>
/// <param name="TypeName">The allocated type name, as reported by the runtime.</param>
/// <param name="ObjectSizeBytes">The sampled object size in bytes.</param>
/// <param name="CallStack">Bounded allocation-site stack (method names, innermost first), or <see langword="null"/> when no frames were captured.</param>
public readonly record struct SampledAllocationEvent(string TypeName, long ObjectSizeBytes, string? CallStack);
