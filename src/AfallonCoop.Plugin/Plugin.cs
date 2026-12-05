using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace AfallonCoop.Plugin;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "afallon.coop";
    public const string Name = "AfallonCoop";
    public const string Version = "0.16.7.11";

    internal static ManualLogSource ModLog;
    internal static string Dir;

    internal static ConfigEntry<string> CfgPlayerName;
    internal static ConfigEntry<int> CfgPort;
    internal static ConfigEntry<uint> CfgSteamAppId;
    internal static ConfigEntry<int> CfgSendRate;
    internal static ConfigEntry<string> CfgLastAddress;
    internal static ConfigEntry<string> CfgHostPassword, CfgJoinPassword;
    internal static ConfigEntry<bool> CfgShowDebug;
    internal static ConfigEntry<float> CfgTeleportCast;
    internal static ConfigEntry<string> CfgClientId;
    internal static ConfigEntry<bool> CfgStealthTranslucent;
    internal static ConfigEntry<int> CfgSimPing, CfgSimJitter;
    internal static ConfigEntry<double> CfgSimLoss;
    internal static ConfigEntry<float> CfgStealthOpacity;

    public override void Load()
    {
        ModLog = Log;
        Dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        CfgPlayerName = Config.Bind("General", "PlayerName", "",
            "Name shown to other players. Empty = your Steam name (or Windows user name without Steam).");
        CfgPort = Config.Bind("Network", "Port", Transport.LiteNetTransport.DefaultPort,
            "UDP port for LAN / direct IP hosting. Others connect to <your ip>:<port>.");
        CfgSteamAppId = Config.Bind("Network", "SteamAppId", 2597810u,
            "App id used for Steam lobbies when the game was NOT started from Steam. 2597810 = Afallon, 480 = Spacewar fallback.");
        CfgSendRate = Config.Bind("Network", "SendRate", 15, "Movement updates per second (10-30).");
        CfgLastAddress = Config.Bind("Network", "LastAddress", "", "Last address you joined (remembered for convenience).");
        CfgHostPassword = Config.Bind("Network", "HostPassword", "", "When you host: players must enter it to join. Empty = anyone you invite or who finds the game.");
        CfgJoinPassword = Config.Bind("Network", "JoinPassword", "", "When you join: the host's password, if it has one.");
        CfgShowDebug = Config.Bind("General", "ShowDebug", false, "Show the co-op status line (players, ping, traffic) in the corner. Also in Esc > CO-OP INFO.");
        CfgTeleportCast = Config.Bind("General", "TeleportCastSeconds", 3f, new ConfigDescription("Seconds of the cast bar before a summon or 'travel to' moves you (moving or being hurt stops it). 0 = move at once.", new AcceptableValueRange<float>(0f, 15f)));
        CfgClientId = Config.Bind("Network", "ClientId", "", "This install's own id, made automatically: lets a host recognise you when you reconnect (LAN/IP). Do not copy it to another PC.");
        CfgSimPing = Config.Bind("Testing", "SimulatedPingMs", 0, "Imitate a slower network: extra round-trip time in ms (set on both machines). 0 = off.");
        CfgSimJitter = Config.Bind("Testing", "SimulatedJitterMs", 0, "Imitated random extra delay per packet, ms.");
        CfgSimLoss = Config.Bind("Testing", "SimulatedLossPercent", 0.0, "Imitated packet loss, percent (reliable packets arrive late instead).");
        CfgStealthTranslucent = Config.Bind("Visuals", "StealthTranslucent", false,
            "EXPERIMENTAL: show allies in stealth semi-transparent. Armor layers are lost while translucent (the game has no transparent character shader).");
        CfgStealthOpacity = Config.Bind("Visuals", "StealthOpacity", 0.35f, "Opacity of an ally in stealth (0.1-0.9).");

        // steam_api64.dll lives next to this plugin, not next to the game exe.
        NativeLibrary.SetDllImportResolver(typeof(Steamworks.SteamAPI).Assembly, (name, asm, path) =>
        {
            if (name.StartsWith("steam_api", StringComparison.OrdinalIgnoreCase))
            {
                var p = Path.Combine(Dir, "steam_api64.dll");
                if (File.Exists(p)) return NativeLibrary.Load(p);
            }
            return IntPtr.Zero;
        });

        RunInBackground();

        var harmony = new HarmonyLib.Harmony(Guid);
        CoopModules.RegisterAll();
        WorldRouter.RegisterAll();
        CoopModules.InstallAll(harmony);

        ClassInjector.RegisterTypeInIl2Cpp<CoopRuntime>();
        AddComponent<CoopRuntime>();
        ModLog.LogInfo($"{Name} {Version} loaded. Game build {GameInfo.BuildGuid}, pid {System.Diagnostics.Process.GetCurrentProcess().Id}");
    }

    private delegate void SetBoolICall(bool value);

    /// <summary>Keep simulating and sending while unfocused (two copies on one PC, alt-tab). The managed setter is stripped.</summary>
    private static void RunInBackground()
    {
        try
        {
            var set = IL2CPP.ResolveICall<SetBoolICall>("UnityEngine.Application::set_runInBackground");
            set(true);
            ModLog.LogInfo("runInBackground = true");
        }
        catch (Exception e) { ModLog.LogWarning("Could not enable runInBackground: " + e.Message); }
    }
}

/// <summary>The one Unity object the mod owns. Everything is driven from its Update.</summary>
public class CoopRuntime : MonoBehaviour
{
    public CoopRuntime(IntPtr ptr) : base(ptr) { }

    private void Update() => Safe.Run(CoopManager.Update);
    private void LateUpdate() => Safe.Run(CoopManager.LateUpdate);
    private void OnApplicationQuit() => Safe.Run(CoopManager.Shutdown);
}

/// <summary>
/// Never let a mod exception escape into the game loop. Each distinct failure is logged at most every 2 s, so one
/// noisy subsystem cannot hide a different one (the old single timer did exactly that).
/// </summary>
internal static class Safe
{
    private const float RepeatAfter = 2f;
    private const int MaxRemembered = 64;
    private static readonly Dictionary<string, float> LastLog = new();

    public static void Run(Action a)
    {
        try { a(); }
        catch (Exception e)
        {
            if (!ShouldLog(e.GetType().Name + ": " + e.Message)) return;
            Plugin.ModLog.LogError(e);
        }
    }

    /// <summary>
    /// A caught failure that leaves co-op state or data behind: logged as a warning, throttled like <see cref="Run"/>.
    /// For failures that are expected (an optional game object, a UI that is closing) use a plain
    /// <c>catch { /* reason */ }</c> instead, so this stays a signal.
    /// </summary>
    public static void Warn(string context, Exception e)
    {
        string message = context + ": " + e.GetType().Name + ": " + e.Message;
        if (!ShouldLog(message)) return;
        Plugin.ModLog.LogWarning(context + ": " + e.Message);
    }

    private static bool ShouldLog(string key)
    {
        float now = Time.unscaledTime;
        if (LastLog.TryGetValue(key, out var at) && now - at < RepeatAfter) return false;
        if (LastLog.Count >= MaxRemembered) LastLog.Clear();
        LastLog[key] = now;
        return true;
    }
}
