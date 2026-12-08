//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Represents a classifier diagnosis for a retention path.
/// </summary>
/// <param name="Category">The diagnosed leak category.</param>
/// <param name="Confidence">Confidence value between 0 and 1.</param>
/// <param name="Reason">Human-readable reason for the diagnosis.</param>
/// <param name="ClassifierName">Classifier name.</param>
public sealed record LeakClassification(
    LeakCategory Category,
    double Confidence,
    string Reason,
    string ClassifierName);
