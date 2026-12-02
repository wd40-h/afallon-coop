using System;
using System.Linq;
using AfallonCoop.Protocol;
using Xunit;

namespace AfallonCoop.Tests;

/// <summary>
/// <see cref="WorldKind"/> is a wire contract: peers of different mod versions must agree on these bytes, so the
/// values may be appended but never renumbered. These tests fail if one is.
/// </summary>
public class WorldKindTests
{
    [Fact]
    public void Wire_values_do_not_change()
    {
        Assert.Equal(1, (byte)WorldKind.MobState);
        Assert.Equal(14, (byte)WorldKind.MobRecruited);
        Assert.Equal(15, (byte)WorldKind.WorldClock);
        Assert.Equal(16, (byte)WorldKind.Trade);
        Assert.Equal(27, (byte)WorldKind.Boss);
        Assert.Equal(38, (byte)WorldKind.Battlegrounds);
        Assert.Equal(39, (byte)WorldKind.ShellStats);
    }

    [Fact]
    public void Values_are_unique_and_nonzero()
    {
        var values = Enum.GetValues(typeof(WorldKind)).Cast<byte>().ToArray();
        Assert.Equal(values.Length, values.Distinct().Count());
        Assert.DoesNotContain((byte)0, values);
    }
}
