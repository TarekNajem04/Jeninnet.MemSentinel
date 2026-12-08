//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// memsentinel command-line entry point: <c>check</c>, <c>budget</c>, and <c>analyze</c> verbs.
/// </summary>
public static class Program {
    private static string Version { get; } = ResolveVersion();

    /// <summary>
    /// Dispatches a verb and returns the process exit code.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The process exit code.</returns>
    public static async Task<int> Main(string[] args) {
        if(args is null || args.Length == 0 || IsHelp(args[0])) {
            await Console.Out.WriteLineAsync(Usage()).ConfigureAwait(false);
            return ExitCodes.Success;
        }

        if(IsVersion(args[0])) {
            await Console.Out.WriteLineAsync("memsentinel " + Version).ConfigureAwait(false);
            return ExitCodes.Success;
        }

        var verb = args[0];
        var rest = args.Skip(1).ToArray();
        if(string.Equals(verb, "check", StringComparison.OrdinalIgnoreCase)) {
            return await RunCheckAsync(rest).ConfigureAwait(false);
        }

        if(string.Equals(verb, "budget", StringComparison.OrdinalIgnoreCase)) {
            return await RunBudgetAsync(rest).ConfigureAwait(false);
        }

        if(string.Equals(verb, "analyze", StringComparison.OrdinalIgnoreCase)) {
            return await RunAnalyzeAsync(rest).ConfigureAwait(false);
        }

        await Console.Error.WriteLineAsync("Unknown verb '" + verb + "'.").ConfigureAwait(false);
        await Console.Error.WriteLineAsync(Usage()).ConfigureAwait(false);
        return ExitCodes.UsageError;
    }

    private static async Task<int> RunCheckAsync(string[] args) {
        var format = "text";
        string? target = null;
        var options = new OptionReader(args);
        while(options.MoveNext(out var arg, out var value)) {
            if(options.IsFlag(arg, "--format", value, out var formatValue)) {
                format = formatValue;
            } else if(OptionReader.IsPositional(arg)) {
                target ??= arg;
            } else {
                await Console.Error.WriteLineAsync("Unknown option '" + arg + "' for 'check'.").ConfigureAwait(false);
                return ExitCodes.UsageError;
            }
        }

        if(options.Error is not null) {
            await Console.Error.WriteLineAsync(options.Error).ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(string.IsNullOrWhiteSpace(target)) {
            await Console.Error.WriteLineAsync("Usage: memsentinel check <path> [--format text|json].").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        return await CheckCommand.RunAsync(target, format, Console.Out, Console.Error).ConfigureAwait(false);
    }

    private static async Task<int> RunBudgetAsync(string[] args) {
        var format = "text";
        var maxNewBytes = 0L;
        var positionals = new List<string>(2);
        var options = new OptionReader(args);
        while(options.MoveNext(out var arg, out var value)) {
            if(options.IsFlag(arg, "--format", value, out var formatValue)) {
                format = formatValue;
            } else if(options.IsFlag(arg, "--max-new-bytes", value, out var budgetValue)) {
                if(!long.TryParse(budgetValue, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out maxNewBytes)) {
                    await Console.Error.WriteLineAsync("Invalid --max-new-bytes value '" + budgetValue + "'.").ConfigureAwait(false);
                    return ExitCodes.UsageError;
                }
            } else if(OptionReader.IsPositional(arg)) {
                positionals.Add(arg);
            } else {
                await Console.Error.WriteLineAsync("Unknown option '" + arg + "' for 'budget'.").ConfigureAwait(false);
                return ExitCodes.UsageError;
            }
        }

        if(options.Error is not null) {
            await Console.Error.WriteLineAsync(options.Error).ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(positionals.Count != 2) {
            await Console.Error.WriteLineAsync("Usage: memsentinel budget <baseline> <current> [--max-new-bytes N] [--format text|json].").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        return await BudgetCommand.RunAsync(positionals[0], positionals[1], maxNewBytes, format, Console.Out, Console.Error).ConfigureAwait(false);
    }

    private static async Task<int> RunAnalyzeAsync(string[] args) {
        var format = "text";
        var maxTypes = 10;
        string? snapshotOut = null;
        string? dump = null;
        var types = new List<string>();
        var options = new OptionReader(args);
        while(options.MoveNext(out var arg, out var value)) {
            if(options.IsFlag(arg, "--format", value, out var formatValue)) {
                format = formatValue;
            } else if(options.IsFlag(arg, "--type", value, out var typeValue)) {
                types.Add(typeValue);
            } else if(options.IsFlag(arg, "--max-types", value, out var maxTypesValue)) {
                if(!int.TryParse(maxTypesValue, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out maxTypes)) {
                    await Console.Error.WriteLineAsync("Invalid --max-types value '" + maxTypesValue + "'.").ConfigureAwait(false);
                    return ExitCodes.UsageError;
                }
            } else if(options.IsFlag(arg, "--snapshot-out", value, out var snapshotValue)) {
                snapshotOut = snapshotValue;
            } else if(OptionReader.IsPositional(arg)) {
                dump ??= arg;
            } else {
                await Console.Error.WriteLineAsync("Unknown option '" + arg + "' for 'analyze'.").ConfigureAwait(false);
                return ExitCodes.UsageError;
            }
        }

        if(options.Error is not null) {
            await Console.Error.WriteLineAsync(options.Error).ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(string.IsNullOrWhiteSpace(dump)) {
            await Console.Error.WriteLineAsync("Usage: memsentinel analyze <dump> [--type T ...] [--max-types N] [--snapshot-out PATH] [--format text|json].").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        return await AnalyzeCommand.RunAsync(new AnalyzeRequest(dump, types, maxTypes, snapshotOut, format, Console.Out, Console.Error)).ConfigureAwait(false);
    }

    private static bool IsHelp(string arg) =>
        string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase)
        || string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase)
        || string.Equals(arg, "help", StringComparison.OrdinalIgnoreCase);

    private static bool IsVersion(string arg) =>
        string.Equals(arg, "--version", StringComparison.OrdinalIgnoreCase)
        || string.Equals(arg, "-v", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Reads the product version from the assembly metadata (single source: Directory.Build.props),
    /// stripping the SourceLink commit suffix when present.
    /// </summary>
    private static string ResolveVersion() {
        var informational = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if(string.IsNullOrEmpty(informational)) {
            return "0.0.0";
        }

        var plus = informational.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 ? informational[..plus] : informational;
    }

    private static string Usage() =>
        "memsentinel " + Version + " — memory-leak and GC watchdog CLI" + Environment.NewLine
        + "Usage:" + Environment.NewLine
        + "  memsentinel check <path> [--format text|json]      Run MEM001-MEM009 over .cs sources (exit 2 on findings)" + Environment.NewLine
        + "  memsentinel budget <baseline> <current> [--max-new-bytes N] [--format text|json]" + Environment.NewLine
        + "                                                    Diff snapshot files with a leak budget (exit 2 when exceeded)" + Environment.NewLine
        + "  memsentinel analyze <dump> [--type T ...] [--max-types N] [--snapshot-out PATH] [--format text|json]" + Environment.NewLine
        + "                                                    Analyze an offline .dmp file (thin adapter over DumpHeapAnalyzer)" + Environment.NewLine
        + "  memsentinel --help | --version";

    /// <summary>
    /// Minimal option reader supporting both <c>--flag value</c> and <c>--flag=value</c> shapes.
    /// </summary>
    private sealed class OptionReader {
        private readonly string[] _args;
        private int _index;

        internal OptionReader(string[] args) => _args = args;

        internal string? Error { get; private set; }

        internal bool MoveNext(out string arg, out string? value) {
            arg = string.Empty;
            value = null;
            if(_index >= _args.Length) {
                return false;
            }

            arg = _args[_index++];
            var equals = arg.IndexOf('=', StringComparison.Ordinal);
            if(equals > 0 && arg.StartsWith("--", StringComparison.Ordinal)) {
                value = arg[(equals + 1)..];
                arg = arg[..equals];
                return true;
            }

            if(arg.StartsWith("--", StringComparison.Ordinal)
                && _index < _args.Length
                && !_args[_index].StartsWith("--", StringComparison.Ordinal)) {
                value = _args[_index++];
            }

            return true;
        }

        internal bool IsFlag(string arg, string option, string? value, out string taken) {
            taken = string.Empty;
            if(!string.Equals(arg, option, StringComparison.Ordinal)) {
                return false;
            }

            if(string.IsNullOrEmpty(value)) {
                Error = "Option '" + option + "' requires a value.";
                return true;
            }

            taken = value;
            return true;
        }

        internal static bool IsPositional(string arg) => !arg.StartsWith("--", StringComparison.Ordinal);
    }
}
