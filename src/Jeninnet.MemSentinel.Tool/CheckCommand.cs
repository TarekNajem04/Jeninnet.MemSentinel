//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// A single MEM finding reported by the <c>check</c> verb.
/// </summary>
public sealed class CheckFinding {
    /// <summary>
    /// Gets or sets the diagnostic ID (MEM001 through MEM009).
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the rendered diagnostic message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the source file path.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the one-based line number.
    /// </summary>
    public int Line { get; set; }

    /// <summary>
    /// Gets or sets the one-based column number.
    /// </summary>
    public int Column { get; set; }
}

/// <summary>
/// Runs the MEM001 through MEM009 analyzers over C# sources without building the target.
/// </summary>
/// <remarks>
/// The check is intentionally build-free: it parses the target's <c>.cs</c> files into a
/// single Roslyn compilation with framework references and runs the nine analyzer
/// implementations directly. Name-based rules (MEM008, MEM009) need no package references;
/// symbol-based rules resolve against the referenced framework assemblies.
/// </remarks>
public static class CheckCommand {
    private static readonly DiagnosticAnalyzer[] _analyzers = [
        new EventSubscriptionAnalyzer(),
        new CaptiveDependencyAnalyzer(),
        new AsyncLoopCaptureAnalyzer(),
        new UndisposedLocalAnalyzer(),
        new AsyncVoidAnalyzer(),
        new TimerCaptureAnalyzer(),
        new StaticCollectionGrowthAnalyzer(),
        new HttpClientAnalyzer(),
        new DbContextCaptureAnalyzer(),
    ];

    /// <summary>
    /// Analyzes a file or directory and writes the findings.
    /// </summary>
    /// <param name="targetPath">A <c>.cs</c> file or a directory scanned recursively.</param>
    /// <param name="format">Output format: <c>text</c> or <c>json</c>.</param>
    /// <param name="output">The writer for findings.</param>
    /// <param name="error">The writer for usage errors.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// <see cref="ExitCodes.Success"/> when no MEM diagnostics are reported,
    /// <see cref="ExitCodes.ViolationsFound"/> when findings exist,
    /// <see cref="ExitCodes.UsageError"/> for bad arguments or unreadable inputs.
    /// </returns>
    public static async Task<int> RunAsync(
        string targetPath,
        string format,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default) {
        if(output is null) {
            ArgumentNullException.ThrowIfNull(output);
        }

        if(error is null) {
            ArgumentNullException.ThrowIfNull(error);
        }

        if(!IsFormatSupported(format)) {
            await error.WriteLineAsync("Unsupported format '" + format + "'. Use --format text|json.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        var files = CollectFiles(targetPath, out var collectError);
        if(files is null) {
            await error.WriteLineAsync(collectError).ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(files.Count == 0) {
            await error.WriteLineAsync("No C# files found under '" + targetPath + "'.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        var analysis = await AnalyzeAsync(files, cancellationToken).ConfigureAwait(false);
        if(analysis.Failures.Count > 0) {
            // A crashed analyzer or unreadable file must never look like a green gate.
            foreach(var failure in analysis.Failures) {
                await error.WriteLineAsync(failure).ConfigureAwait(false);
            }

            return ExitCodes.UsageError;
        }

        var findings = analysis.Findings;
        if(IsJson(format)) {
            await output.WriteLineAsync(ToolJson.Serialize(findings)).ConfigureAwait(false);
        } else {
            foreach(var finding in findings) {
                cancellationToken.ThrowIfCancellationRequested();
                await output.WriteLineAsync(
                    finding.Path + "(" + finding.Line.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + "," + finding.Column.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + "): " + finding.Id + ": " + finding.Message).ConfigureAwait(false);
            }

            await output.WriteLineAsync(
                findings.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " MEM finding(s).").ConfigureAwait(false);
        }

        return findings.Count == 0 ? ExitCodes.Success : ExitCodes.ViolationsFound;
    }

    private static List<string>? CollectFiles(string targetPath, out string? error) {
        error = null;
        if(string.IsNullOrWhiteSpace(targetPath)) {
            error = "A target file or directory path is required: memsentinel check <path> [--format text|json].";
            return null;
        }

        if(File.Exists(targetPath)) {
            if(!targetPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) {
                error = "Target file '" + targetPath + "' is not a C# source file.";
                return null;
            }

            return [Path.GetFullPath(targetPath)];
        }

        if(!Directory.Exists(targetPath)) {
            error = "Target '" + targetPath + "' does not exist.";
            return null;
        }

        var files = new List<string>();
        foreach(var file in Directory.EnumerateFiles(targetPath, "*.cs", SearchOption.AllDirectories)) {
            if(IsGeneratedPath(file)) {
                continue;
            }

            files.Add(Path.GetFullPath(file));
        }

        files.Sort(StringComparer.Ordinal);
        return files;
    }

    private static bool IsGeneratedPath(string file) {
        var normalized = file.Replace(Path.DirectorySeparatorChar, '/');
        return normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<CheckAnalysis> AnalyzeAsync(List<string> files, CancellationToken cancellationToken) {
        var result = new CheckAnalysis();
        var trees = await ReadTreesAsync(files, result, cancellationToken).ConfigureAwait(false);

        if(result.Failures.Count > 0) {
            return result;
        }

        var diagnostics = await RunAnalyzersAsync(trees, cancellationToken).ConfigureAwait(false);
        CollectDiagnostics(diagnostics, result);

        result.Findings.Sort(static (left, right) => {
            var byPath = string.CompareOrdinal(left.Path, right.Path);
            if(byPath != 0) {
                return byPath;
            }

            var byLine = left.Line.CompareTo(right.Line);
            if(byLine != 0) {
                return byLine;
            }

            var byColumn = left.Column.CompareTo(right.Column);
            return byColumn != 0 ? byColumn : string.CompareOrdinal(left.Id, right.Id);
        });
        return result;
    }

    private static async Task<List<SyntaxTree>> ReadTreesAsync(
        List<string> files,
        CheckAnalysis result,
        CancellationToken cancellationToken) {
        var trees = new List<SyntaxTree>(files.Count);
        foreach(var file in files) {
            cancellationToken.ThrowIfCancellationRequested();

            var text = await TryReadSourceAsync(file, result, cancellationToken).ConfigureAwait(false);
            if(text is null) {
                continue;
            }

            trees.Add(CSharpSyntaxTree.ParseText(text, path: file, cancellationToken: cancellationToken));
        }

        return trees;
    }

    /// <summary>
    /// Reads one source file, recording a failure instead of throwing.
    /// </summary>
    /// <param name="file">The source file path.</param>
    /// <param name="result">The analysis collecting failures.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The source text, or null when the file cannot be read.</returns>
    private static async Task<string?> TryReadSourceAsync(string file, CheckAnalysis result, CancellationToken cancellationToken) {
        try {
            return await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false);
        }
        catch(IOException ex) {
            result.Failures.Add("Unable to read '" + file + "': " + ex.Message);
            return null;
        }
        catch(UnauthorizedAccessException ex) {
            result.Failures.Add("Unable to read '" + file + "': " + ex.Message);
            return null;
        }
    }

    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzersAsync(
        List<SyntaxTree> trees,
        CancellationToken cancellationToken) {
        var compilation = CSharpCompilation.Create(
            "MemSentinelCheck",
            trees,
            FrameworkReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var analyzerOptions = new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            onAnalyzerException: null,
            concurrentAnalysis: true,
            logAnalyzerExecutionTime: false);
        var withAnalyzers = compilation.WithAnalyzers([.. _analyzers], analyzerOptions);
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void CollectDiagnostics(ImmutableArray<Diagnostic> diagnostics, CheckAnalysis result) {
        foreach(var diagnostic in diagnostics) {
            if(string.Equals(diagnostic.Id, "AD0001", StringComparison.Ordinal)) {
                // Roslyn turns an analyzer exception into AD0001; dropping it would report success.
                result.Failures.Add("Analyzer failure: " + diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
                continue;
            }

            if(IsMemFinding(diagnostic)) {
                result.Findings.Add(ToFinding(diagnostic));
            }
        }
    }

    /// <summary>
    /// Analysis output: findings plus anything that prevented an honest verdict.
    /// </summary>
    private sealed class CheckAnalysis {
        internal List<CheckFinding> Findings { get; } = [];

        internal List<string> Failures { get; } = [];
    }

    private static bool IsMemFinding(Diagnostic diagnostic) => diagnostic?.Id.StartsWith("MEM", StringComparison.Ordinal) is true
            && diagnostic.Severity >= DiagnosticSeverity.Warning
            && diagnostic.Location.IsInSource;

    private static CheckFinding ToFinding(Diagnostic diagnostic) {
        var lineSpan = diagnostic.Location.GetLineSpan();
        return new CheckFinding {
            Id = diagnostic.Id,
            Message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture),
            Path = lineSpan.Path,
            Line = lineSpan.StartLinePosition.Line + 1,
            Column = lineSpan.StartLinePosition.Character + 1,
        };
    }

    private static List<MetadataReference> FrameworkReferences() {
        var locations = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            typeof(object).Assembly.Location,
            typeof(Enumerable).Assembly.Location,
            typeof(HttpClient).Assembly.Location,
        };
        var references = new List<MetadataReference>(locations.Count);
        foreach(var location in locations.Where(static location => !string.IsNullOrEmpty(location) && File.Exists(location))) {
            references.Add(MetadataReference.CreateFromFile(location));
        }

        return references;
    }

    private static bool IsJson(string format) => string.Equals(format, "json", StringComparison.OrdinalIgnoreCase);

    private static bool IsFormatSupported(string format) =>
        string.Equals(format, "text", StringComparison.OrdinalIgnoreCase) || IsJson(format);
}
