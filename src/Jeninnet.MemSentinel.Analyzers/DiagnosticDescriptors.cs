//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Central diagnostic descriptors for Jeninnet.MemSentinel analyzers.
/// </summary>
public static class DiagnosticDescriptors {
    private const string CATEGORY = "Jeninnet.MemSentinel";
    private const string HELP_LINK_BASE = "https://github.com/Jeninnet/Jeninnet.MemSentinel/blob/main/docs/rules/";

    /// <summary>
    /// MEM001: Event subscription may leak when no matching unsubscribe is observed.
    /// </summary>
    public static readonly DiagnosticDescriptor EventSubscriptionMayLeak = new(
        id: "MEM001",
        title: "Event subscription may leak",
        messageFormat: "Event '{0}' is subscribed but no matching unsubscribe was observed; this may keep the subscriber alive",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects event subscriptions that may keep subscribers alive when no matching unsubscription is observed.",
        helpLinkUri: HELP_LINK_BASE + "MEM001.md");

    /// <summary>
    /// MEM002: Singleton service captures a scoped dependency (captive dependency).
    /// </summary>
    public static readonly DiagnosticDescriptor CaptiveDependency = new(
        id: "MEM002",
        title: "Singleton captures scoped dependency",
        messageFormat: "Singleton service '{0}' captures scoped dependency '{1}'; this creates a captive dependency",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects singleton-registered services whose constructor accepts scoped services, which can extend scoped lifetimes and cause leaks.",
        helpLinkUri: HELP_LINK_BASE + "MEM002.md");

    /// <summary>
    /// MEM003: Async loop may capture a local across awaited iterations.
    /// </summary>
    public static readonly DiagnosticDescriptor AsyncLoopCapture = new(
        id: "MEM003",
        title: "Async loop may capture long-lived local",
        messageFormat: "Local '{0}' captured across an awaited loop in async method '{1}' may extend object lifetime",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects locals declared before an await-containing loop and captured after awaits, which may keep large objects alive for the loop lifetime.",
        helpLinkUri: HELP_LINK_BASE + "MEM003.md");

    /// <summary>
    /// MEM004: Undisposed IDisposable local created with new.
    /// </summary>
    public static readonly DiagnosticDescriptor UndisposedLocal = new(
        id: "MEM004",
        title: "Undisposed disposable local",
        messageFormat: "Local '{0}' creates '{1}' without disposal; wrap it in a using declaration or dispose it explicitly",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects locals initialized with new that are never disposed, returned, or stored, which extends object lifetime and native handle retention.",
        helpLinkUri: HELP_LINK_BASE + "MEM004.md");

    /// <summary>
    /// MEM005: Async void method hides lifetime and exceptions.
    /// </summary>
    public static readonly DiagnosticDescriptor AsyncVoid = new(
        id: "MEM005",
        title: "Async void hides lifetime and exceptions",
        messageFormat: "Method '{0}' is async void; fire-and-forget hides lifetime and exceptions, prefer async Task",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects async void methods and local functions, which cannot be awaited and lose exceptions, excluding conventional event handlers.",
        helpLinkUri: HELP_LINK_BASE + "MEM005.md");

    /// <summary>
    /// MEM006: Timer callback captures the owning instance without disposal.
    /// </summary>
    public static readonly DiagnosticDescriptor TimerCapture = new(
        id: "MEM006",
        title: "Timer captures owning instance",
        messageFormat: "Timer stored in field '{0}' captures instance of non-disposable type '{1}' and can keep it alive",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects System.Threading.Timer creations whose callback or state captures the owning instance while the timer is stored in a field of a non-disposable type.",
        helpLinkUri: HELP_LINK_BASE + "MEM006.md");

    /// <summary>
    /// MEM007: Unbounded static collection growth without eviction.
    /// </summary>
    public static readonly DiagnosticDescriptor StaticCollectionGrowth = new(
        id: "MEM007",
        title: "Static collection grows without eviction",
        messageFormat: "Static field '{0}' of collection type '{1}' is appended without eviction or reset; this can grow for the lifetime of the process",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects static collection fields that are appended (Add, TryAdd, indexer set, and similar) without a matching removal, clear, or reassignment in the containing type.",
        helpLinkUri: HELP_LINK_BASE + "MEM007.md");

    /// <summary>
    /// MEM008: HttpClient instantiated per request instead of shared.
    /// </summary>
    public static readonly DiagnosticDescriptor PerRequestHttpClient = new(
        id: "MEM008",
        title: "HttpClient created per operation",
        messageFormat: "'{0}' is instantiated in method '{1}'; share a single instance instead of creating one per operation",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects HttpClient, HttpClientHandler, and SocketsHttpHandler creations inside method bodies, which exhaust sockets and lose connection pooling when done per request.",
        helpLinkUri: HELP_LINK_BASE + "MEM008.md");

    /// <summary>
    /// MEM009: DbContext captured beyond its designed lifetime.
    /// </summary>
    public static readonly DiagnosticDescriptor DbContextCapture = new(
        id: "MEM009",
        title: "DbContext held beyond its designed lifetime",
        messageFormat: "DbContext stored in field '{0}' of type '{1}' outlives its designed unit-of-work scope",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Detects DbContext fields that are assigned but never disposed by their containing type; contexts are scoped units of work, not long-lived singletons.",
        helpLinkUri: HELP_LINK_BASE + "MEM009.md");
}
