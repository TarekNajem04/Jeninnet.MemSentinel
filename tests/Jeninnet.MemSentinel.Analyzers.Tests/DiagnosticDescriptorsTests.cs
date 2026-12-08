//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests diagnostic descriptor definitions.
/// </summary>
[TestClass]
public sealed class DiagnosticDescriptorsTests {
    /// <summary>
    /// MEM001-009 descriptors are defined with expected metadata.
    /// </summary>
    [TestMethod]
    public void DescriptorsAreDefined() {
        DiagnosticDescriptor[] descriptors = [
            DiagnosticDescriptors.EventSubscriptionMayLeak,
            DiagnosticDescriptors.CaptiveDependency,
            DiagnosticDescriptors.AsyncLoopCapture,
            DiagnosticDescriptors.UndisposedLocal,
            DiagnosticDescriptors.AsyncVoid,
            DiagnosticDescriptors.TimerCapture,
            DiagnosticDescriptors.StaticCollectionGrowth,
            DiagnosticDescriptors.PerRequestHttpClient,
            DiagnosticDescriptors.DbContextCapture,
        ];

        descriptors.Length.Should().Be(9);
        descriptors[0].Id.Should().Be("MEM001");
        descriptors[1].Id.Should().Be("MEM002");
        descriptors[2].Id.Should().Be("MEM003");
        descriptors[3].Id.Should().Be("MEM004");
        descriptors[4].Id.Should().Be("MEM005");
        descriptors[5].Id.Should().Be("MEM006");
        descriptors[6].Id.Should().Be("MEM007");
        descriptors[7].Id.Should().Be("MEM008");
        descriptors[8].Id.Should().Be("MEM009");

        foreach(var descriptor in descriptors) {
            descriptor.Category.Should().Be("Jeninnet.MemSentinel");
            descriptor.DefaultSeverity.Should().Be(DiagnosticSeverity.Warning);
            descriptor.IsEnabledByDefault.Should().BeTrue();
            descriptor.HelpLinkUri.Should().Contain("docs/rules/");
            descriptor.HelpLinkUri.Should().Contain(descriptor.Id);
        }
    }
}
