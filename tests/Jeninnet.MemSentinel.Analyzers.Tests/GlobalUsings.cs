//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
global using System.Reflection;
global using Jeninnet.Assertions;
global using Jeninnet.Assertions.MSTest;
global using Jeninnet.MemSentinel.Analyzers;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp.Testing;
global using Microsoft.CodeAnalysis.Testing;
global using Microsoft.VisualStudio.TestTools.UnitTesting;
global using VerifyAsyncLoopCaptureAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.AsyncLoopCaptureAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyAsyncTaskCodeFix = Microsoft.CodeAnalysis.CSharp.Testing.CSharpCodeFixVerifier<Jeninnet.MemSentinel.Analyzers.AsyncVoidAnalyzer, Jeninnet.MemSentinel.Analyzers.AsyncTaskCodeFixProvider, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyAsyncVoidAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.AsyncVoidAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyCaptiveDependencyAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.CaptiveDependencyAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyDbContextCaptureAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.DbContextCaptureAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyDisposeDbContextCodeFix = Microsoft.CodeAnalysis.CSharp.Testing.CSharpCodeFixVerifier<Jeninnet.MemSentinel.Analyzers.DbContextCaptureAnalyzer, Jeninnet.MemSentinel.Analyzers.DisposeFieldCodeFixProvider, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyDisposeFieldCodeFix = Microsoft.CodeAnalysis.CSharp.Testing.CSharpCodeFixVerifier<Jeninnet.MemSentinel.Analyzers.TimerCaptureAnalyzer, Jeninnet.MemSentinel.Analyzers.DisposeFieldCodeFixProvider, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyEventSubscriptionAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.EventSubscriptionAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyEventSubscriptionCodeFix = Microsoft.CodeAnalysis.CSharp.Testing.CSharpCodeFixVerifier<Jeninnet.MemSentinel.Analyzers.EventSubscriptionAnalyzer, Jeninnet.MemSentinel.Analyzers.DisposeEventSubscriptionCodeFixProvider, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyHttpClientAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.HttpClientAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyStaticCollectionGrowthAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.StaticCollectionGrowthAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyTimerCaptureAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.TimerCaptureAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyUndisposedLocalAnalyzer = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<Jeninnet.MemSentinel.Analyzers.UndisposedLocalAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
global using VerifyUsingDeclarationCodeFix = Microsoft.CodeAnalysis.CSharp.Testing.CSharpCodeFixVerifier<Jeninnet.MemSentinel.Analyzers.UndisposedLocalAnalyzer, Jeninnet.MemSentinel.Analyzers.UsingDeclarationCodeFixProvider, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;
