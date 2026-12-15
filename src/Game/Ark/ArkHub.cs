using System;
using System.Collections.Generic;
using Ascension.Core;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>
/// The walkable flagship, seen from above. Two deck plans share one central lift room; one deck is shown at a time.
/// Rooms open their panels through <see cref="G.OpenPanel"/>. Also runs the guided walk and the Grove's first life.
/// </summary>
public partial class ArkHub : Node2D
{
    private const float Speed = 250f;
    private const float RideSeconds = 1.1f;

    // state read by the art and overlay nodes
    public float Time { get; private set; }
    public bool Upper { get; private set; }
    public bool Riding { get; private set; }
    public float RideProgress { get; private set; }
    public bool NearLift { get; private set; }
    public ArkRoom? NearRoom { get; private set; }
    public int LifeCount { get; private set; }
    public List<Vector2> Markers { get; } = new();
    public Vector2 AtlasPos { get; private set; }
    public float AtlasAlpha { get; private set; }
    public bool AtlasHorizontal { get; private set; }
    public float AtlasSpeaking { get; private set; }
    public string Prompt { get; private set; } = "";
    public Vector2 PlayerPos => _player.Position;
    public CrewMachine? Speaker { get; private set; }
    public string SpeakerLine { get; private set; } = "";
    public float SpeakerTime { get; private set; }

    private PlayerBody _player = null!;
    private Camera2D _camera = null!;
    private Starfield _stars = null!;
    private readonly List<CrewMachine> _crew = new();
    private CrewMachine? _nearCrew;
    private bool _panelOpen;
    private bool _rideSwapped;
    private bool _bridgeIntroDone;
    private double _firstLifeSpokenAt = -1000;
    private double _walkHintAt = -1;
    private string? _shotPath;
    private int _debugLife = -1;

    public override void _Ready()
    {
        ArkUtil.EnsureInput();
        _panelOpen = G.OpenPanelId != null;

        _stars = new Starfield { Name = "Stars" };
        AddChild(_stars);
        AddChild(new ArkArt(this) { Name = "Art" });

        AddCrew(MachineKind.Research, true, new Vector2(-720, -60), new Vector2(-720, 100));
        AddCrew(MachineKind.Research, true, new Vector2(160, -500), null, Mathf.Pi);
        AddCrew(MachineKind.War, true, new Vector2(460, 170), null, -0.6f);
        AddCrew(MachineKind.Research, false, new Vector2(-200, -640), new Vector2(-200, -400));
        AddCrew(MachineKind.Research, false, new Vector2(200, -520), null, Mathf.Pi);
        AddCrew(MachineKind.War, false, new Vector2(-480, -200), new Vector2(-480, 100));
        AddCrew(MachineKind.Labour, false, new Vector2(-900, 130), new Vector2(-640, 130));
        AddCrew(MachineKind.Labour, false, new Vector2(-590, 215), null, 0.2f);
        AddCrew(MachineKind.Labour, false, new Vector2(220, 360), new Vector2(220, 520));
        AddCrew(MachineKind.Labour, false, new Vector2(500, 240), new Vector2(1150, 240));

        _player = new PlayerBody { Name = "Player", Position = ArkLayout.PlayerStart, Heading = 0, Scale = new Vector2(1.3f, 1.3f) };
        AddChild(_player);
        AddChild(new ArkWorldText(this) { Name = "WorldText" });

        _camera = new Camera2D { Name = "Camera", Position = _player.Position, PositionSmoothingEnabled = true, PositionSmoothingSpeed = 7f };
        AddChild(_camera);
        _camera.MakeCurrent();

        var layer = new CanvasLayer { Name = "ArkOverlay", Layer = 5 };
        AddChild(layer);
        var overlay = new ArkOverlay(this) { Name = "Overlay", MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(overlay);

        G.PanelChanged += OnPanelChanged;
        G.AtlasSaid += OnAtlasSaid;
        G.CoreEvent += OnCoreEvent;

        // guided walk: only for a fleet that has never crossed, never after a loss
        var s = G.Session;
        if (G.Ui.GuidedWalkStep == 0)
        {
            bool veteran = s.IsTutorialDone || s.RunHistory.Count > 0 || s.State.LostFleetCount > 0 || s.Expedition != null;
            G.Ui.GuidedWalkStep = veteran ? 5 : 1;
            if (!veteran) _walkHintAt = 1.2;
        }

        ReadDebug();
        ApplyDeck();
        AtlasPos = _player.Position + new Vector2(0, -60);
        UpdateAtlasLight(1f, true);
    }

    public override void _ExitTree()
    {
        G.PanelChanged -= OnPanelChanged;
        G.AtlasSaid -= OnAtlasSaid;
        G.CoreEvent -= OnCoreEvent;
    }

    private void AddCrew(MachineKind kind, bool upper, Vector2 a, Vector2? b, float heading = 0)
    {
        var c = new CrewMachine(kind, upper, a, b, _crew.Count + 1, heading) { Name = $"Crew{_crew.Count + 1}" };
        _crew.Add(c);
        AddChild(c);
    }

    private void ReadDebug()
    {
        _shotPath = OS.GetEnvironment("ASC_DEBUG_SHOT");
        if (string.IsNullOrEmpty(_shotPath)) _shotPath = null;
        var pos = OS.GetEnvironment("ASC_DEBUG_POS").Split(',');
        if (pos.Length == 2 && float.TryParse(pos[0], out var x) && float.TryParse(pos[1], out var y))
            _player.Position = new Vector2(x, y);
        if (OS.GetEnvironment("ASC_DEBUG_DECK") == "upper") Upper = true;
        if (float.TryParse(OS.GetEnvironment("ASC_DEBUG_ZOOM"), out var z) && z > 0) _camera.Zoom = new Vector2(z, z);
        if (int.TryParse(OS.GetEnvironment("ASC_DEBUG_LIFE"), out var life)) _debugLife = life;
        if (OS.GetEnvironment("ASC_DEBUG_SPEAK") == "1") AtlasSpeaking = 100;
        _camera.Position = _player.Position;
        _camera.ResetSmoothing();
    }

    private void ApplyDeck()
    {
        foreach (var c in _crew) c.Visible = c.Upper == Upper;
        Speaker = null;
    }

    private void OnPanelChanged(string? id)
    {
        _panelOpen = id != null;
        if (id == null) return;
        var ui = G.Ui;
        switch (ui.GuidedWalkStep)
        {
            case 1 when id == "grove": G.Atlas(AtlasEvent.GroveIntro); SetStep(2); break;
            case 2 when id == "lab": G.Atlas(AtlasEvent.LabIntro); SetStep(3); break;
            case 3 when id == "map": G.Atlas(AtlasEvent.MapIntro); SetStep(4); break;
            case 4 when id == "bridge" && !_bridgeIntroDone: _bridgeIntroDone = true; G.Atlas(AtlasEvent.BridgeIntro); break;
        }
    }

    private static void SetStep(int step)
    {
        G.Ui.GuidedWalkStep = step;
        G.Save();
    }

    private void OnAtlasSaid(string text) => AtlasSpeaking = Mathf.Clamp(2f + text.Length * 0.045f, 2.5f, 9f);

    private void OnCoreEvent(GameEvent e)
    {
        if (e is AtlasLine { Event: AtlasEvent.FirstLife }) _firstLifeSpokenAt = Time;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Time += dt;
        if (AtlasSpeaking > 0) AtlasSpeaking -= dt;
        if (SpeakerTime > 0 && (SpeakerTime -= dt) <= 0) Speaker = null;

        if (_walkHintAt >= 0 && Time >= _walkHintAt)
        {
            _walkHintAt = -1;
            G.Say("Walk with me, Commander. The Grove first. Out of the bay, then toward the bow. I will light the way.");
        }

        if (Riding) UpdateRide(dt);
        else if (!_panelOpen) UpdatePlayer(dt);
        else _player.Walking = false;

        if (!_panelOpen)
            foreach (var c in _crew)
                if (c.Upper == Upper) c.Step(dt, _player.Position);

        UpdateTargets();
        if (!_panelOpen && !Riding && Input.IsActionJustPressed("ark_interact")) Interact();

        UpdateWalk();
        UpdateLife();
        UpdateAtlasLight(dt, false);

        _camera.Position = _player.Position;
        _stars.CamCenter = _camera.GetScreenCenterPosition();

        if (_shotPath != null && Time >= 2.0)
        {
            var path = _shotPath;
            _shotPath = null;
            ArkUtil.ShootAndQuit(this, path);
        }
    }

    private void UpdatePlayer(float dt)
    {
        var dir = Input.GetVector("ark_left", "ark_right", "ark_up", "ark_down");
        _player.Walking = dir.LengthSquared() > 0.01f;
        if (!_player.Walking) return;
        _player.Heading = dir.Angle();
        var p = _player.Position;
        var step = dir * Speed * dt;
        if (ArkLayout.Walkable(new Vector2(p.X + step.X, p.Y), Upper)) p.X += step.X;
        if (ArkLayout.Walkable(new Vector2(p.X, p.Y + step.Y), Upper)) p.Y += step.Y;
        _player.Position = p;
    }

    private void UpdateTargets()
    {
        var p = _player.Position;
        NearRoom = null;
        NearLift = false;
        _nearCrew = null;
        Prompt = "";
        if (Riding || _panelOpen) return;

        float best = 62f;
        foreach (var c in _crew)
        {
            if (c.Upper != Upper) continue;
            float d = c.Position.DistanceTo(p);
            if (d < best) { best = d; _nearCrew = c; }
        }
        var room = ArkLayout.RoomAt(p, Upper);
        if (room != null && room.Spot.DistanceTo(p) <= ArkLayout.SpotRadius) NearRoom = room;
        NearLift = ArkLayout.Lift.Grow(-20).HasPoint(p);

        // the closer of a room spot and a crew member wins
        if (NearRoom != null && _nearCrew != null)
        {
            if (NearRoom.Spot.DistanceTo(p) <= best) _nearCrew = null; else NearRoom = null;
        }
        if (NearRoom != null) Prompt = $"E: use {NearRoom.Use}";
        else if (_nearCrew != null) Prompt = "E: talk";
        else if (NearLift) Prompt = Upper ? "E: ride lift down" : "E: ride lift up";
    }

    private void Interact()
    {
        if (NearRoom != null)
        {
            _player.Walking = false;
            G.OpenPanel(NearRoom.Id);
        }
        else if (_nearCrew != null)
        {
            Speaker = _nearCrew;
            SpeakerLine = _nearCrew.NextLine();
            SpeakerTime = 5f;
        }
        else if (NearLift)
        {
            Riding = true;
            RideProgress = 0;
            _rideSwapped = false;
            _player.Walking = false;
        }
    }

    private void UpdateRide(float dt)
    {
        RideProgress += dt / RideSeconds;
        _player.Position = _player.Position.Lerp(ArkLayout.LiftSpot, 1f - Mathf.Exp(-10f * dt));
        if (!_rideSwapped && RideProgress >= 0.5f)
        {
            _rideSwapped = true;
            Upper = !Upper;
            _player.Position = ArkLayout.LiftSpot;
            ApplyDeck();
            UpdateAtlasLight(1f, true);
        }
        if (RideProgress >= 1f)
        {
            Riding = false;
            RideProgress = 0;
        }
    }

    private void UpdateWalk()
    {
        var ui = G.Ui;
        Markers.Clear();
        if (ui.GuidedWalkStep is < 1 or > 4) return;
        if (G.Session.Expedition != null)
        {
            SetStep(5);
            return;
        }
        var target = WalkTarget();
        if (target == null) return;
        Markers.Add(target.Upper == Upper ? target.Spot : ArkLayout.LiftSpot);
    }

    public ArkRoom? WalkTarget() => G.Ui.GuidedWalkStep switch
    {
        1 => ArkLayout.Room("grove"),
        2 => ArkLayout.Room("lab"),
        3 => ArkLayout.Room("map"),
        4 => ArkLayout.Room("bridge"),
        _ => null,
    };

    public string Objective() => G.Ui.GuidedWalkStep switch
    {
        1 => "Walk to the Great Grove, toward the bow.",
        2 => "Visit the research lab, north of the lift.",
        3 => Upper ? "Find the map room, north of the lift." : "Ride the central lift up to the map room.",
        4 => Upper ? "Go to the bridge at the bow and launch the first crossing." : "Ride the lift up, then go to the bridge and launch.",
        _ => "",
    };

    private void UpdateLife()
    {
        var res = G.Session.Resources;
        int count = res.LifeSamples > 0 || res.LifePieces.Count > 0 ? Math.Clamp(res.LifePieces.Count, 1, 12) : 0;
        if (_debugLife >= 0) { LifeCount = Math.Min(_debugLife, 12); return; }
        LifeCount = count;
        if (count > 0 && !G.Ui.FirstLifeShown)
        {
            G.Ui.FirstLifeShown = true;
            // the core speaks this line itself when the first samples come home; do not say it twice
            if (Time - _firstLifeSpokenAt > 60) G.Atlas(AtlasEvent.FirstLife);
            G.Save();
        }
    }

    private void UpdateAtlasLight(float dt, bool snap)
    {
        var p = _player.Position;
        var area = ArkLayout.AreaAt(p, Upper);
        if (area == null) return;
        var a = area.Value;
        float dl = p.X - a.Position.X, dr = a.End.X - p.X, dtop = p.Y - a.Position.Y, db = a.End.Y - p.Y;
        float min = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(dtop, db));
        Vector2 target;
        bool horizontal;
        if (min == dtop) { target = new Vector2(p.X, a.Position.Y); horizontal = true; }
        else if (min == db) { target = new Vector2(p.X, a.End.Y); horizontal = true; }
        else if (min == dl) { target = new Vector2(a.Position.X, p.Y); horizontal = false; }
        else { target = new Vector2(a.End.X, p.Y); horizontal = false; }
        if (horizontal) target.X = Mathf.Clamp(target.X, a.Position.X + 40, a.End.X - 40);
        else target.Y = Mathf.Clamp(target.Y, a.Position.Y + 40, a.End.Y - 40);

        if (snap)
        {
            AtlasPos = target; AtlasHorizontal = horizontal; AtlasAlpha = 1f;
            return;
        }
        bool far = AtlasPos.DistanceTo(target) > 150 || horizontal != AtlasHorizontal;
        if (far)
        {
            // fade out, reappear on the new wall
            AtlasAlpha = Mathf.MoveToward(AtlasAlpha, 0f, dt * 5f);
            if (AtlasAlpha <= 0.02f) { AtlasPos = target; AtlasHorizontal = horizontal; }
        }
        else
        {
            AtlasAlpha = Mathf.MoveToward(AtlasAlpha, 1f, dt * 4f);
            AtlasPos = AtlasPos.Lerp(target, 1f - Mathf.Exp(-7f * dt));
        }
    }
}

/// <summary>World-space text above the actors: the interact prompt and crew speech.</summary>
public partial class ArkWorldText : Node2D
{
    private readonly ArkHub _hub;
    private Font _font = null!;

    public ArkWorldText(ArkHub hub) { _hub = hub; }
    public ArkWorldText() { _hub = null!; }

    public override void _Ready() => _font = ThemeDB.FallbackFont;
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (_hub.Prompt.Length > 0)
            Bubble(_hub.PlayerPos + new Vector2(0, -34), _hub.Prompt, 15, G.Bronze, G.Text, 400);
        if (_hub.Speaker != null)
        {
            float a = Mathf.Clamp(_hub.SpeakerTime * 2f, 0, 1);
            Bubble(_hub.Speaker.Position + new Vector2(0, -_hub.Speaker.TopOffset), _hub.SpeakerLine, 15,
                new Color(G.PanelEdge, a), new Color(G.Text, a), 320);
        }
    }

    private void Bubble(Vector2 anchorBottom, string text, int size, Color edge, Color ink, float maxWidth)
    {
        var sz = _font.GetMultilineStringSize(text, HorizontalAlignment.Left, maxWidth, size);
        var box = new Rect2(anchorBottom.X - sz.X / 2 - 10, anchorBottom.Y - sz.Y - 14, sz.X + 20, sz.Y + 12);
        DrawRect(box, new Color(G.PanelBg, 0.92f * ink.A));
        DrawRect(box, edge, false, 1.5f);
        DrawMultilineString(_font, new Vector2(box.Position.X + 10, box.Position.Y + 6 + _font.GetAscent(size)), text,
            HorizontalAlignment.Left, maxWidth, size, -1, ink);
    }
}

/// <summary>Screen-space layer: the guided-walk objective, an edge arrow to the target, the deck indicator and the lift transition.</summary>
public partial class ArkOverlay : Control
{
    private readonly ArkHub _hub;
    private Font _font = null!;

    public ArkOverlay(ArkHub hub) { _hub = hub; }
    public ArkOverlay() { _hub = null!; }

    public override void _Ready() => _font = ThemeDB.FallbackFont;
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var size = Size;
        float t = _hub.Time;

        // objective line
        string objective = _hub.Objective();
        if (objective.Length > 0)
        {
            const int Fs = 18;
            var w = _font.GetStringSize(objective, HorizontalAlignment.Left, -1, Fs).X;
            var box = new Rect2(size.X / 2 - w / 2 - 54, 76, w + 78, 40);
            DrawRect(box, new Color(G.PanelBg, 0.88f));
            DrawRect(box, new Color(G.Bronze, 0.7f), false, 1.5f);
            var dot = new Vector2(box.Position.X + 24, box.GetCenter().Y);
            ArkUtil.Glow(this, dot, 16 + 3 * Mathf.Sin(t * 3), ArkUtil.AtlasLight, 1.2f);
            DrawCircle(dot, 4, ArkUtil.AtlasLight);
            DrawString(_font, new Vector2(box.Position.X + 46, box.Position.Y + 27), objective, HorizontalAlignment.Left, -1, Fs, G.Text);

            // arrow at the screen edge when the marker is out of view
            if (_hub.Markers.Count > 0)
            {
                var screen = _hub.GetViewport().GetCanvasTransform() * _hub.Markers[0];
                var inner = new Rect2(70, 140, size.X - 140, size.Y - 230);
                if (!inner.HasPoint(screen))
                {
                    var centre = size / 2;
                    var dir = (screen - centre).Normalized();
                    float k = Mathf.Min(
                        Mathf.Abs(dir.X) > 0.001f ? (inner.Size.X / 2) / Mathf.Abs(dir.X) : float.MaxValue,
                        Mathf.Abs(dir.Y) > 0.001f ? (inner.Size.Y / 2) / Mathf.Abs(dir.Y) : float.MaxValue);
                    var at = inner.GetCenter() + dir * k + dir * (6 * Mathf.Sin(t * 4));
                    var side = dir.Orthogonal();
                    ArkUtil.Glow(this, at, 30, ArkUtil.AtlasLight, 0.8f);
                    DrawColoredPolygon(new[] { at + dir * 18, at - dir * 10 + side * 13, at - dir * 10 - side * 13 }, ArkUtil.AtlasLight);
                }
            }
        }

        // deck indicator
        var ind = new Rect2(24, size.Y - 112, 176, 68);
        DrawRect(ind, new Color(G.PanelBg, 0.85f));
        DrawRect(ind, G.PanelEdge, false, 1.5f);
        for (int i = 0; i < 2; i++)
        {
            bool isUpper = i == 0;
            bool on = _hub.Upper == isUpper;
            float y = ind.Position.Y + 24 + i * 26;
            DrawRect(new Rect2(ind.Position.X + 12, y - 12, 22, 12), on ? G.Bronze : new Color(G.PanelEdge, 0.9f));
            DrawString(_font, new Vector2(ind.Position.X + 44, y), isUpper ? "Upper deck" : "Lower deck", HorizontalAlignment.Left, -1, 16, on ? G.Text : G.TextDim);
        }

        // lift transition: doors close, deck swaps, doors open
        if (_hub.Riding)
        {
            float p = _hub.RideProgress;
            float close = Mathf.SmoothStep(0, 1, 1f - Mathf.Abs(p - 0.5f) * 2f);
            close = Mathf.Clamp(close * 1.25f, 0, 1);
            float half = size.X / 2 * close;
            DrawRect(new Rect2(0, 0, half, size.Y), G.Bg);
            DrawRect(new Rect2(size.X - half, 0, half, size.Y), G.Bg);
            DrawRect(new Rect2(half - 4, 0, 4, size.Y), G.Bronze);
            DrawRect(new Rect2(size.X - half, 0, 4, size.Y), G.Bronze);
            if (close > 0.8f)
            {
                float a = (close - 0.8f) / 0.2f;
                bool dest = p < 0.5f ? !_hub.Upper : _hub.Upper;
                string label = dest ? "▲  Upper deck" : "▼  Lower deck";
                DrawString(_font, new Vector2(0, size.Y / 2 + 10), label, HorizontalAlignment.Center, size.X, 30, new Color(ArkUtil.AtlasLight, a));
            }
        }
    }
}
