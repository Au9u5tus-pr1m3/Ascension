using System;
using System.Collections.Generic;
using Godot;

namespace Ascension.Game.Ark.Layout;

/// <summary>
/// Walkable area of one level as a half-unit grid, built from the plan: the spine, room interiors, doors, the mind-core
/// walkway, minus solid furniture (grown by the body radius). Used for collision and for click-to-walk (AStarGrid2D).
/// </summary>
public sealed class ArkNav
{
    public const float Cell = 0.5f;
    public const float Body = 0.7f;

    public readonly DeckPlan Deck;
    private readonly Vector2 _origin;
    private readonly int _w, _h;
    private readonly bool[] _walk;
    private readonly bool[] _locked;
    private readonly AStarGrid2D _astar = new();
    private readonly Dictionary<string, List<int>> _doorCells = new();

    public ArkNav(DeckPlan deck, ArkPlan plan)
    {
        Deck = deck;
        var bounds = deck.Bounds.Grow(4);
        _origin = bounds.Position;
        _w = (int)Mathf.Ceil(bounds.Size.X / Cell);
        _h = (int)Mathf.Ceil(bounds.Size.Y / Cell);
        _walk = new bool[_w * _h];
        _locked = new bool[_w * _h];
        Build(plan);

        _astar.Region = new Rect2I(0, 0, _w, _h);
        _astar.CellSize = Vector2.One;
        _astar.DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles;
        _astar.DefaultComputeHeuristic = AStarGrid2D.Heuristic.Octile;
        _astar.DefaultEstimateHeuristic = AStarGrid2D.Heuristic.Octile;
        _astar.Update();
        _astar.FillSolidRegion(_astar.Region, true);
        for (int i = 0; i < _walk.Length; i++)
            if (_walk[i]) _astar.SetPointSolid(new Vector2I(i % _w, i / _w), false);
    }

    private void Build(ArkPlan plan)
    {
        var d = Deck;
        if (d.Id == "crown")
        {
            var room = d.Rooms[0];
            FillCircle(room.Center, room.Rect.Size.X / 2 - 2 - Body, true);
        }
        else
        {
            Fill(new Rect2(d.SpineX0 + Body, d.SpineTop + Body, d.SpineX1 - d.SpineX0 - 2 * Body, d.SpineBottom - d.SpineTop - 2 * Body), true);
        }

        foreach (var r in d.Rooms)
        {
            if (r.Round) continue;
            Fill(r.Inner.Grow(-Body), true);
            if (r.Id == "canopy") Canopy(r);
        }
        foreach (var r in d.Rooms)
        {
            if (r.Round) continue;
            var cells = new List<int>();
            float half = r.DoorWidth / 2 - Body;
            float across = RoomPlan.Wall + 1.4f;
            var rect = r.DoorHorizontal
                ? new Rect2(r.DoorPos.X - half, r.DoorPos.Y - across, half * 2, across * 2)
                : new Rect2(r.DoorPos.X - across, r.DoorPos.Y - half, across * 2, half * 2);
            Fill(rect, true, cells);
            _doorCells[r.Id] = cells;
        }

        if (d.HasCore)
        {
            var c = plan.Core;
            float col = CoreColumn(plan);
            FillRing(c, col + Body, plan.CoreRadius - 0.5f - Body);
            Fill(new Rect2(c.X - 1.8f + Body, d.SpineBottom - 2, 3.6f - 2 * Body, c.Y - plan.CoreRadius - d.SpineBottom + 4), true);
        }

        foreach (var r in d.Rooms)
            foreach (var p in r.Props)
                if (p.Block)
                {
                    if (p.Kind is PropKind.HoloTable or PropKind.Tank or PropKind.SphereTank or PropKind.ReactorDisc or PropKind.Dish
                        or PropKind.RingDevice or PropKind.Gyro or PropKind.Rail or PropKind.Pump or PropKind.LightPillar)
                        FillCircle(p.C, Mathf.Min(p.R.Size.X, p.R.Size.Y) / 2 + Body * 0.8f, false);
                    else
                        Fill(Rotated(p).Grow(Body * 0.8f), false);
                }
    }

    /// <summary>Radius of the server column itself (the rest of the mind-core radius is the walkway).</summary>
    public static float CoreColumn(ArkPlan plan) => plan.CoreRadius * 0.6f;

    /// <summary>Axis-aligned bounds of a prop after its rotation (quarter turns swap w and h).</summary>
    public static Rect2 Rotated(Prop p)
    {
        float a = Mathf.PosMod(p.Rot, Mathf.Pi);
        bool swap = Mathf.Abs(a - Mathf.Pi / 2) < 0.4f;
        if (p.Kind is PropKind.Console or PropKind.Desk or PropKind.Shelf or PropKind.Pod or PropKind.Container
            or PropKind.Bench or PropKind.Counter or PropKind.WallScreen or PropKind.Sofa or PropKind.Locker or PropKind.Alcove
            or PropKind.Drawers or PropKind.HelixRack or PropKind.Capsule or PropKind.Cradle or PropKind.BodyFrame or PropKind.Lander
            or PropKind.Bed or PropKind.Piano or PropKind.Gantry or PropKind.AlgaeTank or PropKind.Rack or PropKind.Lectern)
            return p.R; // these are authored in their final orientation
        if (!swap) return p.R;
        var c = p.R.GetCenter();
        return new Rect2(c.X - p.R.Size.Y / 2, c.Y - p.R.Size.X / 2, p.R.Size.Y, p.R.Size.X);
    }

    private void Canopy(RoomPlan r)
    {
        // open floor over the Grove: walk only on the catwalks (perimeter, the entrance axis and a cross walk)
        var i = r.Inner;
        Fill(i.Grow(-Body), false);
        float cw = 4f;
        Fill(new Rect2(i.Position.X + Body, i.Position.Y + Body, i.Size.X - 2 * Body, cw - Body), true);
        Fill(new Rect2(i.Position.X + Body, i.End.Y - cw, i.Size.X - 2 * Body, cw - Body), true);
        Fill(new Rect2(i.Position.X + Body, i.Position.Y + Body, cw - Body, i.Size.Y - 2 * Body), true);
        Fill(new Rect2(i.End.X - cw - 6, i.Position.Y + Body, cw - Body, i.Size.Y - 2 * Body), true);
        Fill(new Rect2(i.Position.X + Body, r.DoorPos.Y - cw / 2 + Body, i.Size.X - 2 * Body, cw - 2 * Body), true);
        Fill(new Rect2(i.GetCenter().X - cw / 2 + Body, i.Position.Y + Body, cw - 2 * Body, i.Size.Y - 2 * Body), true);
    }

    // ------------------------------------------------------------------ rasterising

    private void Fill(Rect2 r, bool walk, List<int>? record = null)
    {
        if (r.Size.X <= 0 || r.Size.Y <= 0) return;
        int x0 = Math.Max(0, (int)Mathf.Ceil((r.Position.X - _origin.X) / Cell - 0.5f));
        int x1 = Math.Min(_w - 1, (int)Mathf.Floor((r.End.X - _origin.X) / Cell - 0.5f));
        int y0 = Math.Max(0, (int)Mathf.Ceil((r.Position.Y - _origin.Y) / Cell - 0.5f));
        int y1 = Math.Min(_h - 1, (int)Mathf.Floor((r.End.Y - _origin.Y) / Cell - 0.5f));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (record != null && !_walk[y * _w + x]) record.Add(y * _w + x);
                _walk[y * _w + x] = walk;
            }
    }

    private void FillCircle(Vector2 c, float radius, bool walk) => FillRing(c, -1, radius, walk);

    private void FillRing(Vector2 c, float r0, float r1, bool walk = true)
    {
        var b = new Rect2(c.X - r1, c.Y - r1, r1 * 2, r1 * 2);
        int x0 = Math.Max(0, (int)((b.Position.X - _origin.X) / Cell));
        int x1 = Math.Min(_w - 1, (int)((b.End.X - _origin.X) / Cell) + 1);
        int y0 = Math.Max(0, (int)((b.Position.Y - _origin.Y) / Cell));
        int y1 = Math.Min(_h - 1, (int)((b.End.Y - _origin.Y) / Cell) + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dist = CenterOf(x, y).DistanceTo(c);
                if (dist <= r1 && dist >= r0) _walk[y * _w + x] = walk;
            }
    }

    // ------------------------------------------------------------------ queries

    private Vector2 CenterOf(int x, int y) => _origin + new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
    private Vector2 CenterOf(Vector2I c) => CenterOf(c.X, c.Y);

    private bool CellOf(Vector2 u, out Vector2I c)
    {
        c = new Vector2I((int)Mathf.Floor((u.X - _origin.X) / Cell), (int)Mathf.Floor((u.Y - _origin.Y) / Cell));
        return c.X >= 0 && c.Y >= 0 && c.X < _w && c.Y < _h;
    }

    private bool Open(int x, int y) => _walk[y * _w + x] && !_locked[y * _w + x];

    public bool Walkable(Vector2 u) => CellOf(u, out var c) && Open(c.X, c.Y);

    /// <summary>The nearest walkable point within maxDist units, or null.</summary>
    public Vector2? Nearest(Vector2 u, float maxDist = 8f)
    {
        if (Walkable(u)) return u;
        if (!CellOf(u, out var c))
        {
            var b = Deck.Bounds;
            u = new Vector2(Mathf.Clamp(u.X, b.Position.X, b.End.X - 0.1f), Mathf.Clamp(u.Y, b.Position.Y, b.End.Y - 0.1f));
            if (!CellOf(u, out c)) return null;
        }
        int rMax = (int)(maxDist / Cell);
        Vector2? best = null;
        float bestD = float.MaxValue;
        for (int r = 1; r <= rMax; r++)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                    int x = c.X + dx, y = c.Y + dy;
                    if (x < 0 || y < 0 || x >= _w || y >= _h || !Open(x, y)) continue;
                    var p = CenterOf(x, y);
                    float dd = p.DistanceSquaredTo(u);
                    if (dd < bestD) { bestD = dd; best = p; }
                }
            if (best != null) return best;
        }
        return null;
    }

    /// <summary>A smoothed path in units from one point to another, or null when there is none.</summary>
    public List<Vector2>? Path(Vector2 from, Vector2 to)
    {
        var a = Nearest(from, 4f);
        var b = Nearest(to, 10f);
        if (a == null || b == null) return null;
        CellOf(a.Value, out var ca);
        CellOf(b.Value, out var cb);
        if (ca == cb) return new List<Vector2> { b.Value };
        var ids = _astar.GetIdPath(ca, cb);
        if (ids.Count == 0) return null;
        var pts = new List<Vector2>(ids.Count);
        foreach (var id in ids) pts.Add(CenterOf(id));
        pts[^1] = b.Value;
        // string-pull: keep only the corners we cannot see past
        var result = new List<Vector2>();
        var anchor = from;
        int i = 0;
        while (i < pts.Count)
        {
            int j = i;
            while (j + 1 < pts.Count && Clear(anchor, pts[j + 1])) j++;
            result.Add(pts[j]);
            anchor = pts[j];
            i = j + 1;
        }
        return result;
    }

    public bool Clear(Vector2 a, Vector2 b)
    {
        float len = a.DistanceTo(b);
        int n = Math.Max(1, (int)(len / (Cell * 0.5f)));
        for (int k = 1; k <= n; k++)
            if (!Walkable(a.Lerp(b, k / (float)n))) return false;
        return true;
    }

    public bool Reachable(Vector2 from, Vector2 to) => Path(from, to) != null;

    /// <summary>Opens or seals a room's doorway for walking and pathfinding.</summary>
    public void SetDoorLocked(string roomId, bool locked)
    {
        if (!_doorCells.TryGetValue(roomId, out var cells)) return;
        foreach (int i in cells)
        {
            if (_locked[i] == locked) continue;
            _locked[i] = locked;
            if (_walk[i]) _astar.SetPointSolid(new Vector2I(i % _w, i / _w), locked);
        }
    }
}
