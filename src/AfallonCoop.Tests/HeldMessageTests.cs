using AfallonCoop.World;
using Xunit;

namespace AfallonCoop.Tests;

/// <summary>How long a payload held during a loading screen stays worth replaying.</summary>
public class HeldMessageTests
{
    [Fact]
    public void A_zero_max_age_never_expires()
    {
        var m = new HeldMessage(1, new byte[] { 1 }, 10f);
        Assert.False(m.IsStale(1000f, 0f));
    }

    [Fact]
    public void An_infinite_max_age_never_expires()
    {
        var m = new HeldMessage(1, new byte[] { 1 }, 10f);
        Assert.False(m.IsStale(1000f, float.PositiveInfinity));
    }

    [Fact]
    public void A_positive_max_age_expires_after_it()
    {
        var m = new HeldMessage(1, new byte[] { 1 }, 10f);
        Assert.False(m.IsStale(29.9f, 20f));
        Assert.True(m.IsStale(30.1f, 20f));
    }

    [Fact]
    public void A_recent_payload_is_not_stale()
    {
        var m = new HeldMessage(1, new byte[] { 1 }, 10f);
        Assert.False(m.IsStale(15f, 20f));
    }
}
