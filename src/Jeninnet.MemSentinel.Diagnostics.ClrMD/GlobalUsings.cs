//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
global using System.Collections.Immutable;
global using System.Collections.ObjectModel;
global using System.Diagnostics;
global using System.Reflection.Metadata;
global using System.Reflection.Metadata.Ecma335;
global using System.Reflection.PortableExecutable;
global using System.Runtime.CompilerServices;
global using System.Text;
global using Jeninnet.MemSentinel.Core.Abstractions;
global using Jeninnet.MemSentinel.Core.Models;
global using Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;
global using Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;
global using Jeninnet.MemSentinel.Diagnostics.ClrMD.Symbols;
global using Microsoft.Diagnostics.Runtime;
