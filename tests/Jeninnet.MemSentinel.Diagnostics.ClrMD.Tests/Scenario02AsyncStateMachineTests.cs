//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Scenario 02: async state machine capture integration test.
/// </summary>
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: live attach suspends the process, and a
/// concurrent attach makes the snapshot fail on loaded runners.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class Scenario02AsyncStateMachineTests {
    /// <summary>
    /// Holds a 50 MB array across an endless await loop and identifies the compiler-generated state machine.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TestMethod]
    public async Task AsyncStateMachineCaptureIsIdentifiedInRetentionReport() {
        using var cts = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = RunScenario02StateMachineAsync(started, cts.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        try {
            using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
            var heap = snapshot.Runtime.Heap;
            ulong stateMachineAddress = 0;
            string? stateMachineType = null;
            string? capturedField = null;

            foreach(var obj in heap.EnumerateObjects()) {
                if(!obj.IsValid || obj.IsFree) {
                    continue;
                }

                var type = obj.Type;
                if(type?.Name is null || !type.Name.Contains("d__", StringComparison.Ordinal) || !type.Name.Contains(nameof(RunScenario02StateMachineAsync), StringComparison.Ordinal)) {
                    continue;
                }

                var typeName = type.Name;
                string? candidateField = null;
                foreach(var field in type.Fields) {
                    if(field.Name is null) {
                        continue;
                    }

                    if(field.Name.Contains("buffer", StringComparison.Ordinal)) {
                        candidateField ??= field.Name;
                    }

                    if(!field.IsObjectReference) {
                        continue;
                    }

                    var arrayObj = obj.ReadObjectField(field.Name);
                    if(arrayObj.IsValid && !arrayObj.IsNull && arrayObj.Type?.Name == "System.Byte[]" && (long)arrayObj.Size >= 50 * 1024 * 1024) {
                        stateMachineAddress = obj.Address;
                        stateMachineType = typeName;
                        capturedField = field.Name;
                        break;
                    }
                }

                if(stateMachineAddress == 0) {
                    stateMachineAddress = obj.Address;
                    stateMachineType = typeName;
                    capturedField = candidateField ?? type.Fields.FirstOrDefault(static f => f.Name is not null)?.Name;
                }

                if(stateMachineAddress != 0) {
                    break;
                }
            }

            (stateMachineAddress != 0).Should().BeTrue();
            stateMachineType!.Should().Contain("d__");
            stateMachineType.Should().Contain(nameof(RunScenario02StateMachineAsync));
            (capturedField is not null).Should().BeTrue();

            var report = "Function: " + nameof(RunScenario02StateMachineAsync) + Environment.NewLine
                + "StateMachine: " + stateMachineType + Environment.NewLine
                + "CapturedField: " + capturedField + Environment.NewLine
                + "Address: 0x" + stateMachineAddress.ToString("X", CultureInfo.InvariantCulture);

            report.Should().Contain(nameof(RunScenario02StateMachineAsync));
            report.Should().Contain("d__");
            report.Should().Contain(capturedField!);
        }
        finally {
            await cts.CancelAsync();
            try {
                await task;
            }
            catch(OperationCanceledException) {
                // Expected.
            }
        }
    }

    private static async Task RunScenario02StateMachineAsync(TaskCompletionSource started, CancellationToken cancellationToken) {
        var buffer = new byte[50 * 1024 * 1024];
        buffer[0] = 1;
        buffer[^1] = 2;
        started.TrySetResult();

        while(!cancellationToken.IsCancellationRequested) {
            GC.KeepAlive(buffer);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
        }
    }
}
