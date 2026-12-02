using AfallonCoop.Protocol;
using AfallonCoop.Session;
using AfallonCoop.Transport;
using Xunit;

namespace AfallonCoop.Tests;

/// <summary>
/// Who a player is across sessions. Two copies of one install (or one Steam account) can play at once, and each
/// must be a different person: friends, mail and groups are kept by these lasting keys.
/// </summary>
public class IdentityTests
{
    private static double Clock() => 0;

    private static SessionConfig Cfg(string name, string clientId, ulong steamId = 0) =>
        new() { ModVersion = "0.1", GameBuild = "B1", PlayerName = name, ClientId = clientId, SteamId = steamId };

    private static void Pump(params CoopSession[] sessions)
    {
        for (int i = 0; i < 6; i++) foreach (var s in sessions) s.Tick();
    }

    [Fact]
    public void Two_copies_of_one_install_in_a_session_get_their_own_key()
    {
        var hub = new LoopbackHub();
        var host = CoopSession.StartHost(hub.Host, Cfg("Host", "one-install"), Clock);
        var guest = CoopSession.StartClient(hub.Connect(), Cfg("Guest", "one-install"), Clock);
        Pump(host, guest);

        var keys = host.Players.Values.Select(p => p.Key).ToList();
        Assert.Equal(2, keys.Count);
        Assert.Equal(2, keys.Distinct().Count());
        Assert.All(keys, key => Assert.False(string.IsNullOrEmpty(key)));
        Assert.Equal(keys.OrderBy(k => k), guest.Players.Values.Select(p => p.Key).OrderBy(k => k));
    }

    [Fact]
    public void Two_copies_of_one_steam_account_are_kept_apart_by_their_installs()
    {
        var hub = new LoopbackHub();
        var host = CoopSession.StartHost(hub.Host, Cfg("Host", "pc-a", steamId: 42), Clock);
        var guest = CoopSession.StartClient(hub.Connect(), Cfg("Guest", "pc-b", steamId: 42), Clock);
        Pump(host, guest);

        Assert.Equal("steam:42", host.Players[host.LocalId].Key);
        Assert.Equal("client:pc-b", guest.Players[guest.LocalId].Key);
    }

    [Fact]
    public void Same_identity_ignores_the_slot_suffix_of_a_copy()
    {
        Assert.True(PlayerInfo.SameIdentity("client:abc", "client:abc#2"));
        Assert.True(PlayerInfo.SameIdentity("steam:42#2", "steam:42"));
        Assert.True(PlayerInfo.SameIdentity("client:abc#2", "client:abc#3")); // one install, twice
        Assert.False(PlayerInfo.SameIdentity("client:abc", "client:abd"));
        Assert.False(PlayerInfo.SameIdentity("client:abc", ""));
        Assert.False(PlayerInfo.SameIdentity("", "client:abc"));
    }
}
