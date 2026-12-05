using System;
using System.Collections.Generic;
using HarmonyLib;

namespace AfallonCoop.Plugin;

/// <summary>
/// The plugin's systems, in the order they run. CoopManager drives this registry instead of listing every module in
/// Update, LateUpdate and Leave; <see cref="RegisterAll"/> is the one composition root.
/// </summary>
internal static class CoopModules
{
    private readonly struct Entry
    {
        public readonly string Name;
        public readonly Action Run;
        public readonly bool ConnectedOnly;
        public readonly bool NeedsWorld;

        public Entry(string name, Action run, bool connectedOnly, bool needsWorld)
        {
            Name = name; Run = run; ConnectedOnly = connectedOnly; NeedsWorld = needsWorld;
        }
    }

    private static readonly List<Entry> Frame = new();
    private static readonly List<Entry> Late = new();
    private static readonly List<Action> ResetBeforeSession = new();
    private static readonly List<Action> ResetAfterSession = new();
    private static readonly List<(string Name, Action<byte> Run)> PlayerLeft = new();
    private static readonly List<(string Name, Action<Harmony> Install)> Installs = new();
    private static bool _registered;

    private static void AddFrame(string name, Action run, bool connectedOnly = false, bool needsWorld = false)
        => Frame.Add(new Entry(name, run, connectedOnly, needsWorld));

    private static void AddLate(string name, Action run) => Late.Add(new Entry(name, run, false, false));
    private static void AddPlayerLeft(string name, Action<byte> run) => PlayerLeft.Add((name, run));

    public static void RunFrame(bool connected, bool inWorld)
    {
        foreach (var e in Frame)
        {
            if (e.ConnectedOnly && !connected) continue;
            if (e.NeedsWorld && !inWorld) continue;
            Prof.Run(e.Name, e.Run);
        }
    }

    public static void RunLate()
    {
        foreach (var e in Late) Prof.Run(e.Name, e.Run);
    }

    public static void ResetBeforeLeavingSession() { foreach (var reset in ResetBeforeSession) reset(); }
    public static void ResetAfterLeavingSession() { foreach (var reset in ResetAfterSession) reset(); }

    /// <summary>Tell every module that owns per-player state that a player left (their number will be reused).</summary>
    public static void RunPlayerLeft(byte player)
    {
        foreach (var (name, run) in PlayerLeft) Prof.Run(name, () => run(player));
    }

    public static void InstallAll(Harmony harmony)
    {
        foreach (var (name, install) in Installs)
        {
            try { install(harmony); }
            catch (Exception e) { Plugin.ModLog.LogError(name + " failed to install: " + e); }
        }
    }

    /// <summary>Fill the lists once. Order matters: it is the order the systems ran in before this registry.</summary>
    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;

        // ---- per frame ----
        AddFrame("pause", PauseController.Update);
        AddFrame("playersync", () => PlayerSync.Update(CoopManager.Session, CoopManager.Now), connectedOnly: true);
        AddFrame("puppets.update", () => Puppets.Update(CoopManager.Now));
        AddFrame("fx.play", FxSync.Update);
        AddFrame("mirror", VisualMirror.Update, connectedOnly: true);
        AddFrame("groups", Groups.Update, connectedOnly: true);
        AddFrame("finder", GroupFinder.Update, connectedOnly: true);
        AddFrame("states", StateSync.Update, connectedOnly: true);
        AddFrame("shell stats", ShellStats.Update, connectedOnly: true);
        AddFrame("battlegrounds", Battlegrounds.Update, connectedOnly: true);
        AddFrame("clock", WorldClock.Update, connectedOnly: true);
        AddFrame("weather", WorldClock.FollowEcosystems, connectedOnly: true);
        AddFrame("trade", Trade.Update, connectedOnly: true);
        AddFrame("loot", GroupLoot.Update, connectedOnly: true);
        AddFrame("meter", MeterSync.Update, connectedOnly: true);
        AddFrame("friends", Friends.Update, connectedOnly: true);
        AddFrame("auction", AuctionSync.Update, connectedOnly: true);
        AddFrame("corruption", Corruption.Update, connectedOnly: true);
        AddFrame("challenges", Challenges.Update, connectedOnly: true);
        AddFrame("rules", WorldRules.Update);
        AddFrame("world quests", WorldQuests.Update, connectedOnly: true);
        AddFrame("houses", Housing.Update, connectedOnly: true);
        AddFrame("boss phases", BossPhases.Update, connectedOnly: true);
        AddFrame("flights", FlightVisual.Update);
        AddFrame("player actions", PlayerActions.Update);
        AddFrame("inspect", Inspect.Update, connectedOnly: true);
        AddFrame("dungeons", Dungeons.Update, connectedOnly: true);
        AddFrame("mounts", MountVisual.Tick, connectedOnly: true);
        AddFrame("group.panel", GroupPanel.Update);
        AddFrame("mobs", () => MobSync.Update(CoopManager.Now));
        AddFrame("fx.prewarm", FxPrewarm.Update);
        AddFrame("indexes", () => { AssetIndex.BuildIfNeeded(); EntryIndex.BuildIfNeeded(); },
            connectedOnly: true, needsWorld: true);
        AddFrame("menu", MainMenuUI.Update);
        AddFrame("teleport cast", TeleportCast.Update, connectedOnly: true, needsWorld: true);
        AddFrame("hud", Hud.Update);
#if DEBUG // F6/F7/F8 and the test scripts' command file
        AddFrame("devtools", DevTools.Update);
        AddFrame("devbridge", DevBridge.Update);
#endif

        // ---- after the frame ----
        AddLate("puppets", () => Puppets.LateUpdate(CoopManager.Now));
        AddLate("mirror.late", VisualMirror.LateUpdate);
        AddLate("mobs.late", () => MobSync.LateUpdate(CoopManager.Now));
        AddLate("shells", PlayerShells.LateUpdate);
        AddLate("map markers", MapMarkers.Update);
        AddLate("riders", PlayerActions.LateUpdate);
        AddLate("flights.late", FlightVisual.LateUpdate);
        AddLate("hud.labels", Hud.LateUpdate);

        // ---- leaving the session ----
        // The first group needs the session (names) and the shells; the second only the game objects.
        ResetBeforeSession.Add(Trade.Reset);
        ResetBeforeSession.Add(GroupLoot.Reset);
        ResetBeforeSession.Add(GroupFinder.Reset);
        ResetBeforeSession.Add(FxSync.Reset);
        ResetAfterSession.Add(Puppets.Clear);
        ResetAfterSession.Add(VisualMirror.Clear);
        ResetAfterSession.Add(MobSync.Reset);
        ResetAfterSession.Add(PlayerShells.Clear);
        ResetAfterSession.Add(MapMarkers.Clear);
        ResetAfterSession.Add(ShellStats.Reset);
        ResetAfterSession.Add(Dungeons.Reset);
        ResetAfterSession.Add(WorldClock.Reset);
        ResetAfterSession.Add(AuctionSync.Reset);
        ResetAfterSession.Add(Friends.Reset);
        ResetAfterSession.Add(TeleportCast.Reset);

        // ---- a player left (the number is handed out again) ----
        AddPlayerLeft("battlegrounds", Battlegrounds.OnPlayerLeft);
        AddPlayerLeft("mobs", MobSync.OnPlayerLeft);
        AddPlayerLeft("trade", Trade.OnPlayerLeft);
        AddPlayerLeft("shell stats", ShellStats.OnPlayerLeft);
        AddPlayerLeft("duel", Duel.OnPlayerLeft);
        AddPlayerLeft("state sync", StateSync.OnPlayerLeft);
        AddPlayerLeft("loot", GroupLoot.OnPlayerLeft);

        // ---- Harmony patches ----
        AddInstall("Chat bridge", ChatBridge.Install);
        AddInstall("Fx sync", FxSync.Install);
        AddInstall("Player shells", PlayerShells.Install);
        AddInstall("State sync", StateSync.Install);
        AddInstall("Mob sync", MobSync.Install);
        AddInstall("Visual mirror", VisualMirror.Install);
        AddInstall("Group frames", GroupFrames.Install);
        AddInstall("Groups", Groups.Install);
        AddInstall("Enter world gate", EnterWorldGate.Install);
#if DEBUG
        AddInstall("Game action trace", DevGameActions.Install);
#endif
        AddInstall("Group finder", GroupFinder.Install);
        AddInstall("Trade", Trade.Install);
        AddInstall("Inspect", Inspect.Install);
        AddInstall("Battlegrounds", Battlegrounds.Install);
        AddInstall("Battleground test arena", BattlegroundTestArena.Install);
        AddInstall("Duel", Duel.Install);
        AddInstall("Group loot", GroupLoot.Install);
        AddInstall("Meter sync", MeterSync.Install);
        AddInstall("Friends", Friends.Install);
        AddInstall("Auction sync", AuctionSync.Install);
        AddInstall("Corruption", Corruption.Install);
        AddInstall("Mail", Mail.Install);
        AddInstall("World random", WorldRandom.Install);
        AddInstall("World rules", WorldRules.Install);
        AddInstall("World quests", WorldQuests.Install);
        AddInstall("Housing", Housing.Install);
        AddInstall("Quest share", QuestShare.Install);
        AddInstall("Player actions", PlayerActions.Install);
        AddInstall("Flight visual", FlightVisual.Install);
        AddInstall("Boss phases", BossPhases.Install);
        AddInstall("Boss sync", BossSync.Install);
#if DEBUG // traces and the dev bridge's tools: dev builds only (the hooks sit on hot combat calls)
        AddInstall("Boss trace", h => h.PatchAll(typeof(BossTrace.Patches)));
        AddInstall("Cast trace", DevCastTrace.Install);
#endif
    }

    private static void AddInstall(string name, Action<Harmony> install) => Installs.Add((name, install));
}
