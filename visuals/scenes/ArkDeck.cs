using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Visuals;

public partial class ArkDeck : Node2D
{
    internal static readonly string[] Layers = {
        "floor", "lights", "emission", "holograms", "state_night",
        "state_redalert", "state_damage", "state_grove_life"
    };
    internal static string FileName(string layer) => $"ark_deck3_{layer}.png";
    private const string Folder = "res://art/ark/deck3_science/";
    private readonly System.Collections.Generic.Dictionary<string, Texture2D> _maps = new();
    private static readonly Rect2 Bounds = new(-100, -560, 4400, 1120);
    private readonly Vector2[] _zones = new Vector2[12];
    public enum Alert { Normal, RedAlert }
    private Alert _alert;
    private bool _night;
    private float _damage, _life;

    [Export] public Alert AlertState { get => _alert; set { _alert = value; QueueRedraw(); } }
    [Export] public bool Night { get => _night; set { _night = value; QueueRedraw(); } }
    [Export(PropertyHint.Range, "0,1")] public float Damage
    {
        get => _damage;
        set { _damage = Mathf.Clamp(value, 0, 1); QueueRedraw(); }
    }
    [Export(PropertyHint.Range, "0,1")] public float GroveLife
    {
        get => _life;
        set { _life = Mathf.Clamp(value, 0, 1); QueueRedraw(); }
    }

    internal bool LoadLayers()
    {
        foreach (string layer in Layers)
        {
            string path = Folder + FileName(layer);
            if (!ResourceLoader.Exists(path) || GD.Load<Texture2D>(path) is not Texture2D map)
                return false;
            _maps[layer] = map;
        }
        return true;
    }

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        if (_maps.Count == 0 && !LoadLayers())
        {
            GD.PushWarning("Incomplete Deck 3 texture set.");
            return;
        }
        // Match the order and tram clearance of ArkLive.LifeZones.
        var bed = ArkPlan.Get().Deck(3).Room("grove")!.Inner.Grow(-5);
        for (int i = 0; i < _zones.Length; i++)
        {
            var direction = Vector2.FromAngle(i * Mathf.Tau / _zones.Length + 0.3f);
            var pos = bed.GetCenter() + direction * bed.Size * new Vector2(.36f, .38f);
            if (Mathf.Abs(pos.Y + 7) < 4) pos.Y += 7;
            // Centre foliage on the two pairs of planters tucked below the glass tube.
            if (pos.Y is > -4 and < 1) pos.Y += 2.15f;
            if (pos.Y is > 5 and < 11) pos.Y = 10.3f;
            _zones[i] = pos * ArkPlan.U;
        }
    }

    public override void _Draw()
    {
        if (_maps.Count != Layers.Length) return;
        DrawTextureRect(_maps["floor"], Bounds, false);
        if (Night) DrawTextureRect(_maps["state_night"], Bounds, false);
        DrawTextureRect(_maps["lights"], Bounds, false, new Color(1, 1, 1, Night ? .35f : 1));
        DrawTextureRect(_maps["emission"], Bounds, false);
        if (AlertState == Alert.RedAlert) DrawTextureRect(_maps["state_redalert"], Bounds, false);
        if (Damage > 0) DrawTextureRect(_maps["state_damage"], Bounds, false, new Color(1, 1, 1, Damage));

        var grove = ArkPlan.Get().Deck(3).Room("grove")!.Rect;
        var rect = new Rect2(grove.Position * ArkPlan.U, grove.Size * ArkPlan.U);
        DrawTextureRect(_maps["holograms"], rect, false);
        for (int i = 0; i < _zones.Length; i++)
        {
            float fill = Mathf.Clamp(GroveLife * _zones.Length - i, 0, 1);
            if (fill <= 0) break;
            float extent = Mathf.Abs(_zones[i].Y) < 10 ? 41 : 60;
            var radius = Vector2.One * (extent * Mathf.Sqrt(fill));
            DrawTextureRect(_maps["state_grove_life"], new Rect2(_zones[i] - radius, radius * 2), false);
        }
    }
}
