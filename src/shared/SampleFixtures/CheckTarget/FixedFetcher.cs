//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Net.Http;

namespace SampleApp;

/// <summary>
/// Fixed pattern: one shared <see cref="HttpClient"/> for the process lifetime.
/// The check verb reports no findings for this file.
/// </summary>
internal sealed class FixedFetcher {
    private static readonly HttpClient Shared = new();

    public Task<string> GetAsync(string url, CancellationToken cancellationToken) {
        return Shared.GetStringAsync(url, cancellationToken);
    }
}
