using System;
using System.Collections.Generic;
using AfallonCoop.World;
using BLINK.RPGBuilder.AI;
using BLINK.RPGBuilder.Combat;
using BLINK.RPGBuilder.World;
using UnityEngine;

namespace AfallonCoop.Plugin;

/// <summary>
/// Spawners filled before the host answered (nobody else was near) and owned spawners that stayed empty. Keeps the
/// provisional claims, the empty-spawner watchdog and the early-mob cleanup out of MobSync's owner/stream code.
/// </summary>
internal static class SpawnerFill
{
    /// <summary>How much further than the spawner's own activation range another player still counts as near.</summary>
    private const float NearMargin = 50f;

    /// <summary>Spawners this machine let fill before the host answered: the answer settles them.</summary>
    private static readonly HashSet<uint> Provisional = new();
    private static readonly Dictionary<uint, SpawnerFillWatch> Watches = new();

    /// <summary>No owner yet, and no other player in the same place near enough to make the spawner active for them.</summary>
    public static bool AloneAt(NPCSpawner sp, uint key)
    {
        var s = CoopManager.Session;
        if (s == null || sp == null || s.LeaseOwner(key) != LeaseRegistry.NoOwner) return false;
        float range = sp.PlayerDistanceMax > 0f ? sp.PlayerDistanceMax + NearMargin : float.PositiveInfinity;
        var at = sp.transform.position;
        foreach (var p in s.Players.Values)
        {
            if (p.Id == s.LocalId) continue;
            if (!Puppets.TryGetPosition(p.Id, out var pos)) continue; // in another place: not near
            if ((pos - at).sqrMagnitude <= range * range) return false;
        }
        return true;
    }

    /// <summary>Remember that this machine filled the spawner before the host's answer (true when it is new).</summary>
    public static bool Claim(uint key) => Provisional.Add(key);

    /// <summary>The lease answer came: forget the provisional claim (true when there was one).</summary>
    public static bool Release(uint key) => Provisional.Remove(key);

    public static void Forget(uint key) => Watches.Remove(key);

    /// <summary>An owned, active spawner that stayed empty: fill it again a few times.</summary>
    public static void Watch(uint key, NPCSpawner sp, float now)
    {
        if (!sp.IsActive) { Watches.Remove(key); return; }
        if (!Watches.TryGetValue(key, out var w)) Watches[key] = w = new SpawnerFillWatch(now);
        if (!w.Observe(sp.IsActive, sp.CurrentNPCs?.Count ?? 0, now)) return;
        Plugin.ModLog.LogInfo($"Mob sync: spawner {key:x8} is ours and active but empty, filling it again ({w.Tries}/{SpawnerFillWatch.FillTries})");
        try { sp.Initialize(); }
        catch (Exception e) { Safe.Warn("Mob sync fill", e); }
    }

    /// <summary>Another player won a spawner that was filled here before the answer: those mobs are the owner's now.</summary>
    public static void Discard(uint key, NPCSpawner sp, Func<CombatEntity, bool> isOurs)
    {
        if (sp == null || sp.CurrentNPCs == null) return;
        try
        {
            var cur = sp.CurrentNPCs;
            int n = 0;
            for (int i = cur.Count - 1; i >= 0; i--)
            {
                var ce = cur[i];
                if (ce == null || isOurs(ce)) continue;
                cur.RemoveAt(i);
                UnityEngine.Object.Destroy(ce.gameObject);
                n++;
            }
            if (n > 0) Plugin.ModLog.LogInfo($"Mob sync: spawner {key:x8} went to another player, {n} early mobs removed here");
        }
        catch (Exception e) { Safe.Warn("Mob sync provisional", e); }
    }

    public static void Reset()
    {
        Provisional.Clear();
        Watches.Clear();
    }
}
