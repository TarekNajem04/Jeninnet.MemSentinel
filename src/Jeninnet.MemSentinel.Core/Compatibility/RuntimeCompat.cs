//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Compatibility;

internal static class RuntimeCompat {
    public static DateTimeOffset GetUtcNow() =>
#if NET8_0_OR_GREATER
        TimeProvider.System.GetUtcNow();
#else
        DateTimeOffset.UtcNow;
#endif

    public static long GetTotalMemoryBytes() => GC.GetTotalMemory(forceFullCollection: false);
}
