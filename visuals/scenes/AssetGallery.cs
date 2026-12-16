using Godot;

namespace Ascension.Visuals;

public partial class AssetGallery : Node2D
{
    private readonly ArkDeck _preview = new() { Name = "Preview", Position = new(72, 292), Scale = new(.347f,.347f) };
    private static readonly string[] Modes = { "NORMAL", "NIGHT", "RED ALERT", "DAMAGE", "GROVE LIFE" };
    private int _mode;

    public override void _Ready() => AddChild(_preview);

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        int mode = (int)key.Keycode - (int)Key.Key1;
        if (mode < 0 || mode >= Modes.Length) return;
        _mode = mode;
        _preview.Night = mode == 1;
        _preview.AlertState = mode == 2 ? ArkDeck.Alert.RedAlert : ArkDeck.Alert.Normal;
        _preview.Damage = mode == 3 ? 1 : 0;
        _preview.GroveLife = mode == 4 ? 1 : 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        var teal = new Color("76e4dc");
        DrawString(font, new(38, 56), "03   /   SCIENCE & LIFE", HorizontalAlignment.Left, -1, 28, teal);
        for (int i = 0; i < Modes.Length; i++)
            DrawString(font, new(690 + i * 175, 53), $"{i+1}   {Modes[i]}", HorizontalAlignment.Left,
                -1, 16, i == _mode ? teal : new Color("91a4b5"));
        for (int i = 0; i < ArkDeck.Layers.Length; i++)
        {
            var pos = new Vector2(36 + i % 4 * 385, 519 + i / 4 * 180);
            var name = ArkDeck.FileName(ArkDeck.Layers[i]);
            var tex = GD.Load<Texture2D>("res://art/ark/deck3_science/" + name);
            var size = new Vector2(370, 128);
            DrawRect(new Rect2(pos, size), new Color("192635"));
            if (tex != null)
            {
                var fit = tex.GetSize() * Mathf.Min(360f / tex.GetWidth(), 120f / tex.GetHeight());
                DrawTextureRect(tex, new Rect2(pos + (size - fit) / 2, fit), false);
            }
            DrawString(font, pos + new Vector2(0, 150), name, HorizontalAlignment.Center, 370, 15);
        }
    }
}
