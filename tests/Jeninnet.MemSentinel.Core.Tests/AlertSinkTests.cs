//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies alert sink formatting and failure isolation.
/// </summary>
[TestClass]
public sealed class AlertSinkTests {
    /// <summary>
    /// Console sink formats all alert fields.
    /// </summary>
    [TestMethod]
    public void ConsoleSinkFormatsAlert() {
        var writer = new StringWriter();
        var sink = new ConsoleAlertSink(writer);
        var alert = CreateAlert("path-1");

        sink.Publish(alert);

        var output = writer.ToString();
        output.Should().Contain("MemSentinel");
        output.Should().Contain("Critical");
        output.Should().Contain("ObjectSurvival");
        output.Should().Contain("My.Type");
        output.Should().Contain("leaked");
        output.Should().Contain("path-1");
    }

    /// <summary>
    /// Console sink isolates writer failures.
    /// </summary>
    [TestMethod]
    public void ConsoleSinkIsolatesFailures() {
        var sink = new ConsoleAlertSink(new ThrowingWriter());
        var alert = CreateAlert(null);
        var completed = false;

        sink.Publish(alert);
        completed = true;

        completed.Should().BeTrue();
    }

    /// <summary>
    /// JSON sink includes every alert field.
    /// </summary>
    [TestMethod]
    public void JsonSinkFormatsAllFields() {
        var writer = new StringWriter();
        var sink = new JsonAlertSink(writer);
        var alert = CreateAlert("root->child");

        sink.Publish(alert);

        var json = writer.ToString().Trim();
        json.Should().Contain("\"timestamp\":");
        json.Should().Contain("\"severity\":\"Critical\"");
        json.Should().Contain("\"category\":\"ObjectSurvival\"");
        json.Should().Contain("\"targetName\":\"My.Type\"");
        json.Should().Contain("\"description\":\"leaked\"");
        json.Should().Contain("\"retentionPath\":\"root->child\"");
    }

    /// <summary>
    /// JSON sink emits null for missing retention path.
    /// </summary>
    [TestMethod]
    public void JsonSinkFormatsNullRetentionPath() {
        var json = JsonAlertSink.Format(CreateAlert(null));

        json.Should().Contain("\"retentionPath\":null");
    }

    /// <summary>
    /// JSON sink isolates writer failures.
    /// </summary>
    [TestMethod]
    public void JsonSinkIsolatesFailures() {
        var sink = new JsonAlertSink(new ThrowingWriter());
        var alert = CreateAlert(null);
        var completed = false;

        sink.Publish(alert);
        completed = true;

        completed.Should().BeTrue();
    }

    /// <summary>
    /// Logger sink logs structured values.
    /// </summary>
    [TestMethod]
    public void LoggerSinkLogsAlert() {
        var logger = new TestLogger();
        var sink = new LoggerAlertSink(logger);

        sink.Publish(CreateAlert("path"));

        logger.Count.Should().Be(1);
        logger.LastMessage.Should().Contain("My.Type");
        logger.LastMessage.Should().Contain("Critical");
    }

    /// <summary>
    /// Logger sink isolates logger failures.
    /// </summary>
    [TestMethod]
    public void LoggerSinkIsolatesFailures() {
        var sink = new LoggerAlertSink(new ThrowingLogger());
        var completed = false;

        sink.Publish(CreateAlert(null));
        completed = true;

        completed.Should().BeTrue();
    }

    private static MemoryAlert CreateAlert(string? retentionPath) => new(
            new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero),
            LeakSeverity.Critical,
            LeakCategory.ObjectSurvival,
            "My.Type",
            "leaked",
            retentionPath);

    private sealed class ThrowingWriter : TextWriter {
        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;

        public override void WriteLine(string? value) => throw new IOException("boom");
    }

    private sealed class TestLogger : ILogger {
        public int Count { get; private set; }

        public string? LastMessage { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
            Count++;
            LastMessage = formatter(state, exception);
        }
    }

    private sealed class ThrowingLogger : ILogger {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => throw new InvalidOperationException("logger failed");
    }
}
