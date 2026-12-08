//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Guards the ratified package identity before any product code exists.
/// </summary>
[TestClass]
public sealed class PackageIdentityTests {
    /// <summary>
    /// The referenced ASP.NET Core assembly must keep the approved assembly and package identity.
    /// </summary>
    [TestMethod]
    public void AspNetCoreAssemblyUsesApprovedIdentity() => MSTestAssertions.That(() => {
        var assembly = Assembly.Load("Jeninnet.MemSentinel.AspNetCore");

        assembly.GetName().Name.Should().Be("Jeninnet.MemSentinel.AspNetCore");
    });
}
