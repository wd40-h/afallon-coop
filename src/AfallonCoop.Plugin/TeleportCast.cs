using System;
using BLINK.RPGBuilder.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AfallonCoop.Plugin;

/// <summary>
/// A cast bar for being moved to another player (a summon, "travel to"): the move happens when it is full. Standing
/// still is part of the cast, as for the game's own: moving or taking damage stops it, so does death. Its length is a
/// setting (0 = at once, as before).
/// </summary>
internal static class TeleportCast
{
    private const float Width = 420f, Height = 26f;
    private const float MoveLimit = 1f; // metres from where it started

    private static GameObject _root;
    private static RectTransform _fill;
    private static TextMeshProUGUI _label;

    private static Action _done, _cancelled;
    private static string _text = "", _scene = "";
    private static float _start, _length, _health;
    private static Vector3 _from;
    private static PlayerCombatEntity _player; // the entity it started on (a reload or respawn makes a new one)

    public static bool Active => _done != null;

    /// <summary>Start the cast; <paramref name="done"/> runs when it is full, <paramref name="cancelled"/> if it is stopped.</summary>
    public static void Begin(string text, Action done, Action cancelled = null)
    {
        // A new cast replaces the old one: let it put its own state back, without a message (the player chose this cast).
        var replaced = _cancelled;
        Clear();
        replaced?.Invoke();

        var me = GameInfo.Player;
        float seconds = Plugin.CfgTeleportCast.Value;
        if (me == null || seconds <= 0.05f) { done(); return; }
        _text = text; _done = done; _cancelled = cancelled;
        _start = Time.time; _length = seconds; // scaled: a paused game pauses the bar, as it does a skill's
        _from = me.transform.position; _health = Health(me); _scene = GameInfo.SceneName; _player = me;
        if (_fill != null) _fill.sizeDelta = new Vector2(0f, Height);
        if (_label != null) _label.text = $"{text}  {seconds:0.0}s";
        if (Ensure()) _root.SetActive(true);
    }

    public static void Update()
    {
        if (!Active) return;
        var me = GameInfo.Player;
        string stop = me == null || GameInfo.PlayerDead ? "you cannot cast now"
            : me != _player ? "you left the area" // a reload or respawn swapped the player under us
            : GameInfo.SceneName != _scene ? "you left the area" // (the frame does not run while a scene loads)
            : Vector3.Distance(me.transform.position, _from) > MoveLimit ? "you moved"
            : Health(me) < _health - 0.5f ? "you were hurt" : null;
        if (stop != null) { Stop(stop); return; }
        _health = Math.Max(_health, Health(me)); // healed: the next loss is measured from there

        float elapsed = Time.time - _start;
        if (elapsed >= _length)
        {
            var done = _done;
            Clear();
            done();
            return;
        }
        if (_root == null)
        {
            if (!Ensure()) return; // no font yet: retry next frame, but the cast still counts down
            _root.SetActive(true);
        }
        _fill.sizeDelta = new Vector2(Width * Mathf.Clamp01(elapsed / _length), Height);
        _label.text = $"{_text}  {Math.Max(0f, _length - elapsed):0.0}s";
    }

    /// <summary>Stop it with a word to the player (its own owner knows when: a new cast, a scene change).</summary>
    public static void Stop(string why)
    {
        if (!Active) return;
        var cancelled = _cancelled;
        Clear();
        Hud.Notify($"Cancelled: {why}");
        cancelled?.Invoke();
    }

    public static void Reset() => Clear();

    private static void Clear()
    {
        _done = null; _cancelled = null; _player = null;
        if (_root != null) _root.SetActive(false);
    }

    private static float Health(CombatEntity me)
    {
        try { return CombatUtilities.GetCurrentStatValue(me, MobSync.HealthStat); } catch { return 0f; }
    }

    private static bool Ensure()
    {
        if (_root != null) return true;
        if (UiKit.Font == null)
        {
            var any = Object.FindObjectOfType<TextMeshProUGUI>();
            if (any == null) return false;
            UiKit.Font = any.font;
        }
        _root = new GameObject("AfCoop_CastBar");
        Object.DontDestroyOnLoad(_root);
        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20; // over the action bars
        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var back = Bar("AfCoop_CastBack", _root.transform, new Color(0f, 0f, 0f, 0.65f), centered: true);
        back.sizeDelta = new Vector2(Width + 6f, Height + 6f);
        back.anchoredPosition = new Vector2(0f, 250f);
        _fill = Bar("AfCoop_CastFill", back, new Color(0.95f, 0.75f, 0.2f, 0.95f), centered: false);
        _fill.anchoredPosition = new Vector2(3f, 0f);
        _fill.sizeDelta = new Vector2(0f, Height);
        _label = UiKit.Text(back, "", 16, Color.white, TextAlignmentOptions.Center);
        var r = UiKit.Rect(_label);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        return true;
    }

    private static RectTransform Bar(string name, Transform parent, Color color, bool centered)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        var rect = go.GetComponent<RectTransform>();
        // the backdrop is centred low on the screen; the fill grows from its left edge
        rect.anchorMin = rect.anchorMax = centered ? new Vector2(0.5f, 0f) : new Vector2(0f, 0.5f);
        rect.pivot = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 0.5f);
        return rect;
    }

}
