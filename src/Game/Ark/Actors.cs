using System;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>The commander, seen from above: the only humanoid aboard, a small synthetic body.</summary>
public partial class PlayerBody : Node2D
{
    public bool Walking;
    public float Heading; // radians, 0 = facing +x
    private float _phase;
    private float _shown;

    public override void _Process(double delta)
    {
        _phase += (float)delta * (Walking ? 11f : 2f);
        _shown = Mathf.LerpAngle(_shown, Heading, 1f - Mathf.Exp(-14f * (float)delta));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var skin = new Color("cfd6de");
        var dark = new Color("56616e");
        float swing = Walking ? Mathf.Sin(_phase) * 7f : 0f;
        float bob = Walking ? 1f + Mathf.Abs(Mathf.Sin(_phase)) * 0.07f : 1f + Mathf.Sin(_phase) * 0.015f;

        DrawCircle(new Vector2(3, 5), 15, new Color(0, 0, 0, 0.35f));
        DrawSetTransform(Vector2.Zero, _shown, new Vector2(bob, bob));
        // feet
        DrawCircle(new Vector2(swing, -6), 4.2f, dark);
        DrawCircle(new Vector2(-swing, 6), 4.2f, dark);
        // hands
        DrawCircle(new Vector2(-swing * 0.8f + 2, -14), 3.4f, skin);
        DrawCircle(new Vector2(swing * 0.8f + 2, 14), 3.4f, skin);
        // shoulders and torso
        DrawSetTransform(Vector2.Zero, _shown, new Vector2(bob * 0.62f, bob * 1.15f));
        DrawCircle(Vector2.Zero, 12, skin);
        DrawSetTransform(Vector2.Zero, _shown, new Vector2(bob, bob));
        DrawRect(new Rect2(-7.5f, -3, 3, 6), G.Bronze);
        // head with a dark visor on the facing side
        DrawCircle(new Vector2(1, 0), 7.5f, new Color("e6ebf0"));
        DrawArc(new Vector2(1, 0), 5.5f, -0.9f, 0.9f, 10, new Color("1c2530"), 3.2f, true);
        DrawSetTransform(Vector2.Zero);
    }
}

public enum MachineKind { Research, War, Labour }

/// <summary>A crew member seen from above: a woken sleeper in a machine body. Never humanoid.</summary>
public partial class CrewMachine : Node2D
{
    private static readonly string[] ResearchLines =
    {
        "Forgive me, Commander. I was counting spectra and lost my place. No trouble. I will start again.",
        "I slept a very long time and woke to a backlog. I do not complain. Much.",
        "Good shift, Commander. Is it still the same shift? I believe it has been one long shift.",
        "If you see my relief, kindly tell them I am still here. I expect I always will be.",
    };
    private static readonly string[] WarLines =
    {
        "All quiet, Commander. I would welcome quiet for another century or so.",
        "They woke me to stand watch. I stand. I watch. Please ask Atlas when I may sit.",
        "The Wardens are ready. Tired, but ready. Thank you for asking.",
    };
    private static readonly string[] LabourLines =
    {
        "Mind the treads, Commander. Sorry. I have been hauling since before you woke.",
        "Three more crates, then the next three. Honest work. There is a great deal of it.",
        "I used to have a back to ache. I find I miss complaining about it.",
        "Pardon the noise. I will be finished soon. I have been saying that for some years.",
    };

    public MachineKind Kind;
    public bool Upper;
    public Vector2 A, B;
    public int Seed;
    private float _pause, _phase, _heading, _shown;
    private bool _toB = true;
    private int _lineIndex;
    private bool _moving;

    public CrewMachine(MachineKind kind, bool upper, Vector2 a, Vector2? b, int seed, float heading = 0)
    {
        Kind = kind; Upper = upper; A = a; B = b ?? a; Seed = seed;
        Position = a;
        _lineIndex = seed;
        _phase = seed * 1.7f;
        _heading = _shown = heading;
        _pause = 1f + ArkUtil.Hash(seed) * 3f;
    }

    public CrewMachine() { }

    public string NextLine()
    {
        var set = Kind switch { MachineKind.Research => ResearchLines, MachineKind.War => WarLines, _ => LabourLines };
        return set[_lineIndex++ % set.Length];
    }

    public float TopOffset => Kind == MachineKind.War ? 44 : 38;

    /// <summary>Called by the hub; paused while a panel is open.</summary>
    public void Step(float delta, Vector2 player)
    {
        _phase += delta;
        _moving = false;
        bool near = Position.DistanceTo(player) <= 75;
        if (near)
        {
            _heading = (player - Position).Angle();
        }
        else if (A != B)
        {
            if (_pause > 0) _pause -= delta;
            else
            {
                var to = (_toB ? B : A) - Position;
                float speed = Kind == MachineKind.War ? 26f : Kind == MachineKind.Labour ? 34f : 40f;
                if (to.Length() < 2f) { _toB = !_toB; _pause = 2f + ArkUtil.Hash(Seed + (int)(_phase * 3)) * 4f; }
                else
                {
                    Position += to.Normalized() * speed * delta;
                    _heading = to.Angle();
                    _moving = true;
                }
            }
        }
        _shown = Mathf.LerpAngle(_shown, _heading, 1f - Mathf.Exp(-5f * delta));
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawCircle(new Vector2(4, 6), Kind == MachineKind.Research ? 14 : 32, new Color(0, 0, 0, 0.3f));
        DrawSetTransform(Vector2.Zero, _shown);
        switch (Kind)
        {
            case MachineKind.Research: DrawResearch(); break;
            case MachineKind.War: DrawWar(); break;
            default: DrawLabour(); break;
        }
        DrawSetTransform(Vector2.Zero);
    }

    // Slim: a small hub with one lens and three long, thin, restless sensor arms.
    private void DrawResearch()
    {
        var body = new Color("9fb1c4");
        var dark = new Color("44566a");
        for (int i = 0; i < 3; i++)
        {
            float baseAng = -1.9f + i * 1.9f;
            float sway = Mathf.Sin(_phase * (0.9f + i * 0.35f) + i * 2f) * 0.35f;
            var elbow = Vector2.FromAngle(baseAng + sway) * 20f;
            var tip = elbow + Vector2.FromAngle(baseAng * 0.4f + sway * 2.2f) * 20f;
            DrawLine(Vector2.Zero, elbow, body, 1.8f, true);
            DrawLine(elbow, tip, body, 1.5f, true);
            DrawCircle(elbow, 2f, dark);
            DrawCircle(tip, 2.6f, i == 1 ? G.ColdGreen : G.DriveBlue);
        }
        DrawRect(new Rect2(-16, -3, 12, 6), dark);
        DrawCircle(Vector2.Zero, 9, body);
        DrawArc(Vector2.Zero, 9, 0, Mathf.Tau, 16, dark, 1.5f, true);
        DrawCircle(new Vector2(4, 0), 3.6f, G.DriveBlue);
        DrawCircle(new Vector2(4.6f, 0), 1.4f, new Color("0a1520"));
    }

    // Bulky and angular: an armoured wedge on four braced legs, shoulder pods, a copper sensor slit.
    private void DrawWar()
    {
        var hull = new Color("5a6472");
        var plate = new Color("3a424e");
        var legs = new Color("2a3038");
        float step = _moving ? Mathf.Sin(_phase * 5f) * 4f : 0f;
        DrawLine(new Vector2(-14, -18), new Vector2(-26 + step, -36), legs, 7);
        DrawLine(new Vector2(-14, 18), new Vector2(-26 - step, 36), legs, 7);
        DrawLine(new Vector2(14, -18), new Vector2(24 - step, -36), legs, 7);
        DrawLine(new Vector2(14, 18), new Vector2(24 + step, 36), legs, 7);
        DrawColoredPolygon(new[]
        {
            new Vector2(-30, -20), new Vector2(8, -28), new Vector2(40, 0), new Vector2(8, 28), new Vector2(-30, 20), new Vector2(-36, 0),
        }, hull);
        DrawColoredPolygon(new[]
        {
            new Vector2(-22, -12), new Vector2(4, -17), new Vector2(24, 0), new Vector2(4, 17), new Vector2(-22, 12),
        }, plate);
        DrawRect(new Rect2(-20, -34, 22, 10), plate);
        DrawRect(new Rect2(-20, 24, 22, 10), plate);
        DrawLine(new Vector2(2, -29), new Vector2(18, -29), legs, 4);
        DrawLine(new Vector2(2, 29), new Vector2(18, 29), legs, 4);
        DrawLine(new Vector2(22, -9), new Vector2(31, 0), G.Copper, 3);
        DrawLine(new Vector2(31, 0), new Vector2(22, 9), G.Copper, 3);
        DrawCircle(new Vector2(27 + Mathf.Sin(_phase * 0.9f) * 2f, Mathf.Sin(_phase * 0.9f) * 5f), 2.2f, G.Warn);
        DrawLine(new Vector2(-22, 0), new Vector2(2, 0), legs, 1.5f);
    }

    // Low and tracked: a flat chassis between two tread belts, hazard stripes, two manipulators out front.
    private void DrawLabour()
    {
        var chassis = new Color("6d6a5e");
        var dark = new Color("25282c");
        float roll = _moving ? _phase * 30f : 0f;
        foreach (float y in new[] { -22f, 14f })
        {
            DrawRect(new Rect2(-30, y, 60, 8), dark);
            for (int i = 0; i < 6; i++)
            {
                float x = -30 + Mathf.PosMod(i * 10 + roll, 60);
                DrawLine(new Vector2(x, y), new Vector2(x, y + 8), new Color("4a4f56"), 2);
            }
        }
        DrawRect(new Rect2(-26, -15, 50, 30), chassis);
        for (int i = 0; i < 5; i++)
            DrawRect(new Rect2(-26, -15 + i * 6, 6, 6), i % 2 == 0 ? G.Warn : dark);
        DrawRect(new Rect2(-12, -9, 22, 18), new Color("4d4b43"));
        DrawCircle(new Vector2(16, 0), 3, G.Warn);
        float reach = Mathf.Sin(_phase * 1.6f) * 4f;
        foreach (int side in new[] { -1, 1 })
        {
            var root = new Vector2(22, side * 10);
            var elbow = root + new Vector2(13 + reach * side, side * 6);
            var hand = elbow + new Vector2(12 - reach * side * 0.5f, -side * 7);
            DrawLine(root, elbow, chassis, 4f, true);
            DrawLine(elbow, hand, chassis, 3.2f, true);
            DrawCircle(elbow, 2.5f, dark);
            DrawLine(hand, hand + new Vector2(7, -4), dark, 2.2f);
            DrawLine(hand, hand + new Vector2(7, 4), dark, 2.2f);
        }
    }
}
