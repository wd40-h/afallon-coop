using AfallonCoop.World;
using Xunit;

namespace AfallonCoop.Tests;

/// <summary>When an owned, active spawner that stayed empty is filled again.</summary>
public class SpawnerFillTests
{
    [Fact]
    public void An_empty_owned_spawner_fills_after_the_delay()
    {
        var w = new SpawnerFillWatch(0f);
        Assert.False(w.Observe(true, 0, SpawnerFillWatch.FillAfter - 0.1f));
        Assert.True(w.Observe(true, 0, SpawnerFillWatch.FillAfter));
        Assert.Equal(1, w.Tries);
    }

    [Fact]
    public void It_fills_at_most_the_configured_number_of_times()
    {
        var w = new SpawnerFillWatch(0f);
        float now = 0f;
        for (int i = 0; i < SpawnerFillWatch.FillTries; i++)
        {
            now += SpawnerFillWatch.FillAfter;
            Assert.True(w.Observe(true, 0, now));
        }
        now += SpawnerFillWatch.FillAfter;
        Assert.False(w.Observe(true, 0, now));
    }

    [Fact]
    public void A_spawner_that_had_mobs_is_never_filled()
    {
        var w = new SpawnerFillWatch(0f);
        Assert.False(w.Observe(true, 2, SpawnerFillWatch.FillAfter));
        Assert.True(w.Filled);
        Assert.False(w.Observe(true, 0, SpawnerFillWatch.FillAfter * 10f));
    }

    [Fact]
    public void An_inactive_spawner_does_nothing()
    {
        var w = new SpawnerFillWatch(0f);
        Assert.False(w.Observe(false, 0, SpawnerFillWatch.FillAfter * 10f));
        Assert.Equal(0, w.Tries);
    }
}
