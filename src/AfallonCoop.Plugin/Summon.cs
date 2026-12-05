using System;
using AfallonCoop.Protocol;
using UnityEngine;

namespace AfallonCoop.Plugin;

/// <summary>
/// Moving to a group member, from their frame's menu:
///  - "Summon": the member is asked (the game's confirmation popup) and, if they accept, comes to the summoner;
///  - "Travel to": one goes to the member at once.
/// The destination is the member's place (scene, with the group's dungeon instance) and spot, sent by whoever is there.
/// Same scene: a teleport; another scene: the game loads it and the character is put on the spot once there
/// (<see cref="Dungeons.GoTo"/>).
/// </summary>
internal static class Summon
{
    public const byte Kind = (byte)WorldKind.Summon;
    private const byte OpSummon = 1, OpWhere = 2, OpHere = 3;
    private static readonly NetWriter Writer = new();

    /// <summary>A player of this session (a group member, a friend): the summoned one still says yes or no.</summary>
    private static bool InMyGroup(byte player)
    {
        var s = CoopManager.Session;
        return s != null && player != s.LocalId && s.Players.ContainsKey(player);
    }

    /// <summary>
    /// Neither the dead move nor a corpse is a destination. Without this, a death deep in a dungeon instance could be
    /// skipped: the dead travel to a living member further in, or the living travel/summon to the corpse at the boss.
    /// </summary>
    private static bool CanTeleport(byte player, out string why)
    {
        if (GameInfo.PlayerDead) { why = "you are dead"; return false; }
        if (Puppets.IsDead(player)) { why = $"{Groups.Name(player)} is dead"; return false; }
        why = null;
        return true;
    }

    /// <summary>
    /// A dungeon, battleground or challenge/event is an instance. Teleporting into one would skip its timer, waves,
    /// boss or death rules, so a player who died and came back could rejoin a living member and still complete a timed
    /// event. Open-world travel is fine.
    /// </summary>
    private static bool InstanceAllows(string place, string subject, out string why)
    {
        if (!Dungeons.IsInstancePlace(place)) { why = null; return true; }
        why = $"{subject} inside a dungeon or event";
        return false;
    }

    private static void Header(byte op, byte to) { Writer.Reset(); Writer.U8(Kind); Writer.U8(op); Writer.U8(to); }

    private static void WriteHere()
    {
        var me = GameInfo.Player;
        var p = me != null ? me.transform.position : Vector3.zero;
        Writer.Str(Dungeons.Place); Writer.F32(p.x); Writer.F32(p.y); Writer.F32(p.z);
    }

    /// <summary>Ask a member to come here.</summary>
    public static void SummonPlayer(byte player)
    {
        if (!InMyGroup(player) || GameInfo.Player == null) return;
        if (!CanTeleport(player, out var why) || !InstanceAllows(Dungeons.Place, "you are", out why))
        { Hud.Notify("Cannot summon: " + why); return; }
        Header(OpSummon, player); WriteHere();
        CoopManager.Session.SendWorld(Writer.Span);
        Hud.Notify($"Summoning {Groups.Name(player)}...");
    }

    /// <summary>Go to a member: ask where they are, go there when they answer.</summary>
    public static void TravelTo(byte player)
    {
        if (!InMyGroup(player)) return;
        var s = CoopManager.Session;
        string place = s != null && s.Players.TryGetValue(player, out var info) ? info.Scene : "";
        if (!CanTeleport(player, out var why) || !InstanceAllows(place, $"{Groups.Name(player)} is", out why))
        { Hud.Notify("Cannot travel: " + why); return; }
        Header(OpWhere, player);
        CoopManager.Session.SendWorld(Writer.Span);
        int gen = ++_travelGen; // a newer request makes the previous cast's cancel a no-op
        _travel = (player, Time.unscaledTime);
        _travelAt = null;
        _travelReady = false;
        // The bar runs while the answer is on its way; the move needs both (the answer says where, the bar says when).
        // With no bar (0 seconds) it is full at once.
        TeleportCast.Begin($"Travelling to {Groups.Name(player)}", () => { _travelReady = true; TryTravel(); },
            cancelled: () => { if (gen != _travelGen) return; _travel = null; _travelAt = null; _travelReady = false; });
    }

    private static bool _travelReady;
    private static (string place, Vector3 pos)? _travelAt;

    /// <summary>Go once both the bar is full and the other player has said where they are.</summary>
    private static void TryTravel()
    {
        if (!_travelReady || _travel is not { } t || _travelAt is not { } at) return;
        _travel = null; _travelAt = null;
        Go(t.player, at.place, at.pos, Groups.Name(t.player));
    }

    /// <summary>"Travel to" asked of this player: only their answer, soon, moves me (a late one would pull me out mid-fight).</summary>
    private static (byte player, float at)? _travel;
    private static int _travelGen; // tells a replaced request's cancel from the current one

    public static void Receive(byte from, ref NetReader r)
    {
        byte op = r.U8(), to = r.U8();
        var s = CoopManager.Session;
        if (s == null || to != s.LocalId || !InMyGroup(from)) return;
        switch (op)
        {
            case OpSummon:
            {
                string place = r.Str();
                var pos = new Vector3(r.F32(), r.F32(), r.F32());
                if (!CanTeleport(from, out var why) || !InstanceAllows(place, $"{Groups.Name(from)} is", out why))
                { Hud.Notify("Cannot be summoned: " + why); return; }
                string who = Groups.Name(from);
                _pending = (from, place, pos, who);
                float asked = Time.unscaledTime;
                Groups.Ask($"{who} summons you. Go there?", () => GoToSummon(from, place, pos, who, asked), () => Hud.Notify($"You declined {who}'s summon"));
                break;
            }
            case OpWhere:
                if (GameInfo.Player == null || GameInfo.PlayerDead) return; // do not invite anyone to a corpse
                Header(OpHere, from); WriteHere();
                s.SendWorld(Writer.Span);
                break;
            case OpHere:
            {
                string place = r.Str();
                var pos = new Vector3(r.F32(), r.F32(), r.F32());
                if (_travel is not { } t || t.player != from || Time.unscaledTime - t.at > 10f + Plugin.CfgTeleportCast.Value) return;
                _travelAt = (place, pos);
                TryTravel();
                break;
            }
        }
    }

    private static (byte other, string place, Vector3 pos, string who)? _pending; // the last summon shown (dev: answer without the popup)

    public static string DevAnswer()
    {
        if (_pending is not { } p) return "no summon";
        _pending = null;
        Go(p.other, p.place, p.pos, p.who);
        return "going to " + p.who;
    }

    private const float SummonStale = 30f; // a summon answered later than this no longer says where they are

    private static void GoToSummon(byte other, string place, Vector3 pos, string who, float askedAt)
    {
        if (Time.unscaledTime - askedAt <= SummonStale)
        {
            _pending = null;
            // Accepting a summon drops a "travel to" still on its way: one move is cast at a time.
            ++_travelGen; _travel = null; _travelAt = null; _travelReady = false;
            TeleportCast.Begin($"Summoned by {who}", () => Go(other, place, pos, who)); // Go looks again at what is allowed by then
            return;
        }
        _pending = null;
        Hud.Notify($"{who}'s summon is old: going to where they are now");
        TravelTo(other); // asks where they are now
    }

    private static void Go(byte other, string place, Vector3 pos, string who)
    {
        _pending = null;
        if (string.IsNullOrEmpty(place)) { Hud.Notify($"{who} is not in the world"); return; }
        // The state can have changed since the request: the dead do not move and are not a destination.
        if (!CanTeleport(other, out var why) || !InstanceAllows(place, $"{Groups.Name(other)} is", out why))
        { Hud.Notify("Cannot travel: " + why); return; }
        Plugin.ModLog.LogInfo($"Summon: to {who} at '{place}' {pos}");
        if (!Dungeons.GoTo(place, pos)) Hud.Notify($"Cannot get to {who} from here");
    }
}
