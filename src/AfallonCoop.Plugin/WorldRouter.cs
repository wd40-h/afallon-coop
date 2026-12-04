using System.Collections.Generic;
using AfallonCoop.Protocol;

namespace AfallonCoop.Plugin;

/// <summary>
/// Routes a world payload to the module that owns its <see cref="WorldKind"/>. The mapping lives here, once, so
/// MobSync no longer has to know every feature (or keep a second list of which kinds wait for the world to load).
/// An unknown kind is logged instead of silently ignored, which makes a version mismatch visible.
/// </summary>
internal static class WorldRouter
{
    internal delegate void Handler(byte from, ref NetReader reader);

    private static readonly Dictionary<WorldKind, Handler> Handlers = new();
    private static readonly HashSet<WorldKind> Deferred = new();
    private static readonly Dictionary<WorldKind, float> HeldMaxAge = new();
    private static readonly HashSet<WorldKind> UnknownLogged = new();
    private static bool _registered;

    /// <summary>Register a handler. <paramref name="deferWhileLoading"/> keeps the payload until the world is ready.</summary>
    public static void Register(WorldKind kind, Handler handler, bool deferWhileLoading = false, float maxHeldAge = 0f)
    {
        if (Handlers.ContainsKey(kind))
            Plugin.ModLog.LogWarning($"World kind {kind} ({(byte)kind}) registered twice; the last one wins");
        Handlers[kind] = handler;
        if (deferWhileLoading) Deferred.Add(kind);
        if (maxHeldAge > 0f) HeldMaxAge[kind] = maxHeldAge;
    }

    /// <summary>How long a held payload of this kind stays worth handling (seconds); 0 = always.</summary>
    public static float MaxHeldAge(WorldKind kind) => HeldMaxAge.TryGetValue(kind, out var age) ? age : 0f;

    /// <summary>Whether this kind is held while the world loads (trade, mail, auction... must not be lost).</summary>
    public static bool ShouldDefer(WorldKind kind) => Deferred.Contains(kind);

    public static void Dispatch(byte from, WorldKind kind, ref NetReader reader)
    {
        if (Handlers.TryGetValue(kind, out var handler)) { handler(from, ref reader); return; }
        if (UnknownLogged.Add(kind))
            Plugin.ModLog.LogWarning($"Unknown world kind {(byte)kind} from player {from} (version mismatch?)");
    }

    /// <summary>The one place that maps each <see cref="WorldKind"/> to its module.</summary>
    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;

        // Mob/state sync
        Register(WorldKind.MobState, MobSync.ReceiveStates);
        Register(WorldKind.MobGone, MobSync.ReceiveGone);
        Register(WorldKind.MobHit, MobSync.ReceiveHit);
        Register(WorldKind.MobDied, MobSync.ReceiveDied, deferWhileLoading: true, maxHeldAge: 20f); // the kill's credit
        Register(WorldKind.PlayerHit, MobSync.ReceivePlayerHit);
        Register(WorldKind.MobHeal, MobSync.ReceiveHeal);
        Register(WorldKind.MobResurrect, MobSync.ReceiveResurrect);
        Register(WorldKind.MobRecruited, MobSync.ReceiveRecruited);
        Register(WorldKind.EffectToPlayer, (byte f, ref NetReader r) => StateSync.Receive(f, StateSync.KindToPlayer, ref r));
        Register(WorldKind.EffectToOwner, (byte f, ref NetReader r) => StateSync.Receive(f, StateSync.KindToOwner, ref r));
        Register(WorldKind.MobAdd, (byte f, ref NetReader r) => StateSync.Receive(f, StateSync.KindMobAdd, ref r));
        Register(WorldKind.MobEnd, (byte f, ref NetReader r) => StateSync.Receive(f, StateSync.KindMobEnd, ref r));
        Register(WorldKind.PlayerState, (byte f, ref NetReader r) => StateSync.Receive(f, StateSync.KindPlayerStates, ref r));
        Register(WorldKind.MobStateStream, (byte f, ref NetReader r) => StateSync.Receive(f, StateSync.KindMobStates, ref r));

        // Feature modules. The deferred ones are payloads that must survive a loading screen.
        Register(WorldKind.WorldClock, WorldClock.Receive);
        Register(WorldKind.Trade, Trade.Receive, deferWhileLoading: true);
        Register(WorldKind.Summon, Summon.Receive, deferWhileLoading: true, maxHeldAge: 30f);
        Register(WorldKind.Inspect, Inspect.Receive);
        Register(WorldKind.Duel, Duel.Receive, deferWhileLoading: true, maxHeldAge: 20f);
        Register(WorldKind.GroupLoot, GroupLoot.Receive, deferWhileLoading: true);
        Register(WorldKind.Meter, MeterSync.Receive);
        Register(WorldKind.Auction, AuctionSync.Receive, deferWhileLoading: true);
        Register(WorldKind.Corruption, Corruption.Receive);
        Register(WorldKind.WorldRules, WorldRules.Receive);
        Register(WorldKind.WorldQuests, WorldQuests.Receive);
        Register(WorldKind.Housing, Housing.Receive, deferWhileLoading: true);
        Register(WorldKind.Boss, BossSync.Receive);
        Register(WorldKind.BossHitEffect, BossSync.ReceiveHitEffect);
        Register(WorldKind.BossPhase, BossPhases.ReceivePhase);
        Register(WorldKind.BossForce, BossPhases.ReceiveForce);
        Register(WorldKind.BossChannel, BossPhases.ReceiveChannel);
        Register(WorldKind.BossHeroic, BossPhases.ReceiveHeroic);
        Register(WorldKind.Flight, FlightVisual.Receive);
        Register(WorldKind.PlayerActions, PlayerActions.Receive);
        Register(WorldKind.QuestShare, QuestShare.Receive, deferWhileLoading: true, maxHeldAge: 60f);
        Register(WorldKind.Challenges, Challenges.Receive);
        Register(WorldKind.Mail, Mail.Receive, deferWhileLoading: true);
        Register(WorldKind.Battlegrounds, Battlegrounds.Receive);
        Register(WorldKind.ShellStats, ShellStats.Receive);

#if DEBUG // a new kind that was never wired is a silent drop in release; say so in dev
        foreach (WorldKind kind in System.Enum.GetValues(typeof(WorldKind)))
            if (!Handlers.ContainsKey(kind)) Plugin.ModLog.LogWarning($"World kind {kind} ({(byte)kind}) has no handler");
#endif
    }
}
