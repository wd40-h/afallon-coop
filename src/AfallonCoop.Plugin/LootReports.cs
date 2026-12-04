using System;
using System.Collections.Generic;
using AfallonCoop.World;
using BLINK.RPGBuilder.UIElements;

namespace AfallonCoop.Plugin;

/// <summary>
/// Reports of valuable loot waiting for the host's answer. A report is sent once, asked again a few times, then the
/// items stay in the bag. The retry transitions live in <see cref="LootReportState"/>; this class owns the bag
/// callbacks and the per-mob table, so GroupLoot only describes what a report means.
/// </summary>
internal sealed class LootReports
{
    private sealed class Pending
    {
        public byte[] Payload;
        public LootBag Bag;
        public Action Drain, Release;
        public LootReportState State;
    }

    private readonly Dictionary<uint, Pending> _pending = new();

    /// <summary>Hold these items back until the host answers about this mob.</summary>
    public void Add(uint mob, byte[] payload, LootBag bag, Action drain, Action release, float now)
        => _pending[mob] = new Pending { Payload = payload, Bag = bag, Drain = drain, Release = release, State = new LootReportState(payload, now) };

    /// <summary>
    /// The host answered. Returns the verdict when the items leave the bag (counted or another report counts), or
    /// null when the report keeps waiting (the host could not count it yet, or the verdict is unknown).
    /// </summary>
    public LootVerdict? Acknowledge(uint mob, LootVerdict verdict, float now)
    {
        if (!_pending.TryGetValue(mob, out var p)) return null;
        if (p.State.Acknowledge(verdict, now) != LootReportAction.Drain) return null;
        _pending.Remove(mob);
        Run(p.Drain);
        Run(() => GroupLoot.TidyBag(p.Bag));
        return verdict;
    }

    /// <summary>Ask again for reports that are due; after the last try the items stay in the bag.</summary>
    public void Tick(float now, Action<byte[]> resend)
    {
        if (_pending.Count == 0) return;
        List<uint> due = null;
        foreach (var kv in _pending) if (kv.Value.State.IsDue(now)) (due ??= new()).Add(kv.Key);
        if (due == null) return;
        foreach (var mob in due)
        {
            var p = _pending[mob];
            switch (p.State.Tick(now))
            {
                case LootReportAction.Resend:
                    resend(p.Payload);
                    break;
                case LootReportAction.Release:
                    _pending.Remove(mob);
                    Run(p.Release);
                    Plugin.ModLog.LogWarning($"Group loot: no answer for mob {mob:x8}, its valuable items stay in the bag");
                    break;
            }
        }
    }

    /// <summary>Session over: nobody answers any more, so the items stay in the bag.</summary>
    public void ReleaseAll()
    {
        foreach (var p in _pending.Values) Run(p.Release);
        _pending.Clear();
    }

    private static void Run(Action action)
    {
        try { action?.Invoke(); } catch (Exception exception) { Safe.Warn("Group loot bag", exception); } // the bag may be gone already
    }
}
