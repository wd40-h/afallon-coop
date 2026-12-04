using AfallonCoop.World;
using Xunit;

namespace AfallonCoop.Tests;

/// <summary>The reporter's side of a group-loot report: a few retries, then the items stay in the bag.</summary>
public class LootReportTests
{
    private static LootReportState New(float now = 0f) => new(new byte[] { 6 }, now);

    [Fact]
    public void A_new_report_is_sent_once_and_waits_for_the_answer()
    {
        var r = New();
        Assert.Equal(1, r.Tries);
        Assert.True(r.Waiting);
        Assert.False(r.IsDue(LootReportState.AckWait - 0.1f));
        Assert.True(r.IsDue(LootReportState.AckWait));
    }

    [Fact]
    public void Counted_drains_the_held_items()
    {
        var r = New();
        Assert.Equal(LootReportAction.Drain, r.Acknowledge(LootVerdict.Counted, 1f));
        Assert.False(r.Waiting);
    }

    [Fact]
    public void Duplicate_also_drains_the_held_items()
    {
        var r = New();
        Assert.Equal(LootReportAction.Drain, r.Acknowledge(LootVerdict.Duplicate, 1f));
        Assert.False(r.Waiting);
    }

    [Fact]
    public void Not_counted_keeps_waiting_and_extends_the_timer()
    {
        var r = New();
        Assert.Equal(LootReportAction.None, r.Acknowledge(LootVerdict.NotCounted, 1f));
        Assert.True(r.Waiting);
        Assert.False(r.IsDue(1f + LootReportState.AckWait - 0.1f));
        Assert.True(r.IsDue(1f + LootReportState.AckWait));
    }

    [Fact]
    public void An_unknown_verdict_keeps_the_report()
    {
        var r = New();
        Assert.Equal(LootReportAction.None, r.Acknowledge((LootVerdict)99, 1f));
        Assert.True(r.Waiting);
    }

    [Fact]
    public void Retries_resend_up_to_the_limit_then_release_the_items()
    {
        var r = New();
        float now = LootReportState.AckWait;
        Assert.Equal(LootReportAction.Resend, r.Tick(now));
        Assert.Equal(2, r.Tries);
        now += LootReportState.AckWait;
        Assert.Equal(LootReportAction.Resend, r.Tick(now));
        Assert.Equal(3, r.Tries);
        now += LootReportState.AckWait;
        Assert.Equal(LootReportAction.Release, r.Tick(now));
        Assert.False(r.Waiting);
        Assert.Equal(LootReportAction.None, r.Tick(now + 100f));
    }

    [Fact]
    public void An_answer_after_a_drain_does_nothing()
    {
        var r = New();
        Assert.Equal(LootReportAction.Drain, r.Acknowledge(LootVerdict.Counted, 1f));
        Assert.Equal(LootReportAction.None, r.Acknowledge(LootVerdict.Counted, 2f));
        Assert.Equal(LootReportAction.None, r.Tick(100f));
    }
}
