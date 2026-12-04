using AfallonCoop.World;
using Xunit;

namespace AfallonCoop.Tests;

/// <summary>Mob net ids: owner byte plus a per-run counter that must not look like a departed player's ids.</summary>
public class MobIdTests
{
    [Fact]
    public void Owner_is_the_top_byte_and_the_counter_increments()
    {
        var ids = new MobIdAllocator(0x123456);
        uint a = ids.Next(7);
        uint b = ids.Next(7);
        Assert.Equal(7u, a >> 24);
        Assert.Equal(7u, b >> 24);
        Assert.Equal((a & 0xFFFFFF) + 1, b & 0xFFFFFF);
    }

    [Fact]
    public void Counter_wraps_without_touching_the_owner()
    {
        var ids = new MobIdAllocator(0xFFFFFF);
        uint a = ids.Next(3);
        uint b = ids.Next(3);
        Assert.Equal(0u, a & 0xFFFFFF);
        Assert.Equal(1u, b & 0xFFFFFF);
        Assert.Equal(3u, b >> 24);
    }

    [Fact]
    public void Different_starts_do_not_reuse_the_first_ids()
    {
        var a = new MobIdAllocator(0x1000);
        var b = new MobIdAllocator(0x2000);
        Assert.NotEqual(a.Next(1), b.Next(1));
    }

    [Fact]
    public void A_negative_start_is_masked_to_the_counter()
    {
        var ids = new MobIdAllocator(-1);
        Assert.Equal(0u, ids.Next(0) & 0xFFFFFF);
    }
}
