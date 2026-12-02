using System;
using System.Collections.Generic;
using MapMinimap;
using UnityEngine;

namespace AfallonCoop.Plugin;

/// <summary>
/// Other players on the big map. The game draws that map from <see cref="MapIcon"/>s (the local player's marker is
/// one of them), so each remote player gets one icon with the local player's sprite and look. The minimap, radar and
/// compass are separate and handled by <see cref="ShellMarkers"/>.
/// </summary>
internal static class MapMarkers
{
    private const float Interval = 0.25f; // the map redraws on its own timer; four moves a second is enough
    private const string IdPrefix = "afcoop.player.";

    private static readonly Dictionary<byte, MapIcon> Icons = new();
    private static readonly HashSet<byte> Seen = new();
    private static readonly List<byte> Gone = new();
    private static string _scene = "";
    private static float _next;
    private static float _nextLookup;
    private static Sprite _sprite;
    private static MapIcon _template;
    private static bool _warned;

    public static void Update()
    {
        if (!CoopManager.Connected || !GameInfo.InWorld) { Clear(); return; }
        if (Dungeons.Place != _scene) { Clear(); _scene = Dungeons.Place; }
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + Interval;

        MapManager map;
        try { map = MapManager.Get(); } catch { map = null; }
        if (map == null) { Clear(); return; }

        if (!EnsureLook()) return;

        Seen.Clear();
        foreach (var (id, pos, rot) in Puppets.Present())
        {
            Seen.Add(id);
            if (!Icons.TryGetValue(id, out var icon) || icon == null)
            {
                icon = Add(map, id, pos, rot);
                if (icon == null) continue;
                Icons[id] = icon;
            }
            else
            {
                if (icon.trans != null) icon.trans.SetPositionAndRotation(pos, rot);
                icon.RefreshPosition();
            }
        }

        Gone.Clear();
        foreach (var id in Icons.Keys) if (!Seen.Contains(id)) Gone.Add(id);
        foreach (var id in Gone) Remove(id);
    }

    /// <summary>The local player's marker: its sprite and its size/rotation rules, when the game has one.</summary>
    private static bool EnsureLook()
    {
        if (_sprite != null) return true;
        if (Time.unscaledTime < _nextLookup) return false;
        _nextLookup = Time.unscaledTime + 2f;
        try
        {
            _template = Template();
            if (_template != null && _template.icon != null) { _sprite = _template.icon; return true; }
            var overlay = Overlay();
            if (overlay != null && overlay.playerMarker != null)
            {
                var sprite = overlay.playerMarker.sprite ?? overlay.playerMarker.overrideSprite;
                if (sprite != null) { _sprite = sprite; return true; }
            }
        }
        catch (Exception e) { Plugin.ModLog.LogWarning("Map marker sprite: " + e.Message); }
        if (!_warned)
        {
            _warned = true;
            Plugin.ModLog.LogWarning("Map markers: no player marker to copy yet");
        }
        return false;
    }

    private static MapIcon Add(MapManager map, byte id, Vector3 pos, Quaternion rot)
    {
        try
        {
            var icon = map.AddIcon(IdPrefix + id, _sprite, pos, MapIconType.Default);
            if (icon == null) return null;
            icon.title = Groups.Name(id);
            icon.update_move = true;
            if (_template != null)
            {
                icon.scale = _template.scale > 0f ? _template.scale : 1f;
                icon.autoscale = _template.autoscale;
                icon.autorotate = _template.autorotate;
                icon.priority = _template.priority;
            }
            else
            {
                icon.scale = 1f;
                icon.autoscale = false;
                icon.autorotate = true;
            }
            if (icon.trans != null) icon.trans.SetPositionAndRotation(pos, rot);
            icon.RefreshPosition();
            return icon;
        }
        catch (Exception e) { Plugin.ModLog.LogWarning("Map marker: " + e.Message); return null; }
    }

    private static MapIcon Template()
    {
        try
        {
            var overlay = Overlay();
            if (overlay != null && overlay.playerSource != null) return overlay.playerSource;
            var all = MapIcon.GetAll();
            if (all != null)
                foreach (var icon in all)
                    if (icon != null && icon.type == MapIconType.Player) return icon;
        }
        catch { /* no player icon */ }
        return null;
    }

    private static MapQuestOverlay Overlay()
    {
        try
        {
            var viewer = MapUI.Get()?.viewer;
            if (viewer != null && viewer.quest_overlay != null) return viewer.quest_overlay;
        }
        catch { /* no quest overlay */ }
        try
        {
            var map = MapManager.Get();
            if (map != null && map.map_ui != null) return map.map_ui.GetComponentInChildren<MapQuestOverlay>(true);
        }
        catch { /* no quest overlay */ }
        return null;
    }

    private static void Remove(byte id)
    {
        Icons.Remove(id);
        try
        {
            var map = MapManager.Get();
            if (map != null) map.DeleteIcon(IdPrefix + id);
            else MapIcon.Delete(IdPrefix + id);
        }
        catch (Exception exception) { Safe.Warn("Map marker", exception); }
    }

    public static void Clear()
    {
        foreach (var id in new List<byte>(Icons.Keys)) Remove(id);
        Icons.Clear();
        _sprite = null; // the map UI may have been rebuilt
        _template = null;
    }
}
