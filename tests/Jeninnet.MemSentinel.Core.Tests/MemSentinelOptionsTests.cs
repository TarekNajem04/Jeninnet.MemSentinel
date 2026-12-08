//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies <see cref="MemSentinelOptions"/> defaults, validation, and cloning.
/// </summary>
[TestClass]
public sealed class MemSentinelOptionsTests {
    /// <summary>
    /// Defaults match the documented baseline.
    /// </summary>
    [TestMethod]
    public void DefaultsAreDocumentedValues() => MSTestAssertions.That(() => {
        var options = new MemSentinelOptions();

        options.Enabled.Should().BeTrue();
        options.ChannelCapacity.Should().Be(10_000);
        options.MaxSurvivedGen2Collections.Should().Be(2);
        options.UnmanagedMemoryGrowthThresholdBytes.Should().Be(250L * 1024L * 1024L);
        options.LohGrowthThresholdBytes.Should().Be(100L * 1024L * 1024L);
        options.StaticCollectionGrowthWindow.Should().Be(TimeSpan.FromMinutes(5));
        options.Gen2GrowthSampleWindow.Should().Be(10);
        options.Gen2GrowthWarmupSamples.Should().Be(2);
        options.Gen2GrowthSlopeThresholdBytesPerSample.Should().Be(0);
        options.LohFragmentationThresholdPercent.Should().Be(40);
        options.PinnedObjectCountThreshold.Should().Be(1);
        options.StaticCollectionSampleWindow.Should().Be(5);
    });

    /// <summary>
    /// Invalid values fail fast with clear messages.
    /// </summary>
    [TestMethod]
    public void InvalidValuesFailFast() => MSTestAssertions.That(() => {
        AssertInvalid(() => new MemSentinelOptions().ChannelCapacity = 0);
        AssertInvalid(() => new MemSentinelOptions().MaxSurvivedGen2Collections = 0);
        AssertInvalid(() => new MemSentinelOptions().UnmanagedMemoryGrowthThresholdBytes = 0);
        AssertInvalid(() => new MemSentinelOptions().LohGrowthThresholdBytes = 0);
        AssertInvalid(() => new MemSentinelOptions().StaticCollectionGrowthWindow = TimeSpan.Zero);
        AssertInvalid(() => new MemSentinelOptions().Gen2GrowthSampleWindow = 1);
        AssertInvalid(() => new MemSentinelOptions().Gen2GrowthWarmupSamples = -1);
        AssertInvalid(() => new MemSentinelOptions().Gen2GrowthSlopeThresholdBytesPerSample = -1);
        AssertInvalid(() => new MemSentinelOptions().LohFragmentationThresholdPercent = 0);
        AssertInvalid(() => new MemSentinelOptions().PinnedObjectCountThreshold = -1);
        AssertInvalid(() => new MemSentinelOptions().StaticCollectionSampleWindow = 1);
    });

    /// <summary>
    /// Clone copies values without sharing mutable state.
    /// </summary>
    [TestMethod]
    public void CloneCopiesValues() => MSTestAssertions.That(() => {
        var original = new MemSentinelOptions {
            Enabled = false,
            ChannelCapacity = 42,
            MaxSurvivedGen2Collections = 3,
            UnmanagedMemoryGrowthThresholdBytes = 10,
            LohGrowthThresholdBytes = 20,
            StaticCollectionGrowthWindow = TimeSpan.FromSeconds(9),
            Gen2GrowthSampleWindow = 12,
            Gen2GrowthWarmupSamples = 4,
            Gen2GrowthSlopeThresholdBytesPerSample = 256,
            LohFragmentationThresholdPercent = 55,
            PinnedObjectCountThreshold = 3,
            StaticCollectionSampleWindow = 6,
        };

        var clone = original.Clone();
        clone.ChannelCapacity = 99;
        clone.Enabled = true;

        clone.ChannelCapacity.Should().Be(99);
        original.ChannelCapacity.Should().Be(42);
        clone.Enabled.Should().BeTrue();
        original.Enabled.Should().BeFalse();
        clone.MaxSurvivedGen2Collections.Should().Be(3);
        clone.UnmanagedMemoryGrowthThresholdBytes.Should().Be(10);
        clone.LohGrowthThresholdBytes.Should().Be(20);
        clone.StaticCollectionGrowthWindow.Should().Be(TimeSpan.FromSeconds(9));
        clone.Gen2GrowthSampleWindow.Should().Be(12);
        clone.Gen2GrowthWarmupSamples.Should().Be(4);
        clone.Gen2GrowthSlopeThresholdBytesPerSample.Should().Be(256);
        clone.LohFragmentationThresholdPercent.Should().Be(55);
        clone.PinnedObjectCountThreshold.Should().Be(3);
        clone.StaticCollectionSampleWindow.Should().Be(6);
    });

    /// <summary>
    /// Validate checks the current values.
    /// </summary>
    [TestMethod]
    public void ValidateAcceptsValidOptions() => MSTestAssertions.That(() => {
        var options = new MemSentinelOptions();

        options.Validate();
    });

    /// <summary>
    /// Enabled is a plain settable flag (host integrations decide when it takes effect).
    /// </summary>
    [TestMethod]
    public void EnabledIsSettable() => MSTestAssertions.That(() => {
        var options = new MemSentinelOptions();

        options.Enabled.Should().BeTrue();
        options.Enabled = false;
        options.Enabled.Should().BeFalse();
        options.Enabled = true;
        options.Enabled.Should().BeTrue();
    });

    /// <summary>
    /// Options expose a parameterless constructor and public setters for configuration binding.
    /// </summary>
    [TestMethod]
    public void OptionsAreBindableByShape() => MSTestAssertions.That(() => {
        var type = typeof(MemSentinelOptions);

        type.GetConstructor(Type.EmptyTypes).Should().NotBeNull();

        string[] writableProperties = [
            nameof(MemSentinelOptions.Enabled),
                nameof(MemSentinelOptions.ChannelCapacity),
                nameof(MemSentinelOptions.MaxSurvivedGen2Collections),
                nameof(MemSentinelOptions.UnmanagedMemoryGrowthThresholdBytes),
                nameof(MemSentinelOptions.LohGrowthThresholdBytes),
                nameof(MemSentinelOptions.StaticCollectionGrowthWindow),
                nameof(MemSentinelOptions.Gen2GrowthSampleWindow),
                nameof(MemSentinelOptions.Gen2GrowthWarmupSamples),
                nameof(MemSentinelOptions.Gen2GrowthSlopeThresholdBytesPerSample),
                nameof(MemSentinelOptions.LohFragmentationThresholdPercent),
                nameof(MemSentinelOptions.PinnedObjectCountThreshold),
                nameof(MemSentinelOptions.StaticCollectionSampleWindow),
            ];

        foreach(var name in writableProperties) {
            var property = type.GetProperty(name);
            property.Should().NotBeNull();
            property!.CanRead.Should().BeTrue();
            property.CanWrite.Should().BeTrue();
        }
    });

    private static void AssertInvalid(Action action) {
        ArgumentOutOfRangeException? caught = null;
        try {
            action();
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("value");
        caught.Message.Should().NotBeNullOrEmpty();
    }
}
