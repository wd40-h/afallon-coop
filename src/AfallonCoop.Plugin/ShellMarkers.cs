using System;
using BLINK.RPGBuilder.Combat;
using SickscoreGames.HUDNavigationSystem;
using UnityEngine;

namespace AfallonCoop.Plugin;

/// <summary>
/// A shell is built from an adventurer NPC, so it can carry the NPC's map marker: other players then show on the
/// map, minimap, radar and compass with the NPC's icon instead of the player's. Give the shell the local player's
/// marker when the game has one (its icon and visibility rules), else hide the inherited NPC marker.
/// </summary>
internal static class ShellMarkers
{
    public static void Configure(MobCombatEntity shell)
    {
        if (shell == null) return;
        try
        {
            var elements = shell.GetComponentsInChildren<HUDNavigationElement>(true);
            if (elements == null || elements.Length == 0) return;
            var player = PlayerElement();
            foreach (var el in elements)
            {
                if (el == null) continue;
                if (player != null)
                {
                    el.Settings = player.Settings;
                    el.Prefabs = player.Prefabs;
                    el.hideInRadar = player.hideInRadar;
                    el.hideInCompassBar = player.hideInCompassBar;
                    el.showIndicator = player.showIndicator;
                    el.showOffscreenIndicator = player.showOffscreenIndicator;
                    el.hideInMinimap = player.hideInMinimap;
                    // Re-register so the marker is built from the player's prefabs, not the NPC template's.
                    el.enabled = false;
                    el.enabled = true;
                    el.Refresh();
                }
                else
                {
                    // Nothing of the player's to copy: no marker is better than the NPC's icon.
                    el.enabled = false;
                }
            }
        }
        catch (Exception e) { Plugin.ModLog.LogWarning("Shell markers: " + e.Message); }
    }

    private static HUDNavigationElement PlayerElement()
    {
        var p = GameInfo.Player;
        if (p == null) return null;
        try { return p.GetComponentInChildren<HUDNavigationElement>(true); }
        catch { return null; }
    }
}
