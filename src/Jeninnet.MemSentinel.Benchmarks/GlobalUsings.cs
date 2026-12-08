//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
global using BenchmarkDotNet.Attributes;
global using BenchmarkDotNet.Jobs;
global using BenchmarkDotNet.Running;
global using Jeninnet.MemSentinel.AspNetCore;
global using Jeninnet.MemSentinel.Benchmarks;
global using Jeninnet.MemSentinel.Core.Abstractions;
global using Jeninnet.MemSentinel.Core.Diagnostics;
global using Jeninnet.MemSentinel.Core.Engine;
global using Jeninnet.MemSentinel.Core.Heuristics;
global using Jeninnet.MemSentinel.Core.Models;
global using Jeninnet.MemSentinel.Core.Options;
global using Jeninnet.MemSentinel.Diagnostics.ClrMD;
global using Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;
global using Microsoft.AspNetCore.Http;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;
