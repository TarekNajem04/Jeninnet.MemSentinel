//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
global using System.Collections.Concurrent;
global using System.Collections.ObjectModel;
global using System.Diagnostics;
global using System.Diagnostics.Tracing;
global using System.Globalization;
global using System.Net.Http;
global using System.Text;
global using System.Threading.Channels;
global using Jeninnet.MemSentinel.Core.Abstractions;
global using Jeninnet.MemSentinel.Core.Heuristics;
global using Jeninnet.MemSentinel.Core.Models;
global using Jeninnet.MemSentinel.Core.Options;
global using Jeninnet.MemSentinel.Core.Tracking;
global using Microsoft.Extensions.Logging;
