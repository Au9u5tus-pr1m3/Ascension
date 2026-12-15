using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>
/// Always-on layer: the top status bar, Atlas's subtitles, event toasts and the "bridge needs you" banner.
/// It also feeds <see cref="SessionLog"/>, because it is the one UI node that lives for the whole session.
/// </summary>
public partial class Hud : CanvasLayer
{
    private const int MaxToasts = 5;
    /// <summary>Top of the slim strip between the status bar and an open panel's frame (see PanelHost.FrameTop).</summary>
    private const float StripTop = 38;

    /// <summary>The live HUD, for other UI that wants to show a toast.</summary>
    public static Hud? Instance { get; private set; }

    private Control _root = null!;
    private PanelContainer _bar = null!;
    private Label _fleet = null!, _date = null!, _knowledge = null!, _samples = null!, _materials = null!, _fuel = null!;
    private Label _phase = null!, _threat = null!, _research = null!, _hours = null!, _speed = null!, _hint = null!;
    private HBoxContainer _expedition = null!;
    private readonly ProgressBar[] _phaseBars = new ProgressBar[5];

    private PanelContainer _subtitle = null!;
    private Label _subtitleText = null!, _subtitleHint = null!;
    private readonly Queue<string> _lines = new();
    private double _lineLeft, _lineTotal;
    private bool _lineShowing;
    private bool _subtitleWide;

    private VBoxContainer _toasts = null!;
    private HBoxContainer _toastStrip = null!;
    private bool _stripMode;
    private readonly Queue<(string Text, Color Colour)> _toastQueue = new();
    private readonly List<(Control Node, double Left)> _toastLive = new();

    private PanelContainer _banner = null!;
    private Label _bannerText = null!;
    private PanelContainer _bannerSlim = null!;
    private Label _bannerSlimText = null!;
    private Button _gear = null!;
    private double _pulse;

    public override void _Ready()
    {
        Layer = 20;
        Instance = this;
        SessionLog.StartLedger();
        G.Session.EventRaised += SessionLog.LedgerEvent;
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = UiKit.Theme };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        BuildBar();
        BuildToasts();
        BuildBanner();
        BuildSubtitle();

        _hint = UiKit.Dim("", 13);
        _hint.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        _hint.GrowVertical = Control.GrowDirection.Begin;
        _hint.OffsetLeft = 14; _hint.OffsetBottom = -8; _hint.OffsetTop = -28;
        _hint.MouseFilter = Control.MouseFilterEnum.Ignore;
        _root.AddChild(_hint);

        G.AtlasSaid += OnAtlasSaid;
        G.CoreEvent += OnCoreEvent;

        if (G.Session.OfflineSecondsApplied > 1)
            Toast($"While you were away the lab kept working for {UiKit.Duration(G.Session.OfflineSecondsApplied)}.", G.ColdGreen);

        if (DebugHooks.Wanted) AddChild(new DebugHooks { Name = "DebugHooks" });
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        G.Session.EventRaised -= SessionLog.LedgerEvent;
        G.AtlasSaid -= OnAtlasSaid;
        G.CoreEvent -= OnCoreEvent;
    }

    // ------------------------------------------------------------------ building

    private void BuildBar()
    {
        var style = new StyleBoxFlat { BgColor = new Color(G.PanelBg, 0.96f), BorderColor = G.PanelEdge };
        style.BorderWidthBottom = 1;
        style.ContentMarginLeft = 14; style.ContentMarginRight = 14; style.ContentMarginTop = 4; style.ContentMarginBottom = 4;
        _bar = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _bar.AddThemeStyleboxOverride("panel", style);
        _bar.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _bar.OffsetBottom = 34;
        _root.AddChild(_bar);

        var row = UiKit.H(14);
        row.MouseFilter = Control.MouseFilterEnum.Ignore;
        _bar.AddChild(row);

        _fleet = UiKit.Text("", 15, G.Bronze);
        _fleet.ClipText = true;
        _fleet.CustomMinimumSize = new Vector2(190, 0);
        row.AddChild(_fleet);
        _date = UiKit.Text("", 14, G.Text);
        _date.CustomMinimumSize = new Vector2(130, 0);
        row.AddChild(_date);

        _knowledge = Stat(row, "Knowledge", 58);
        _samples = Stat(row, "Life samples", 34);
        _materials = Stat(row, "Materials", 46);
        _fuel = Stat(row, "Fuel", 46);

        _expedition = UiKit.H(5);
        _expedition.MouseFilter = Control.MouseFilterEnum.Ignore;
        _phase = UiKit.Text("", 14, G.ColdGreen);
        _expedition.AddChild(_phase);
        for (int i = 0; i < 5; i++)
        {
            _phaseBars[i] = UiKit.Bar(G.ColdGreen, 8, 22);
            _expedition.AddChild(_phaseBars[i]);
        }
        _threat = UiKit.Text("", 14, G.ColdGreen);
        _expedition.AddChild(_threat);
        row.AddChild(_expedition);

        row.AddChild(UiKit.Spacer(expand: true));
        _speed = UiKit.Text("", 13, G.Warn);
        row.AddChild(_speed);
        _research = UiKit.Text("", 14, G.TextDim);
        row.AddChild(_research);
        _hours = UiKit.Text("", 14, G.TextDim);
        row.AddChild(_hours);
        _gear = UiKit.Btn("Settings", () => G.OpenPanel("settings"), null, 12);
        _gear.TooltipText = "Settings (Esc)";
        _gear.CustomMinimumSize = new Vector2(0, 24);
        _gear.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(_gear);
    }

    private static Label Stat(HBoxContainer row, string name, float valueWidth)
    {
        var pair = UiKit.H(5);
        pair.MouseFilter = Control.MouseFilterEnum.Ignore;
        pair.AddChild(UiKit.Dim(name, 13));
        var value = UiKit.Text("0", 15, G.ColdGreen);
        value.CustomMinimumSize = new Vector2(valueWidth, 0);
        pair.AddChild(value);
        row.AddChild(pair);
        return value;
    }

    private void BuildToasts()
    {
        _toasts = UiKit.V(6);
        _toasts.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toasts.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _toasts.GrowHorizontal = Control.GrowDirection.Begin;
        _toasts.OffsetLeft = -392; _toasts.OffsetRight = -52; _toasts.OffsetTop = 96;
        _root.AddChild(_toasts);

        // With a panel open, toasts move to one slim row above the panel frame, so they never cover its content.
        _toastStrip = UiKit.H(8);
        _toastStrip.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toastStrip.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _toastStrip.GrowHorizontal = Control.GrowDirection.Begin;
        _toastStrip.Alignment = BoxContainer.AlignmentMode.End;
        _toastStrip.OffsetRight = -40; _toastStrip.OffsetTop = StripTop; _toastStrip.OffsetLeft = -40;
        _root.AddChild(_toastStrip);
    }

    private void BuildBanner()
    {
        _banner = UiKit.Card(G.Danger, new Color("2a1210"), 12, 2);
        _banner.Visible = false;
        _banner.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _banner.GrowHorizontal = Control.GrowDirection.Both;
        _banner.OffsetTop = 42;
        var row = UiKit.H(16);
        _banner.AddChild(row);
        var words = UiKit.V(0);
        words.AddChild(UiKit.Text("The bridge needs you", 20, G.Danger));
        _bannerText = UiKit.Text("", 14, G.Text);
        words.AddChild(_bannerText);
        row.AddChild(words);
        var go = UiKit.Btn("Go to the bridge", () => G.OpenPanel("bridge"), G.Danger, 16);
        go.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(go);
        _root.AddChild(_banner);

        // The same call to the bridge, as one line in the strip above an open panel.
        _bannerSlim = UiKit.Card(G.Danger, new Color("2a1210"), 6, 1);
        _bannerSlim.Visible = false;
        _bannerSlim.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _bannerSlim.OffsetLeft = 40; _bannerSlim.OffsetTop = StripTop;
        var slim = UiKit.H(10);
        _bannerSlim.AddChild(slim);
        slim.AddChild(UiKit.Text("The bridge needs you", 14, G.Danger));
        _bannerSlimText = UiKit.Text("", 13, G.Text);
        _bannerSlimText.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        slim.AddChild(_bannerSlimText);
        var goSlim = UiKit.Btn("Go to the bridge", () => G.OpenPanel("bridge"), G.Danger, 12);
        slim.AddChild(goSlim);
        _root.AddChild(_bannerSlim);
    }

    private void BuildSubtitle()
    {
        _subtitle = UiKit.Card(G.Bronze.Darkened(0.35f), new Color(0.02f, 0.03f, 0.05f, 0.94f), 14);
        _subtitle.MouseFilter = Control.MouseFilterEnum.Ignore;
        _subtitle.Visible = false;
        _subtitle.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _subtitle.GrowHorizontal = Control.GrowDirection.Both;
        _subtitle.GrowVertical = Control.GrowDirection.Begin;
        var row = UiKit.H(12);
        row.MouseFilter = Control.MouseFilterEnum.Ignore;
        _subtitle.AddChild(row);
        var who = UiKit.Text("ATLAS", 12, G.Copper);
        who.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        row.AddChild(who);
        _subtitleText = UiKit.Text("", 19, G.Bronze.Lightened(0.25f), wrap: true);
        row.AddChild(_subtitleText);
        _subtitleHint = UiKit.Dim("Space: skip", 11);
        _subtitleHint.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        row.AddChild(_subtitleHint);
        _root.AddChild(_subtitle);
    }

    // ------------------------------------------------------------------ events

    private void OnAtlasSaid(string text)
    {
        SessionLog.AddAtlas(text);
        _lines.Enqueue(text);
    }

    private void OnCoreEvent(GameEvent e)
    {
        SessionLog.Feed(e);
        // The open Bridge already shows these in full; a toast on top of it would only hide the buttons.
        if (G.OpenPanelId == "bridge" && e is TypeIIWarning or FleetLost or ForcedRecall or ExpeditionReturned or FleetRestored) return;
        switch (e)
        {
            case GateWarning { Level: GateWarningLevel.Early } w:
                Toast($"{SessionLog.GateName(w.GateId)}: a quarter of its window is left. It will close.", G.Warn);
                break;
            case GateWarning { Level: GateWarningLevel.Urgent } w:
                Toast($"{SessionLog.GateName(w.GateId)} is about to close. Last chance to cross.", G.Danger);
                break;
            case GateReached r:
                Toast($"The Solar System has reached {SessionLog.GateName(r.GateId)}. Its window is now running down.", G.ColdGreen);
                break;
            case GateClosed c:
                Toast($"{SessionLog.GateName(c.GateId)} has closed for good. " + c.Reason switch
                {
                    GateCloseReason.EmergencyProtocol => "Closed by the emergency protocol.",
                    GateCloseReason.SealedAfterFleetLoss => "Sealed after the fleet was lost.",
                    _ => "The Solar System has passed it.",
                }, G.Warn);
                break;
            case GateDiscovered d:
                var gate = G.Session.GateSchedule.Find(d.GateId);
                Toast($"New gate detected ahead: {gate?.Name ?? "unnamed"}" + (gate is null ? "." : $", leading to {gate.DestinationName}."), G.ColdGreen);
                break;
            case ForcedRecall f:
                Toast($"Forced recall: the window of {SessionLog.GateName(f.GateId)} has ended with the fleet beyond it.", G.Danger);
                break;
            case ResearchCompleted r:
                Toast($"Research finished: {r.Name}.", G.ColdGreen);
                break;
            case BrainNodeCompleted b:
                Toast($"Brain node built: {b.Name} ({b.Index} of {G.Session.Brain.Nodes.Count}).", G.Bronze);
                break;
            case ExpeditionReturned r:
                Toast($"The fleet is home from {r.Run.WorldName}.", G.Bronze);
                break;
            case TypeIIWarning w:
                Toast($"Type II warning {w.Level} of {w.Of}.", G.Danger);
                break;
            case FleetLost l:
                Toast(l.Evacuated ? "The fleet is lost. The evacuation ship came home." : "The fleet is lost. Nothing came home.", G.Danger);
                break;
            case FleetRestored:
                Toast("A new fleet is ready.", G.Bronze);
                break;
            case GameWon:
                Toast("The Brain is awake.", G.WarmGreen);
                break;
            case ThinkersWoken t:
                Toast($"Archive Vault: batch {t.Batch} awake. Research +{t.TotalBonus * 100:0.#}% faster.", G.ColdGreen);
                break;
        }
    }

    /// <summary>Shows a short notice at the top right. Extra ones wait their turn.</summary>
    public void Toast(string text, Color colour) => _toastQueue.Enqueue((text, colour));

    // ------------------------------------------------------------------ input

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.Space && _lineShowing)
        {
            _lineLeft = Math.Min(_lineLeft, 0.15);
        }
        else if (key.Keycode == Key.F9)
        {
            // Developer aid for testing only: cycle the core's debug time scale.
            var speeds = GameSettings.TestSpeeds;
            int i = Array.FindIndex(speeds, s => Math.Abs(s - G.Session.Config.DebugTimeScale) < 0.01);
            GameSettings.SetTestSpeed(speeds[(i + 1) % speeds.Length]);
        }
    }

    // ------------------------------------------------------------------ per frame

    public override void _Process(double delta)
    {
        var s = G.Session;
        bool awake = G.Ui.OpeningDone || DebugHooks.Wanted;
        _bar.Visible = awake;
        _hint.Visible = awake && !(_lineShowing && G.OpenPanelId is not null);
        _gear.Visible = awake;
        if (awake) _hint.Text = HintText();

        if (awake) UpdateBar(s);
        UpdateSubtitle(delta);
        UpdateToasts(delta);
        UpdateBanner(s, awake, delta);
    }

    private static string HintText()
    {
        if (G.OpenPanelId is not null) return "Esc: close" + (GameSettings.AccessMode == PanelAccessMode.Walk ? "" : "   Tab: rooms");
        return GameSettings.AccessMode switch
        {
            PanelAccessMode.Walk => "WASD: walk   E: use   Esc: settings",
            PanelAccessMode.WristConsole => "WASD: walk   E: use   Tab: wrist console   Esc: settings",
            _ => "WASD: walk   E: use   Tab: all rooms   Esc: settings",
        };
    }

    private void UpdateBar(GameSession s)
    {
        _fleet.Text = s.Fleet.Name;
        _date.Text = s.WorldDateText;
        var r = s.Resources;
        _knowledge.Text = UiKit.Num(r.Knowledge);
        _samples.Text = r.LifeSamples.ToString();
        _materials.Text = UiKit.Num(r.Materials);
        _fuel.Text = UiKit.Num(r.Fuel);

        var exp = s.Expedition;
        _expedition.Visible = exp is not null || s.Fleet.IsLost;
        if (exp is not null)
        {
            _phase.Text = SessionLog.PhaseName(exp.Phase);
            UiKit.Colour(_phase, G.ColdGreen);
            for (int i = 0; i < 5; i++)
            {
                _phaseBars[i].Visible = true;
                _phaseBars[i].Value = i < (int)exp.Phase ? 1 : i == (int)exp.Phase ? exp.PhaseProgress : 0;
            }
            var colour = ThreatColour(exp.Threat);
            _threat.Text = (s.IsWaitingForChoice ? "waiting for your order   " : UiKit.Duration(exp.PhaseSecondsLeft) + "   ") + $"Threat {exp.Threat:0}";
            UiKit.Colour(_threat, s.IsWaitingForChoice ? G.Warn : colour);
        }
        else if (s.Fleet.IsLost)
        {
            _phase.Text = "Fleet lost";
            UiKit.Colour(_phase, G.Danger);
            foreach (var b in _phaseBars) b.Visible = false;
            _threat.Text = "";
        }

        int running = s.State.Research.Active.Count;
        _research.Text = running == 0 ? "Lab idle" : $"Lab: {running} running";
        UiKit.Colour(_research, running == 0 ? G.TextDim : G.ColdGreen);
        _hours.Text = $"Open {s.OpenTimeHours:0.0} h";
        double scale = s.Config.DebugTimeScale;
        _speed.Text = Math.Abs(scale - 1) < 0.01 ? "" : $"TEST SPEED ×{scale:0.#}";
    }

    public static Color ThreatColour(double threat) => threat >= 70 ? G.Danger : threat >= 40 ? G.Warn : G.ColdGreen;

    private void UpdateSubtitle(double delta)
    {
        if (!_lineShowing)
        {
            if (_lines.Count == 0) return;
            string text = _lines.Dequeue();
            _lineTotal = Math.Clamp(2.5 + text.Length * 0.055, 4, 11);
            _lineLeft = _lineTotal;
            _lineShowing = true;
            _subtitleText.Text = text;
            LayoutSubtitle(force: true);
            _subtitle.Visible = true;
        }
        else
        {
            LayoutSubtitle(force: false);
        }

        _lineLeft -= delta;
        double age = _lineTotal - _lineLeft;
        float alpha = (float)Math.Clamp(Math.Min(age / 0.25, _lineLeft / 0.5), 0, 1);
        _subtitle.Modulate = new Color(1, 1, 1, alpha);
        if (_lineLeft <= 0)
        {
            _lineShowing = false;
            _subtitle.Visible = false;
        }
    }

    /// <summary>With a panel open the subtitle becomes a thin strip under the panel frame so it covers nothing.</summary>
    private void LayoutSubtitle(bool force)
    {
        bool wide = G.OpenPanelId is not null;
        if (!force && wide == _subtitleWide) return;
        _subtitleWide = wide;
        _subtitleText.AddThemeFontSizeOverride("font_size", wide ? 14 : 19);
        _subtitleText.CustomMinimumSize = new Vector2(wide ? 1330 : 820, 0);
        _subtitleHint.Visible = !wide || _subtitleText.Text.Length < 170;
        UiKit.Restyle(_subtitle, G.Bronze.Darkened(0.35f), new Color(0.02f, 0.03f, 0.05f, wide ? 1f : 0.94f), wide ? 6 : 14);
        _subtitle.OffsetBottom = wide ? -2 : -46;
        _subtitle.OffsetTop = _subtitle.OffsetBottom;
        _subtitle.OffsetLeft = 0; _subtitle.OffsetRight = 0;
        _subtitle.CallDeferred(Control.MethodName.ResetSize);
    }

    private void UpdateToasts(double delta)
    {
        bool strip = G.OpenPanelId is not null;
        if (strip != _stripMode)
        {
            _stripMode = strip;
            foreach (var (node, _) in _toastLive) Place(node);
        }

        for (int i = _toastLive.Count - 1; i >= 0; i--)
        {
            var (node, left) = _toastLive[i];
            left -= delta;
            node.Modulate = new Color(1, 1, 1, (float)Math.Clamp(left / 0.6, 0, 1));
            if (left <= 0)
            {
                node.QueueFree();
                _toastLive.RemoveAt(i);
            }
            else
            {
                _toastLive[i] = (node, left);
            }
        }

        while (_toastQueue.Count > 0 && _toastLive.Count < MaxToasts)
        {
            var (text, colour) = _toastQueue.Dequeue();
            var card = UiKit.Card(colour.Darkened(0.2f), new Color(G.PanelBg, 0.97f), 9);
            card.MouseFilter = Control.MouseFilterEnum.Ignore;
            var row = UiKit.H(8);
            row.MouseFilter = Control.MouseFilterEnum.Ignore;
            var bar = new ColorRect { Color = colour, CustomMinimumSize = new Vector2(4, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddChild(bar);
            var label = UiKit.Text(text, 14, colour.Lightened(0.3f), wrap: true);
            label.Name = "Words";
            label.TooltipText = text;
            row.AddChild(label);
            card.AddChild(row);
            _toastLive.Add((card, 6.5));
            Place(card);
        }

        // In the strip only the newest fit: two, or one beside the bridge call.
        if (_stripMode)
        {
            int room = _bannerSlim.Visible ? 1 : 2;
            for (int i = 0; i < _toastLive.Count; i++) _toastLive[i].Node.Visible = i >= _toastLive.Count - room;
            _toastStrip.CallDeferred(Control.MethodName.ResetSize);
        }
    }

    /// <summary>Puts a toast in the right container and shapes its text for it: wrapped in the stack, one clipped line in the strip.</summary>
    private void Place(Control card)
    {
        var target = _stripMode ? (Control)_toastStrip : _toasts;
        if (card.GetParent() != target)
        {
            card.GetParent()?.RemoveChild(card);
            target.AddChild(card);
        }
        card.Visible = true;
        var label = card.FindChild("Words", true, false) as Label;
        if (label is null) return;
        if (_stripMode)
        {
            label.AutowrapMode = TextServer.AutowrapMode.Off;
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.CustomMinimumSize = new Vector2(440, 0);
            label.AddThemeFontSizeOverride("font_size", 13);
        }
        else
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.ClipText = false;
            label.CustomMinimumSize = new Vector2(300, 0);
            label.AddThemeFontSizeOverride("font_size", 14);
        }
    }

    private void UpdateBanner(GameSession s, bool awake, double delta)
    {
        string? need = null;
        var exp = s.Expedition;
        if (s.Fleet.IsLost) need = "The fleet is lost. Lumen is waiting for your word.";
        else if (exp is { ForcedRecallPending: true }) need = "The gate window has ended. The fleet must be recalled.";
        else if (exp is { Stage: EncounterStage.TypeIIWarnings })
            need = $"Type II warning {exp.TypeIIWarningsIssued} of {s.Config.TypeIIWarningCount}. The fleet is in danger.";
        else if (exp is { Stage: EncounterStage.AwaitingTypeIChoice }) need = "A civilization has seen the fleet. Talk, or fight.";
        else if (exp is { Stage: EncounterStage.AwaitingTalksLostChoice }) need = "The talks are lost. The fleet awaits your order.";

        bool show = awake && need is not null && G.OpenPanelId != "bridge";
        bool slim = show && G.OpenPanelId is not null;
        _banner.Visible = show && !slim;
        _bannerSlim.Visible = slim;
        if (!show) return;
        var card = slim ? _bannerSlim : _banner;
        var label = slim ? _bannerSlimText : _bannerText;
        if (label.Text != need)
        {
            label.Text = need;
            card.CallDeferred(Control.MethodName.ResetSize);
        }
        _pulse += delta;
        float glow = 0.82f + 0.18f * Mathf.Sin((float)_pulse * 4f);
        card.Modulate = new Color(1, 1, 1, glow);
    }
}
