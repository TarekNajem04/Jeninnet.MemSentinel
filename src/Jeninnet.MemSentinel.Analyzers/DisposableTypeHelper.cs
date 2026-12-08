namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Shared checks for the System disposable interfaces across the MEM rules.
/// </summary>
/// <remarks>
/// One source of truth: the three rules previously reimplemented these predicates with divergent
/// behavior. <c>IAsyncDisposable</c> is matched by name because it does not exist on netstandard2.0.
/// </remarks>
internal static class DisposableTypeHelper {
    /// <summary>
    /// Determines whether a type implements <see cref="IDisposable"/>.
    /// </summary>
    /// <param name="typeSymbol">The type to inspect.</param>
    /// <returns><see langword="true"/> when the interface is implemented.</returns>
    internal static bool ImplementsDisposable(INamedTypeSymbol typeSymbol) =>
        typeSymbol.AllInterfaces.Any(static @interface => IsSystemInterface(@interface, nameof(IDisposable)));

    /// <summary>
    /// Determines whether a type implements <c>System.IAsyncDisposable</c>.
    /// </summary>
    /// <param name="typeSymbol">The type to inspect.</param>
    /// <returns><see langword="true"/> when the interface is implemented.</returns>
    internal static bool ImplementsAsyncDisposable(INamedTypeSymbol typeSymbol) =>
        typeSymbol.AllInterfaces.Any(static @interface => IsSystemInterface(@interface, "IAsyncDisposable"));

    /// <summary>
    /// Determines whether a type implements either disposable interface.
    /// </summary>
    /// <param name="typeSymbol">The type to inspect.</param>
    /// <returns><see langword="true"/> when one of the interfaces is implemented.</returns>
    internal static bool ImplementsAnyDisposable(INamedTypeSymbol typeSymbol) =>
        ImplementsDisposable(typeSymbol) || ImplementsAsyncDisposable(typeSymbol);

    private static bool IsSystemInterface(INamedTypeSymbol symbol, string name) =>
        string.Equals(symbol.Name, name, StringComparison.Ordinal)
        && string.Equals(symbol.ContainingNamespace?.ToDisplayString(), "System", StringComparison.Ordinal);
}
