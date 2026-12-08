//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Net.Http;

namespace SampleApp;

/// <summary>
/// Leaking pattern: a fresh <see cref="HttpClient"/> per call (MEM008).
/// The check verb reports this file; the fixed variant is <c>FixedFetcher.cs</c>.
/// </summary>
internal sealed class LeakyFetcher {
    public Task<string> GetAsync(string url, CancellationToken cancellationToken) {
        var client = new HttpClient();
        return client.GetStringAsync(url, cancellationToken);
    }
}
