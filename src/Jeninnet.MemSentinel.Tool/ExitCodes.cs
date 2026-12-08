//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// Process exit codes used by every memsentinel verb.
/// </summary>
public static class ExitCodes {
    /// <summary>Success: the check passed, the budget holds, or the analysis completed.</summary>
    public const int Success = 0;

    /// <summary>Usage, configuration, or IO error: bad arguments, missing files, unparsable input, or an unreadable dump.</summary>
    public const int UsageError = 1;

    /// <summary>Findings: diagnostics were reported (<c>check</c>) or the leak budget was exceeded (<c>budget</c>).</summary>
    public const int ViolationsFound = 2;
}
