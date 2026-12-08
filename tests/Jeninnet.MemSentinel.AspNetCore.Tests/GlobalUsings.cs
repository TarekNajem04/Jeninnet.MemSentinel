//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
global using System.Diagnostics;
global using System.Diagnostics.Metrics;
global using System.Reflection;
global using System.Text.Json;
global using Jeninnet.Assertions;
global using Jeninnet.Assertions.MSTest;
global using Jeninnet.MemSentinel.AspNetCore;
global using Jeninnet.MemSentinel.Core.Abstractions;
global using Jeninnet.MemSentinel.Core.Engine;
global using Jeninnet.MemSentinel.Core.Models;
global using Jeninnet.MemSentinel.Core.Options;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.AspNetCore.TestHost;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Options;
global using Microsoft.VisualStudio.TestTools.UnitTesting;
