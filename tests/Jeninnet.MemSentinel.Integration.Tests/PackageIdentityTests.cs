//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Integration.Tests;

/// <summary>
/// Guards the ratified package identity before any product code exists.
/// </summary>
[TestClass]
public sealed class PackageIdentityTests {
    /// <summary>
    /// The referenced ClrMD assembly must keep the approved assembly and package identity.
    /// </summary>
    [TestMethod]
    public void ClrMdAssemblyUsesApprovedIdentity() => MSTestAssertions.That(() => {
        var assembly = Assembly.Load("Jeninnet.MemSentinel.Diagnostics.ClrMD");

        assembly.GetName().Name.Should().Be("Jeninnet.MemSentinel.Diagnostics.ClrMD");
    });
}
