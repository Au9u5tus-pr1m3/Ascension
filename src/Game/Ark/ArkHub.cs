using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ark.Layout;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Ark;

public enum TargetKind { Room, Locked, Lift, Station, Hatch, Stair, Seat, Core, Crew }

/// <summary>Something the player can use: a room's console, a lift pad, a tram stop, a hatch, a crew member.</summary>
public sealed class Interactable
{
    public TargetKind Kind;
    public Vector2 Pos;
    public float Radius = 2.6f;
    public string Label = "";
    public RoomPlan? Room;
    public LiftPlan? Lift;
    public TramStation? Station;
    public float HatchX;
    public CrewMachine? Crew;
}

/// <summary>
/// The walkable Ark, built at runtime from data/ark_layout.json. One level is shown at a time (four decks plus the
/// observation crown and the keel). Handles walking (keyboard, mouse click-to-walk, controller), lifts, the Deck 3 tram,
/// crawlway hatches, doors, crew routines, wayfinding, ship-state lighting and the guided first walk.
///
/// Guided walk (G.Ui.GuidedWalkStep): 0 not started; 1 = to the Great Grove (wake in the Deck 2 medical bay, take a lift
/// to Deck 3, open the "grove" panel); 2 = to the research wing (tram from the Grove stop, open the "research" panel);
/// 3 = to the map room (lift to Deck 1, open the "map" panel; MapPanel plays its gate intro on this step);
/// 4 = to the bridge (launch the first expedition); 5 = finished. The walk cannot be skipped on a first playthrough.
///
/// Debug env vars: ASC_DEBUG_SHOT=png, ASC_DEBUG_DECK=1..4|crown|keel, ASC_DEBUG_SUB=crown|keel, ASC_DEBUG_POS=x,y (units),
/// ASC_DEBUG_ZOOM, ASC_DEBUG_SHIPMAP=1, ASC_DEBUG_TRAM=1, ASC_DEBUG_LIFTMENU=1, ASC_DEBUG_ALERT=1, ASC_DEBUG_NIGHT=1,
/// ASC_DEBUG_REPAIR=1, ASC_DEBUG_LIFE=n, ASC_DEBUG_SPEAK=1, ASC_DEBUG_WAYPOINT=roomId, ASC_DEBUG_SCRIPT=1.
/// </summary>
public partial class ArkHub : Node2D
{
    public const float U = ArkPlan.U;
    public const float DayLengthSeconds = 1200f;
    public const float MinZoom = 0.28f, MaxZoom = 1.7f;

    public ArkPlan Plan { get; private set; } = null!;
    public DeckPlan Level { get; private set; } = null!;
    public Vector2 PlayerU { get; private set; }
    public float Time { get; private set; }
    public float CamZoom => _camera.Zoom.X;
    public Vector2 CamCenterU => _camera.GetScreenCenterPosition() / U;

    // state read by the live layers and the overlay
    public Interactable? Near { get; private set; }
    public string Prompt { get; private set; } = "";
    public string Bubble { get; private set; } = "";
    public float BubbleTime { get; private set; }
    public CrewMachine? Speaker { get; private set; }
    public string SpeakerLine { get; private set; } = "";
    public float SpeakerTime { get; private set; }
    public Vector2 AtlasPos { get; private set; }
    public float AtlasAlpha { get; private set; }
    public bool AtlasHorizontal { get; private set; }
    public float AtlasSpeaking { get; private set; }
    public int LifeCount { get; private set; }
    public float Night { get; private set; }
    public bool Alert { get; private set; }
    public bool Repairs { get; private set; }
    public bool GateNear { get; private set; }
    public float DayFrac { get; private set; }
    public readonly Dictionary<RoomPlan, float> DoorOpen = new();
    public List<Vector2> GuidePath { get; } = new();
    public (string Level, Vector2 At, string Label)? Target { get; private set; }
    public (string Level, Vector2 At, string Label)? Waypoint { get; private set; }
    public float TramCarX { get; private set; } = 215;
    public IReadOnlyList<CrewMachine> Crew => _crew;

    // modes
    public bool PanelOpen => _panelOpen;
    public bool Busy => _panelOpen || Menu.Visible || ShipMap.Visible || Transition != null || Ride != null;
    public TransitionState? Transition { get; private set; }
    public TramRideState? Ride { get; private set; }
    public ArkMenu Menu { get; private set; } = null!;
    public ArkShipMap ShipMap { get; private set; } = null!;

    public sealed class TransitionState
    {
        public string Kind = "lift"; // lift, hatch, stair, tram
        public string Title = "";
        public float T, Duration = 1.1f;
        public bool Swapped;
        public Action? Swap;
    }

    public sealed class TramRideState
    {
        public float FromX, ToX, T, Duration = 6.5f;
        public string ToName = "";
        public TramStation To = null!;
    }

    private Camera2D _camera = null!;
    private CanvasModulate _mood = null!;
    private Starfield _stars = null!;
    private PlayerBody _player = null!;
    private Node2D _levelRoot = null!;
    private ArkLiveBelow _below = null!;
    private ArkLiveAbove _above = null!;
    private readonly Dictionary<string, ArkNav> _navs = new();
    private readonly Dictionary<string, DeckView> _views = new();
    private readonly Dictionary<string, List<Interactable>> _static = new();
    private readonly List<CrewMachine> _crew = new();
    private List<Vector2>? _path;
    private Interactable? _pending;
    private bool _panelOpen;
    private float _zoomTarget = 1f;
    private bool _bridgeIntroDone;
    private double _firstLifeSpokenAt = -1000;
    private float _walkHintAt = -1;
    private float _guideRefresh;
    private string? _shotPath;
    private float _shotAt = 2.5f;
    private int _debugLife = -1;
    private bool _debugAlert, _debugRepair;
    private float _debugNight = -1;
    private string? _afterPanelHint;
    private readonly HashSet<string> _lockedNow = new();

    public override void _Ready()
    {
        ArkUtil.EnsureInput();
        _panelOpen = G.OpenPanelId != null;
        Plan = ArkPlan.Get();

        _mood = new CanvasModulate { Name = "Mood", Color = Colors.White };
        AddChild(_mood);
        _stars = new Starfield { Name = "Stars" };
        AddChild(_stars);
        _levelRoot = new Node2D { Name = "Levels" };
        AddChild(_levelRoot);
        _below = new ArkLiveBelow(this) { Name = "LiveBelow" };
        AddChild(_below);

        foreach (var level in Plan.AllLevels)
        {
            _navs[level.Id] = new ArkNav(level, Plan);
            _static[level.Id] = BuildInteractables(level);
        }
        CheckReachability();

        int seed = 1;
        foreach (var def in ArkContent.Crew)
        {
            var start = CrewStart(def, seed);
            var c = new CrewMachine(def, seed, start) { Name = "Crew_" + (def.Name ?? def.Role.Replace(' ', '_') + seed) };
            _crew.Add(c);
            AddChild(c);
            seed++;
        }

        _player = new PlayerBody { Name = "Player", Scale = new Vector2(0.95f, 0.95f), ZIndex = 2 };
        AddChild(_player);
        _above = new ArkLiveAbove(this) { Name = "LiveAbove", Material = ArkUtil.Additive, ZIndex = 3 };
        AddChild(_above);
        AddChild(new ArkWorldText(this) { Name = "WorldText", ZIndex = 4 });

        _camera = new Camera2D { Name = "Camera", PositionSmoothingEnabled = true, PositionSmoothingSpeed = 6f };
        AddChild(_camera);
        _camera.MakeCurrent();

        var layer = new CanvasLayer { Name = "ArkOverlay", Layer = 5 };
        AddChild(layer);
        var overlay = new ArkOverlay(this) { Name = "Overlay", MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(overlay);
        Menu = new ArkMenu(this) { Name = "Menu", Visible = false };
        layer.AddChild(Menu);
        ShipMap = new ArkShipMap(this) { Name = "ShipMap", Visible = false };
        ShipMap.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(ShipMap);

        G.PanelChanged += OnPanelChanged;
        G.AtlasSaid += OnAtlasSaid;
        G.CoreEvent += OnCoreEvent;

        // where we start: a new commander wakes in the medical bay; a returning one stands by the bridge
        var s = G.Session;
        if (G.Ui.GuidedWalkStep == 0)
        {
            bool veteran = s.IsTutorialDone || s.RunHistory.Count > 0 || s.State.LostFleetCount > 0 || s.Expedition != null;
            G.Ui.GuidedWalkStep = veteran ? 5 : 1;
        }
        if (G.Ui.GuidedWalkStep == 1 && G.IsNewGame) _walkHintAt = 1.5f;
        var medical = Plan.Deck(2).Room("medical");
        if (G.Ui.GuidedWalkStep <= 1 && medical != null)
        {
            var cradle = medical.Props.FirstOrDefault(p => p.Kind == PropKind.Cradle);
            var start = cradle != null ? cradle.C + new Vector2(0, cradle.R.Size.Y / 2 + 1.6f) : medical.Spot;
            SetLevel(Plan.Deck(2), start);
            _player.Heading = Mathf.Pi / 2;
        }
        else
        {
            var d1 = Plan.Deck(1);
            var bridge = d1.Room("bridge");
            SetLevel(d1, bridge != null ? bridge.DoorPos + new Vector2(-6, 0) : new Vector2(d1.SpineX1 - 6, 0));
        }

        ReadDebug();
        UpdateLocks(true);
        UpdateAtlasLight(1f, true);
        _camera.Position = PlayerU * U;
        _camera.ResetSmoothing();
        ArkAudio.Vents(true);
    }

    public override void _ExitTree()
    {
        G.PanelChanged -= OnPanelChanged;
        G.AtlasSaid -= OnAtlasSaid;
        G.CoreEvent -= OnCoreEvent;
    }

    // ================================================================== levels

    public ArkNav NavFor(string levelId) => _navs[levelId];
    public DeckPlan LevelById(string id) => Plan.Level(id) ?? Plan.Deck(1);

    public void SetLevel(DeckPlan level, Vector2 at)
    {
        Level = level;
        if (!_views.ContainsKey(level.Id))
        {
            var v = new DeckView(level, Plan) { Name = "View_" + level.Id };
            _views[level.Id] = v;
            _levelRoot.AddChild(v);
        }
        foreach (var (id, v) in _views) v.Visible = id == level.Id;
        var nav = _navs[level.Id];
        PlayerU = nav.Nearest(at, 12f) ?? at;
        _player.Position = PlayerU * U;
        _path = null;
        _pending = null;
        Speaker = null;
        foreach (var c in _crew) c.Visible = c.Level == level.Id && !c.InLift;
        _guideRefresh = 0;
        UpdateAtlasLight(1f, true);
        ArkAudio.DeckHum(level.Number);
        ArkAudio.GroveMusic(level.Number is 2 or 3);
        if (_camera != null) { _camera.Position = PlayerU * U; _camera.ResetSmoothing(); }
    }

    // ================================================================== interactables

    private List<Interactable> BuildInteractables(DeckPlan d)
    {
        var list = new List<Interactable>();
        foreach (var r in d.Rooms)
        {
            if (r.IsFiller) continue;
            if (r.IsLocked)
            {
                var outside = r.DoorPos - r.DoorInward * 2.6f;
                list.Add(new Interactable { Kind = TargetKind.Locked, Pos = outside, Radius = 2.8f, Room = r, Label = r.Name });
            }
            list.Add(new Interactable { Kind = TargetKind.Room, Pos = r.Spot, Radius = r.Id is "grove" or "canopy" or "bridge" ? 3.4f : 2.8f, Room = r, Label = r.Name });
            foreach (var st in r.Props.Where(p => p.Kind == PropKind.Stair))
                list.Add(new Interactable { Kind = TargetKind.Stair, Pos = st.C, Radius = 3f, Room = r, Label = d.Id == "crown" ? "the stair down to the bridge" : "the stair up to the observation crown" });
            if (r.Id == "crown")
                foreach (var seat in r.Props.Where(p => p.Kind == PropKind.Seat))
                    list.Add(new Interactable { Kind = TargetKind.Seat, Pos = seat.C - new Vector2(2.6f, 0), Radius = 2.6f, Room = r, Label = "the seat" });
        }
        if (d.Id != "crown")
            foreach (var l in d.Lifts)
                list.Add(new Interactable { Kind = TargetKind.Lift, Pos = new Vector2(l.X, 0), Radius = Plan.LiftSize / 2 - 0.4f, Lift = l, Label = l.Name });
        if (!d.IsSub)
            foreach (var x in d.Hatches)
                list.Add(new Interactable { Kind = TargetKind.Hatch, Pos = new Vector2(x, SpineView.HatchY(d)), Radius = 1.9f, HatchX = x, Label = "crawlway hatch" });
        if (d.Tram != null)
            foreach (var s in d.Tram.Stations)
                list.Add(new Interactable { Kind = TargetKind.Station, Pos = new Vector2(s.X, d.Tram.LaneY1 + 1.2f), Radius = 2.6f, Station = s, Label = "tram stop: " + s.Name });
        if (d.HasCore)
            list.Add(new Interactable { Kind = TargetKind.Core, Pos = Plan.Core + new Vector2(0, -Plan.CoreRadius + 1.6f), Radius = 2.2f, Label = "the mind core" });
        // the crown's own stair spot (round room has a stair prop) is covered above
        return list;
    }

    public IEnumerable<Interactable> InteractablesOn(string levelId)
    {
        foreach (var i in _static[levelId]) yield return i;
        foreach (var c in _crew)
            if (c.Level == levelId && !c.InLift)
                yield return new Interactable { Kind = TargetKind.Crew, Pos = c.U, Radius = c.Def.Thinker ? 3.2f : 2.6f, Crew = c, Label = c.Title };
    }

    private void CheckReachability()
    {
        foreach (var level in Plan.AllLevels)
        {
            var nav = _navs[level.Id];
            Vector2 from = level.Id == "crown" ? new Vector2(-10, 0) : new Vector2((level.SpineX0 + level.SpineX1) / 2, 0);
            foreach (var i in _static[level.Id])
            {
                if (i.Kind == TargetKind.Locked) continue;
                var p = nav.Path(from, i.Pos);
                if (p == null || p.Count == 0 || p[^1].DistanceTo(i.Pos) > i.Radius)
                    GD.Print($"Ark layout note: {level.Id} {i.Kind} '{i.Label}' at {i.Pos} is not reachable on foot");
            }
        }
    }

    public bool IsLockedForPlayer(RoomPlan r)
    {
        if (!r.IsLocked) return false;
        var s = G.Session;
        return r.Id switch
        {
            "brain" => !s.State.Research.Completed.Any(id => id.StartsWith("mind", StringComparison.OrdinalIgnoreCase)),
            "xeno" => !s.State.Flags.FirstTypeIMet,
            "lumen" => false, // only the player and Atlas may enter: always open to you
            _ => r.LockedUntil != null,
        };
    }

    private void UpdateLocks(bool force)
    {
        foreach (var level in Plan.AllLevels)
            foreach (var r in level.Rooms.Where(r => r.IsLocked))
            {
                bool locked = IsLockedForPlayer(r);
                bool was = _lockedNow.Contains(level.Id + r.Id);
                if (locked == was && !force) continue;
                if (locked) _lockedNow.Add(level.Id + r.Id); else _lockedNow.Remove(level.Id + r.Id);
                _navs[level.Id].SetDoorLocked(r.Id, locked);
            }
    }

    // ================================================================== crew routines

    private Vector2 CrewStart(CrewDef def, int seed)
    {
        var level = LevelById(def.Level);
        var room = level.Room(def.WorkRoom);
        var at = room != null ? WorkSpot(room, seed) : new Vector2(level.SpineX0 + 20, 0);
        return _navs[level.Id].Nearest(at, 10) ?? at;
    }

    private Vector2 WorkSpot(RoomPlan room, int seed)
    {
        var nav = _navs[room.Deck.Id];
        var i = room.Inner.Grow(-2);
        for (int k = 0; k < 12; k++)
        {
            var at = i.Position + new Vector2(ArkUtil.Hash(seed * 31 + k) * i.Size.X, ArkUtil.Hash(seed * 31 + k + 7) * i.Size.Y);
            if (nav.Walkable(at) && at.DistanceTo(room.Spot) > 2.5f) return at;
        }
        return nav.Nearest(room.Spot + new Vector2(2.5f, 0), 8) ?? room.Spot;
    }

    /// <summary>Where a crew member wants to be right now: work, the communal hall, or the charging alcoves at night.</summary>
    public (string Level, Vector2 At) CrewGoal(CrewMachine c)
    {
        var def = c.Def;
        float f = Mathf.PosMod(DayFrac + ArkUtil.Hash(c.Seed * 13) * 0.06f, 1f);
        string where = f < 0.42f ? "work" : f < 0.54f ? "commons" : f < 0.76f ? "work" : f < 0.97f ? "alcoves" : "work";
        if (def.Patrol && where == "commons") where = "work";
        var d2 = Plan.Deck(2);
        if (where != "work")
        {
            var room = d2.Room(where);
            if (room != null) return (d2.Id, WorkSpot(room, c.Seed + (where == "alcoves" ? 100 : 200)));
        }
        var level = LevelById(def.Level);
        var work = level.Room(def.WorkRoom);
        if (def.Patrol) return (level.Id, new Vector2(level.SpineX0 + 10 + ArkUtil.Hash(c.Seed) * (level.SpineX1 - level.SpineX0 - 20), 0));
        return (level.Id, work != null ? WorkSpot(work, c.Seed) : new Vector2(level.SpineX0 + 10, 0));
    }

    public Vector2 NearestLift(string levelId, Vector2 from)
    {
        var level = LevelById(levelId);
        var lifts = level.Lifts.Count > 0 ? level.Lifts : Plan.Lifts;
        var best = lifts.OrderBy(l => Mathf.Abs(l.X - from.X)).First();
        return new Vector2(best.X, 0);
    }

    public Vector2 LiftPosOn(string levelId, Vector2 liftU)
    {
        var level = LevelById(levelId);
        var lifts = level.Lifts.Count > 0 ? level.Lifts : Plan.Lifts;
        var best = lifts.OrderBy(l => Mathf.Abs(l.X - liftU.X)).First();
        return new Vector2(best.X, 0);
    }

    // ================================================================== events

    private void OnPanelChanged(string? id)
    {
        bool closed = id == null && _panelOpen;
        _panelOpen = id != null;
        if (closed && _afterPanelHint != null) { var h = _afterPanelHint; _afterPanelHint = null; G.Say(h); }
        if (id == null) return;
        switch (G.Ui.GuidedWalkStep)
        {
            case 1 when id == "grove":
                G.Atlas(AtlasEvent.GroveIntro); SetStep(2);
                _afterPanelHint = "Next, the research wing. The tram stop is just outside the Grove; ride it aft to the Research wing.";
                break;
            case 2 when id == "research":
                G.Atlas(AtlasEvent.LabIntro); SetStep(3);
                _afterPanelHint = "Now up to Deck 1, Command. Any lift will take you; the map room is beside the middle lift.";
                break;
            case 3 when id == "map":
                G.Atlas(AtlasEvent.MapIntro); SetStep(4);
                _afterPanelHint = "The bridge is at the bow of this deck. When you are ready, give the order.";
                break;
            case 4 when id == "bridge" && !_bridgeIntroDone:
                _bridgeIntroDone = true; G.Atlas(AtlasEvent.BridgeIntro);
                break;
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
        switch (e)
        {
            case AtlasLine { Event: AtlasEvent.FirstLife }: _firstLifeSpokenAt = Time; break;
            case TypeIIWarning: Alert = true; break;
            case ResearchCompleted or GameWon: UpdateLocks(false); break;
            case EncounterStarted: UpdateLocks(false); break;
        }
    }

    // ================================================================== frame

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, 0.1f);
        Time += dt;
        if (AtlasSpeaking > 0) AtlasSpeaking -= dt;
        if (SpeakerTime > 0 && (SpeakerTime -= dt) <= 0) Speaker = null;
        if (BubbleTime > 0) BubbleTime -= dt;

        if (_walkHintAt >= 0 && Time >= _walkHintAt)
        {
            _walkHintAt = -1;
            G.Say("Your sleeve is fitted, Commander. Walk with me: out of the medical bay, then a lift down to Deck 3. The Grove first. I will light the way.");
        }

        UpdateShipState(dt);
        if ((int)(Time * 2) != (int)((Time - dt) * 2)) UpdateLocks(false);

        if (Transition != null) UpdateTransition(dt);
        else if (Ride != null) UpdateRide(dt);
        else if (!Busy) UpdatePlayer(dt);
        else _player.Walking = false;

        if (!_panelOpen)
            foreach (var c in _crew)
            {
                c.Simulate(dt, this, c.Level == Level.Id ? PlayerU : null);
                c.Visible = c.Level == Level.Id && !c.InLift;
            }

        UpdateDoors(dt);
        UpdateTargets();
        if (!Busy && Input.IsActionJustPressed("ark_interact")) Interact(Near);
        if (!Busy && Input.IsActionJustPressed("ark_map")) ToggleShipMap();

        UpdateGuide(dt);
        UpdateLife();
        UpdateAtlasLight(dt, false);
        UpdateCamera(dt);

        if (_shotPath != null && Time >= _shotAt)
        {
            var path = _shotPath;
            _shotPath = null;
            ArkUtil.ShootAndQuit(this, path);
        }
    }

    private void UpdateShipState(float dt)
    {
        var s = G.Session;
        DayFrac = _debugNight >= 0 ? _debugNight : (float)Mathf.PosMod(s.State.OpenTimeSeconds / DayLengthSeconds, 1.0);
        float f = DayFrac;
        float n = f < 0.74f ? 0 : f < 0.79f ? (f - 0.74f) / 0.05f : f < 0.95f ? 1 : f < 1f ? 1 - (f - 0.95f) / 0.05f : 0;
        Night = Mathf.MoveToward(Night, n, dt * 0.5f);
        Alert = _debugAlert || s.Expedition is { Stage: EncounterStage.TypeIIWarnings };
        // repairs: after a fleet loss or a high-threat run, for about two in-world years
        var last = s.RunHistory.Count > 0 ? s.RunHistory[^1] : null;
        Repairs = _debugRepair || (last != null && s.WorldMonth - last.EndedMonth < 24 &&
            (last.Outcome is RunOutcome.FleetLostDestroyed or RunOutcome.FleetLostEvacuated or RunOutcome.FleetLostRecallRefused || last.FinalThreat >= 60));
        GateNear = s.Gates.Any(g => g.StateAt(s.WorldMonth) == GateState.Open || g.MonthsUntilReached(s.WorldMonth) < 6);

        var col = Colors.White.Lerp(new Color(0.52f, 0.56f, 0.72f), Night * 0.85f);
        if (Alert)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time * 4f);
            col *= new Color(1f, 0.52f + 0.12f * pulse, 0.48f + 0.1f * pulse);
        }
        _mood.Color = _mood.Color.Lerp(col, 1f - Mathf.Exp(-4f * dt));
        ArkAudio.Alert(Alert);
    }

    // ================================================================== movement

    private void UpdatePlayer(float dt)
    {
        var dir = Input.GetVector("ark_left", "ark_right", "ark_up", "ark_down");
        var nav = _navs[Level.Id];
        float speed = Plan.WalkSpeed;
        if (dir.LengthSquared() > 0.01f)
        {
            _path = null;
            _pending = null;
            Step(nav, dir.LimitLength(1) * speed * dt);
            _player.Heading = dir.Angle();
            _player.Walking = true;
        }
        else if (_path != null && _path.Count > 0)
        {
            var to = _path[0] - PlayerU;
            float step = speed * dt;
            if (to.Length() <= step)
            {
                PlayerU = _path[0];
                _path.RemoveAt(0);
            }
            else
            {
                PlayerU += to.Normalized() * step;
                _player.Heading = to.Angle();
            }
            _player.Walking = true;
            if (_pending != null && PlayerU.DistanceTo(PendingPos()) <= Mathf.Max(0.6f, _pending.Radius * 0.55f))
            {
                _path = null;
                var use = _pending;
                _pending = null;
                Interact(use);
            }
        }
        else
        {
            _player.Walking = false;
            if (_path != null)
            {
                _path = null;
                if (_pending != null)
                {
                    var use = _pending;
                    _pending = null;
                    if (PlayerU.DistanceTo(PendingPos(use)) <= use.Radius + 1.5f) Interact(use);
                }
            }
        }
        _player.Position = PlayerU * U;
    }

    private Vector2 PendingPos(Interactable? i = null)
    {
        i ??= _pending!;
        return i.Kind == TargetKind.Crew && i.Crew != null ? i.Crew.U : i.Pos;
    }

    private void Step(ArkNav nav, Vector2 step)
    {
        var p = PlayerU;
        if (nav.Walkable(p + step)) { PlayerU = p + step; return; }
        if (nav.Walkable(new Vector2(p.X + step.X, p.Y))) p.X += step.X;
        if (nav.Walkable(new Vector2(p.X, p.Y + step.Y))) p.Y += step.Y;
        PlayerU = p;
    }

    /// <summary>Walks the player to a point along the corridors (mouse click, scripts). Returns false if unreachable.</summary>
    public bool WalkTo(Vector2 targetU, Interactable? use = null)
    {
        var nav = _navs[Level.Id];
        var path = nav.Path(PlayerU, targetU);
        if (path == null) return false;
        _path = path;
        _pending = use;
        return true;
    }

    public bool Walking => _path != null && _path.Count > 0;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.Pressed)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) { _zoomTarget = Mathf.Clamp(_zoomTarget * 1.12f, MinZoom, MaxZoom); GetViewport().SetInputAsHandled(); return; }
            if (mb.ButtonIndex == MouseButton.WheelDown) { _zoomTarget = Mathf.Clamp(_zoomTarget / 1.12f, MinZoom, MaxZoom); GetViewport().SetInputAsHandled(); return; }
            if (mb.ButtonIndex == MouseButton.Left && !Busy)
            {
                ClickAt(GetViewport().GetCanvasTransform().AffineInverse() * mb.Position / U);
                GetViewport().SetInputAsHandled();
            }
        }
    }

    /// <summary>Keys for the Ark's own overlays (lift/tram/hatch menu, ship map, tram ride) run before the panel host sees them.</summary>
    public override void _Input(InputEvent e)
    {
        if (_panelOpen) return;
        if (Menu.Visible && e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (k.PhysicalKeycode == Key.E) { Menu.PressFocused(); GetViewport().SetInputAsHandled(); return; }
            if (k.PhysicalKeycode is >= Key.Key1 and <= Key.Key6) { Menu.PressIndex((int)(k.PhysicalKeycode - Key.Key1)); GetViewport().SetInputAsHandled(); return; }
        }
        bool back = e.IsActionPressed("ark_back") || e.IsActionPressed("ui_cancel");
        if (back)
        {
            if (Ride != null) { SkipRide(); GetViewport().SetInputAsHandled(); }
            else if (Menu.Visible) { Menu.Close(); GetViewport().SetInputAsHandled(); }
            else if (ShipMap.Visible) { ShipMap.Visible = false; GetViewport().SetInputAsHandled(); }
            return;
        }
        if (ShipMap.Visible && e.IsActionPressed("ark_map")) { ShipMap.Visible = false; GetViewport().SetInputAsHandled(); return; }
        if (Ride != null && (e.IsActionPressed("ark_interact") || e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }))
        {
            SkipRide();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>A click on the deck: use a thing if you clicked it, otherwise walk to the spot.</summary>
    public void ClickAt(Vector2 u)
    {
        Interactable? hit = null;
        float best = float.MaxValue;
        foreach (var i in InteractablesOn(Level.Id))
        {
            float d = i.Pos.DistanceTo(u);
            float reach = Mathf.Max(i.Radius * 0.9f, 2.0f);
            if (i.Kind == TargetKind.Lift) reach = Plan.LiftSize / 2;
            if (d < reach && d < best) { best = d; hit = i; }
        }
        if (hit != null)
        {
            if (PlayerU.DistanceTo(PendingPos(hit)) <= hit.Radius) { Interact(hit); return; }
            var aim = hit.Kind == TargetKind.Locked ? hit.Pos : hit.Pos;
            if (!WalkTo(aim, hit)) Say("You cannot reach that from here.");
            return;
        }
        if (!WalkTo(u)) _path = null;
    }

    // ================================================================== using things

    private void UpdateTargets()
    {
        Near = null;
        Prompt = "";
        if (Busy) return;
        float best = float.MaxValue;
        foreach (var i in InteractablesOn(Level.Id))
        {
            float d = PlayerU.DistanceTo(i.Pos);
            if (d > i.Radius) continue;
            if (i.Kind == TargetKind.Room && i.Room!.IsLocked && IsLockedForPlayer(i.Room)) continue;
            float score = d - (i.Kind == TargetKind.Crew ? 0.3f : 0);
            if (score < best) { best = score; Near = i; }
        }
        if (Near == null) return;
        Prompt = Near.Kind switch
        {
            TargetKind.Room when Near.Room!.Panel != null => $"E: use {The(Near.Room.Name)}",
            TargetKind.Room => $"E: look around {The(Near.Room!.Name)}",
            TargetKind.Locked => IsLockedForPlayer(Near.Room!) ? "E: try the door" : "",
            TargetKind.Lift => $"E: {Near.Lift!.Name.ToLowerInvariant()}",
            TargetKind.Station => "E: call the tram",
            TargetKind.Hatch => "E: crawlway hatch",
            TargetKind.Stair => "E: " + Near.Label,
            TargetKind.Seat => "E: sit and listen",
            TargetKind.Core => "E: the mind core",
            TargetKind.Crew => $"E: talk to {(Near.Crew!.Def.Name ?? "the " + Near.Crew.Def.Role)}",
            _ => "",
        };
        if (Prompt.Length == 0) Near = null;
    }

    public void Interact(Interactable? i)
    {
        if (i == null || Busy) return;
        _player.Walking = false;
        ArkAudio.Beep("use");
        switch (i.Kind)
        {
            case TargetKind.Room: UseRoom(i.Room!); break;
            case TargetKind.Locked:
                if (IsLockedForPlayer(i.Room!)) { ArkAudio.Beep("deny"); Say($"{i.Room!.Name}: locked until {i.Room.LockedUntil ?? "further notice"}."); }
                break;
            case TargetKind.Lift: Menu.OpenLift(i.Lift!); break;
            case TargetKind.Station: Menu.OpenTram(i.Station!); break;
            case TargetKind.Hatch: UseHatch(i.HatchX); break;
            case TargetKind.Stair: UseStair(); break;
            case TargetKind.Seat:
                _path = null;
                GameSettings.MarkVisited("crown");
                G.OpenPanel("crown");
                break;
            case TargetKind.Core: Say(ArkContent.CoreLine); break;
            case TargetKind.Crew:
                var c = i.Crew!;
                Speaker = c;
                SpeakerLine = (c.Def.Name != null ? c.Def.Name + ": " : "") + c.NextLine();
                SpeakerTime = 5.5f;
                c.TalkHold = 5.5f;
                break;
        }
    }

    private static string The(string name)
    {
        var n = name.StartsWith("The ") ? name.Substring(4) : name;
        if (n.Length > 1 && !(char.IsUpper(n[0]) && n.Contains("'"))) n = char.ToLowerInvariant(n[0]) + n.Substring(1);
        if (name.StartsWith("The Great") || name.StartsWith("Lumen") || name.StartsWith("Archive")) n = name.StartsWith("The ") ? name.Substring(4) : name;
        return "the " + n;
    }

    private void UseRoom(RoomPlan r)
    {
        if (r.Panel != null && !(r.IsLocked && IsLockedForPlayer(r)))
        {
            _path = null;
            GameSettings.MarkVisited(r.Panel);
            G.OpenPanel(r.Panel);
            return;
        }
        var line = ArkContent.LineFor(r);
        if (!string.IsNullOrEmpty(line)) Say(line);
    }

    public void Say(string text)
    {
        Bubble = text;
        BubbleTime = Mathf.Clamp(2.5f + text.Length * 0.05f, 3f, 8f);
    }

    private void UseHatch(float x)
    {
        if (Level.IsSub) return;
        int n = Level.Number;
        if (n <= 1) Crawl(x, 2);
        else if (n >= 4) Crawl(x, 3);
        else Menu.OpenHatch(x, n);
    }

    public void Crawl(float x, int toDeck)
    {
        var to = Plan.Deck(toDeck);
        StartTransition("hatch", $"Crawlway to Deck {to.Number}: {to.Name}", () => SetLevel(to, new Vector2(x, SpineView.HatchY(to) - 1.6f)));
        ArkAudio.Beep("hatch");
    }

    private void UseStair()
    {
        if (Level.Id == "crown")
        {
            var d1 = Plan.Deck(1);
            var stair = d1.Room("bridge")?.Props.FirstOrDefault(p => p.Kind == PropKind.Stair);
            StartTransition("stair", "Deck 1: Command", () => SetLevel(d1, stair != null ? stair.C + new Vector2(4.2f, -1) : new Vector2(d1.SpineX1, 0)));
        }
        else
            StartTransition("stair", "Observation crown", () => SetLevel(Plan.Crown, new Vector2(-8.5f, 0)));
    }

    public void RideLift(LiftPlan lift, DeckPlan to)
    {
        Menu.Close();
        if (to == Level) return;
        ArkAudio.Beep("lift");
        StartTransition("lift", to.Title, () => SetLevel(to, LiftPosOn(to.Id, new Vector2(lift.X, 0)) + new Vector2(0, 0.5f)));
    }

    public void StartTransition(string kind, string title, Action swap)
    {
        _path = null;
        _pending = null;
        Transition = new TransitionState { Kind = kind, Title = title, Swap = swap, Duration = kind == "lift" ? 1.3f : 1.0f };
    }

    private void UpdateTransition(float dt)
    {
        var t = Transition!;
        t.T += dt;
        if (!t.Swapped && t.T >= t.Duration / 2)
        {
            t.Swapped = true;
            try { t.Swap?.Invoke(); }
            catch (Exception e) { GD.PrintErr("Ark transition failed: " + e); }
        }
        if (t.T >= t.Duration) Transition = null;
    }

    // ------------------------------------------------------------------ tram

    public void RideTram(TramStation from, TramStation to)
    {
        Menu.Close();
        if (from == to) return;
        ArkAudio.Beep("tram");
        Ride = new TramRideState { FromX = from.X, ToX = to.X, To = to, ToName = to.Name, Duration = 2.5f + Mathf.Abs(to.X - from.X) / 60f };
    }

    private void UpdateRide(float dt)
    {
        var r = Ride!;
        r.T += dt;
        TramCarX = Mathf.Lerp(r.FromX, r.ToX, Mathf.SmoothStep(0, 1, Mathf.Clamp(r.T / r.Duration, 0, 1)));
        if (r.T >= r.Duration) FinishRide();
    }

    public void SkipRide() { if (Ride != null) FinishRide(); }

    private void FinishRide()
    {
        var r = Ride!;
        Ride = null;
        TramCarX = r.ToX;
        var lane = Level.Tram;
        SetLevel(Level, new Vector2(r.ToX, (lane?.LaneY1 ?? -4) + 1.6f));
    }

    // ------------------------------------------------------------------ ship map and waypoints

    public void ToggleShipMap()
    {
        ShipMap.Visible = !ShipMap.Visible;
        if (ShipMap.Visible) ShipMap.GrabFocus();
    }

    public void SetWaypoint(DeckPlan level, RoomPlan? room, Vector2 at)
    {
        Waypoint = (level.Id, at, room?.Name ?? "Waypoint");
        _guideRefresh = 0;
        ArkAudio.Beep("waypoint");
    }

    public void ClearWaypoint() => Waypoint = null;

    private void UpdateGuide(float dt)
    {
        var ui = G.Ui;
        if (ui.GuidedWalkStep is >= 1 and <= 4 && G.Session.Expedition != null) SetStep(5);

        // Atlas points out the mind core the first time you pass the middle lift during the walk
        if (ui.GuidedWalkStep is >= 1 and <= 4 && Level.HasCore && !G.Session.HasFlag("ark-core-pointed"))
        {
            var mid = Plan.Lifts.Count > 1 ? Plan.Lifts[1].X : Plan.Core.X;
            if (Mathf.Abs(PlayerU.X - mid) < 11 && Mathf.Abs(PlayerU.Y) < 10)
            {
                G.Session.SetFlag("ark-core-pointed");
                G.Say(ArkContent.CorePointOut);
            }
        }

        if (Waypoint is { } w && w.Level == Level.Id && PlayerU.DistanceTo(w.At) < 3.5f) Waypoint = null;
        Target = Waypoint ?? GuidedTarget();

        _guideRefresh -= dt;
        if (_guideRefresh > 0) return;
        _guideRefresh = 0.4f;
        GuidePath.Clear();
        if (Target is not { } t || Busy) return;
        var goal = LocalGoal(t);
        var path = _navs[Level.Id].Path(PlayerU, goal);
        if (path != null) { GuidePath.Add(PlayerU); GuidePath.AddRange(path); }
    }

    /// <summary>The point on this level to walk toward for a target that may be on another level.</summary>
    public Vector2 LocalGoal((string Level, Vector2 At, string Label) t)
    {
        if (t.Level == Level.Id) return t.At;
        if (Level.Id == "crown") return new Vector2(-12, 0);
        if (Level.Id == "keel" || t.Level == "keel") return new Vector2(Plan.Lifts[0].X, 0);
        if (t.Level == "crown")
        {
            if (Level.Number == 1) return Level.Room("bridge")?.Props.FirstOrDefault(p => p.Kind == PropKind.Stair)?.C ?? NearestLift(Level.Id, PlayerU);
        }
        return NearestLift(Level.Id, PlayerU);
    }

    public string GoalHint((string Level, Vector2 At, string Label) t)
    {
        if (t.Level == Level.Id) return t.Label;
        var to = LevelById(t.Level);
        if (Level.Id == "crown") return "Take the stair down to the bridge";
        if (t.Level == "crown") return Level.Number == 1 ? "Take the stair from the bridge to the crown" : "Take a lift to Deck 1";
        return $"Take a lift to {to.Title}";
    }

    private (string Level, Vector2 At, string Label)? GuidedTarget()
    {
        var d3 = Plan.Deck(3);
        var d1 = Plan.Deck(1);
        switch (G.Ui.GuidedWalkStep)
        {
            case 1:
            {
                var grove = d3.Room("grove");
                return grove == null ? null : (d3.Id, grove.Spot, "The Great Grove");
            }
            case 2:
            {
                var wing = d3.Room("wing");
                if (wing == null) return null;
                // first the tram from the Grove stop, then the hall itself
                var stop = d3.Tram?.Stations.FirstOrDefault(s => s.Id == "t-grove");
                if (Level == d3 && stop != null && PlayerU.X > wing.Rect.End.X + 20)
                    return (d3.Id, new Vector2(stop.X, d3.Tram!.LaneY1 + 1.2f), "Tram stop: Grove (ride to the Research wing)");
                return (d3.Id, wing.Spot, "Research wing hall");
            }
            case 3:
            {
                var map = d1.Room("map");
                return map == null ? null : (d1.Id, map.Spot, "The map room");
            }
            case 4:
            {
                var bridge = d1.Room("bridge");
                return bridge == null ? null : (d1.Id, bridge.Spot, "The bridge");
            }
        }
        return null;
    }

    public string Objective()
    {
        if (Waypoint is { } w) return "Waypoint: " + GoalHint(w);
        bool onD3 = Level.Number == 3 && !Level.IsSub;
        bool onD1 = Level.Number == 1 && !Level.IsSub;
        return G.Ui.GuidedWalkStep switch
        {
            1 => onD3 ? "Walk to the Great Grove at the bow and look around." : "Leave the medical bay and take a lift down to Deck 3: Science & Life.",
            2 => !onD3 ? "Return to Deck 3 and find the research wing." : Target is { } t && t.Label.StartsWith("Tram") ? "Take the tram from the Grove stop to the Research wing." : "Open the research wing hall.",
            3 => onD1 ? "Find the map room, beside the middle lift." : "Take a lift up to Deck 1: Command.",
            4 => onD1 ? "Go to the bridge at the bow and launch the first expedition." : "Take a lift up to Deck 1, then go to the bridge.",
            _ => "",
        };
    }

    // ================================================================== doors, life, Atlas, camera

    private void UpdateDoors(float dt)
    {
        foreach (var r in Level.Rooms)
        {
            if (r.Round) continue;
            bool locked = r.IsLocked && IsLockedForPlayer(r);
            bool want = false;
            if (!locked)
            {
                if (PlayerU.DistanceTo(r.DoorPos) < 4.2f) want = true;
                else if (r.Id != "lumen")
                    foreach (var c in _crew)
                        if (c.Level == Level.Id && !c.InLift && c.U.DistanceTo(r.DoorPos) < 3.2f) { want = true; break; }
            }
            DoorOpen.TryGetValue(r, out float o);
            float n = Mathf.MoveToward(o, want ? 1 : 0, dt * 3.2f);
            if (want && o == 0) ArkAudio.Door(true);
            DoorOpen[r] = n;
        }
    }

    private void UpdateLife()
    {
        var res = G.Session.Resources;
        int count = res.LifeSamples > 0 || res.LifePieces.Count > 0 ? Math.Clamp(Math.Max(1, res.LifePieces.Count), 1, 12) : 0;
        if (_debugLife >= 0) { LifeCount = Math.Min(_debugLife, 12); return; }
        LifeCount = count;
        if (count > 0 && !G.Ui.FirstLifeShown)
        {
            G.Ui.FirstLifeShown = true;
            if (Time - _firstLifeSpokenAt > 60) G.Atlas(AtlasEvent.FirstLife);
            G.Save();
        }
    }

    /// <summary>Atlas lives in the walls: his light sits on the wall nearest to you, and moves with you.</summary>
    private void UpdateAtlasLight(float dt, bool snap)
    {
        var p = PlayerU;
        Rect2 a;
        var room = Level.RoomAt(p);
        if (room != null && !room.Round) a = room.Inner;
        else if (room != null && room.Round) a = room.Rect.Grow(-2.2f);
        else a = Level.Spine;
        float dl = p.X - a.Position.X, dr = a.End.X - p.X, dtop = p.Y - a.Position.Y, db = a.End.Y - p.Y;
        float min = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(dtop, db));
        Vector2 target;
        bool horizontal;
        if (min == dtop) { target = new Vector2(p.X, a.Position.Y); horizontal = true; }
        else if (min == db) { target = new Vector2(p.X, a.End.Y); horizontal = true; }
        else if (min == dl) { target = new Vector2(a.Position.X, p.Y); horizontal = false; }
        else { target = new Vector2(a.End.X, p.Y); horizontal = false; }
        if (horizontal) target.X = Mathf.Clamp(target.X, a.Position.X + 3, a.End.X - 3);
        else target.Y = Mathf.Clamp(target.Y, a.Position.Y + 3, a.End.Y - 3);

        if (snap) { AtlasPos = target; AtlasHorizontal = horizontal; AtlasAlpha = 1f; return; }
        bool far = AtlasPos.DistanceTo(target) > 14 || horizontal != AtlasHorizontal;
        if (far)
        {
            AtlasAlpha = Mathf.MoveToward(AtlasAlpha, 0f, dt * 5f);
            if (AtlasAlpha <= 0.02f) { AtlasPos = target; AtlasHorizontal = horizontal; }
        }
        else
        {
            AtlasAlpha = Mathf.MoveToward(AtlasAlpha, 1f, dt * 4f);
            AtlasPos = AtlasPos.Lerp(target, 1f - Mathf.Exp(-5f * dt));
        }
    }

    private void UpdateCamera(float dt)
    {
        if (!Busy || Transition != null)
        {
            float zi = Input.GetActionStrength("ark_zoom_in") - Input.GetActionStrength("ark_zoom_out");
            if (Mathf.Abs(zi) > 0.05f) _zoomTarget = Mathf.Clamp(_zoomTarget * Mathf.Exp(zi * dt * 1.6f), MinZoom, MaxZoom);
        }
        float z = Mathf.Lerp(_camera.Zoom.X, _zoomTarget, 1f - Mathf.Exp(-8f * dt));
        _camera.Zoom = new Vector2(z, z);
        _camera.Position = PlayerU * U;
        _stars.CamCenter = _camera.GetScreenCenterPosition();
        _stars.ViewScale = 1f / z;
    }

    // ================================================================== debug

    private void ReadDebug()
    {
        _shotPath = OS.GetEnvironment("ASC_DEBUG_SHOT");
        if (string.IsNullOrEmpty(_shotPath)) _shotPath = null;
        string deck = OS.GetEnvironment("ASC_DEBUG_DECK");
        string sub = OS.GetEnvironment("ASC_DEBUG_SUB");
        if (!string.IsNullOrEmpty(sub)) deck = sub;
        DeckPlan? level = null;
        if (int.TryParse(deck, out int dn) && dn is >= 1 and <= 4) level = Plan.Deck(dn);
        else if (!string.IsNullOrEmpty(deck)) level = Plan.Level(deck);
        var pos = OS.GetEnvironment("ASC_DEBUG_POS").Split(',');
        Vector2? at = pos.Length == 2 && float.TryParse(pos[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)
            && float.TryParse(pos[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) ? new Vector2(x, y) : null;
        if (level != null || at != null)
        {
            level ??= Level;
            at ??= level.Id == "crown" ? new Vector2(-6, 0) : level.Id == "keel" ? new Vector2(70, 0) : new Vector2(Plan.Lifts[1].X, 0);
            SetLevel(level, at.Value);
        }
        if (float.TryParse(OS.GetEnvironment("ASC_DEBUG_ZOOM"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z) && z > 0)
        {
            _zoomTarget = Mathf.Clamp(z, 0.1f, 3f);
            _camera.Zoom = new Vector2(_zoomTarget, _zoomTarget);
        }
        if (int.TryParse(OS.GetEnvironment("ASC_DEBUG_LIFE"), out var life)) _debugLife = life;
        if (OS.GetEnvironment("ASC_DEBUG_SPEAK") == "1") AtlasSpeaking = 100;
        if (OS.GetEnvironment("ASC_DEBUG_ALERT") == "1") _debugAlert = true;
        if (OS.GetEnvironment("ASC_DEBUG_REPAIR") == "1") _debugRepair = true;
        if (OS.GetEnvironment("ASC_DEBUG_NIGHT") == "1") { _debugNight = 0.88f; Night = 1; }
        if (OS.GetEnvironment("ASC_DEBUG_SHIPMAP") == "1") CallDeferred(nameof(ToggleShipMap));
        if (OS.GetEnvironment("ASC_DEBUG_LIFTMENU") == "1") CallDeferred(nameof(DebugLiftMenu));
        if (OS.GetEnvironment("ASC_DEBUG_TRAM") == "1")
        {
            var d3 = Plan.Deck(3);
            SetLevel(d3, new Vector2(70, -2));
            var t = d3.Tram!;
            RideTram(t.Stations[0], t.Stations[^1]);
            Ride!.Duration = 6;
        }
        var wp = OS.GetEnvironment("ASC_DEBUG_WAYPOINT");
        if (!string.IsNullOrEmpty(wp))
            foreach (var lv in Plan.AllLevels)
                if (lv.Room(wp) is { } room) { SetWaypoint(lv, room, room.Spot); break; }
        if (OS.GetEnvironment("ASC_DEBUG_SCRIPT") == "1") AddChild(new ArkDebugScript(this) { Name = "DebugScript" });
        if (float.TryParse(OS.GetEnvironment("ASC_DEBUG_SHOT_AT"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sa)) _shotAt = sa;
        _camera.Position = PlayerU * U;
        _camera.ResetSmoothing();
    }

    private void DebugLiftMenu() => Menu.OpenLift(Plan.Lifts[1]);
}

/// <summary>World-space text: the interact prompt, the player's flavour lines, crew speech.</summary>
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
        float inv = 1f / Mathf.Max(0.3f, _hub.CamZoom);
        var me = _hub.PlayerU * ArkPlan.U;
        float lift = 22;
        if (_hub.BubbleTime > 0)
        {
            float a = Mathf.Clamp(_hub.BubbleTime * 2f, 0, 1);
            Bubble(me + new Vector2(0, -lift * inv), _hub.Bubble, 15, new Color(G.Bronze, a), new Color(G.Text, a), 380, inv);
            lift += 0;
        }
        else if (_hub.Prompt.Length > 0)
            Bubble(me + new Vector2(0, -lift * inv), _hub.Prompt, 14, G.Bronze, G.Text, 400, inv);
        if (_hub.Speaker != null && _hub.Speaker.Visible)
        {
            float a = Mathf.Clamp(_hub.SpeakerTime * 2f, 0, 1);
            Bubble(_hub.Speaker.Position + new Vector2(0, -_hub.Speaker.TopOffset * inv), _hub.SpeakerLine, 14,
                new Color(G.PanelEdge.Lightened(0.3f), a), new Color(G.Text, a), 330, inv);
        }
    }

    private void Bubble(Vector2 anchorBottom, string text, int size, Color edge, Color ink, float maxWidth, float scale)
    {
        DrawSetTransform(anchorBottom, 0, new Vector2(scale, scale));
        var sz = _font.GetMultilineStringSize(text, HorizontalAlignment.Left, maxWidth, size);
        var box = new Rect2(-sz.X / 2 - 10, -sz.Y - 14, sz.X + 20, sz.Y + 12);
        DrawRect(box, new Color(G.PanelBg, 0.92f * ink.A));
        DrawRect(box, edge, false, 1.5f);
        DrawMultilineString(_font, new Vector2(box.Position.X + 10, box.Position.Y + 6 + _font.GetAscent(size)), text,
            HorizontalAlignment.Left, maxWidth, size, -1, ink);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
