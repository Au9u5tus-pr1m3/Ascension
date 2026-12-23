using Godot;

namespace Ascension;

/// <summary>
/// Every surface in the ship. Models name a material, the game supplies it from this table,
/// so the whole ship can be re-tuned in one place.
/// </summary>
public static class Mats
{
    sealed record M(string Base, float Metal, float Rough, float Scratch, float Grime, float Wear, string WearColor, float WearMetal = 1f, float WearRough = 0.32f,
        float Scale = 1.1f, float Bump = 0.6f, int Pattern = 0, float PatternScale = 1f, float PatternStrength = 0f, float Vary = 0.12f, float Clear = 0f);

    // Pattern: 0 none, 1 brushed lengthways, 2 crumpled foil, 3 wound fibre, 4 ribbed deck, 5 woven cloth, 6 cast metal, 7 copper windings
    static readonly Dictionary<string, M> Table = new()
    {
        ["pale"] = new("#9d978b", 0.0f, 0.50f, 0.70f, 0.70f, 0.95f, "#5e5a54", 0.9f, 0.38f, 1.0f, 0.6f, 6, 9.0f, 0.045f, 0.16f),
        ["graphite"] = new("#343335", 0.30f, 0.44f, 0.65f, 0.55f, 1.0f, "#8f887f", 1f, 0.30f, 1.0f, 0.6f, 6, 9.0f, 0.05f, 0.18f),
        ["steel"] = new("#77736e", 1f, 0.33f, 0.8f, 0.45f, 0.7f, "#bdb7ad", 1f, 0.22f, 1.2f, 0.5f, 1, 1.0f, 0.5f),
        ["chrome"] = new("#a7a29a", 1f, 0.13f, 0.35f, 0.12f, 0.5f, "#d6d0c6", 1f, 0.10f, 1.2f, 0.25f, 1, 0.6f, 0.12f, 0.06f),
        ["dark"] = new("#1b1b1c", 0.45f, 0.50f, 0.45f, 0.5f, 0.8f, "#645f58", 1f, 0.36f, 1.1f, 0.6f, 6, 5.0f, 0.08f),
        ["brass"] = new("#86643a", 1f, 0.31f, 0.6f, 0.6f, 0.7f, "#c9a467", 1f, 0.2f, 1.4f, 0.4f, 1, 1.4f, 0.3f),
        ["copper"]   = new("#a0572f", 1f, 0.27f, 0.7f, 0.5f, 0.55f, "#e08e58", 1f, 0.2f, 1.2f, 0.4f, 1, 1.2f, 0.45f),
        ["winding"]  = new("#94602f", 1f, 0.36f, 0.4f, 0.5f, 0.4f, "#d8995a", 1f, 0.25f, 1.2f, 0.7f, 7, 9.0f, 1.0f),
        ["amber"]    = new("#b0730f", 0.0f, 0.5f, 0.8f, 0.6f, 1.0f, "#4a453e", 0.9f, 0.4f, 1.2f, 0.4f),
        ["rubber"] = new("#101011", 0.0f, 0.72f, 0.3f, 0.35f, 0.2f, "#2a2928", 0f, 0.7f, 1.4f, 0.4f, 6, 9.0f, 0.12f),
        ["foil"]     = new("#a9a6a0", 1f, 0.24f, 0.1f, 0.35f, 0.2f, "#dcd8d0", 1f, 0.18f, 1.0f, 0.3f, 2, 2.6f, 1.0f),
        ["fibre"]    = new("#1b1917", 0.15f, 0.30f, 0.35f, 0.3f, 0.3f, "#4d4740", 0.6f, 0.3f, 1.2f, 0.4f, 3, 2.2f, 1.0f, 0.1f, 0.6f),
        ["ceramic"]  = new("#cfc6b4", 0.0f, 0.16f, 0.15f, 0.5f, 0.3f, "#e8e0d0", 0f, 0.12f, 1.0f, 0.15f, 0, 1f, 0f, 0.05f, 0.8f),
        ["deck"] = new("#2d2b2a", 0.55f, 0.46f, 0.95f, 0.6f, 0.8f, "#7d776d", 1f, 0.30f, 0.9f, 0.6f, 6, 7.0f, 0.05f),
        ["deck_rib"] = new("#232120", 0.8f, 0.38f, 0.7f, 0.7f, 0.9f, "#857b6e", 1f, 0.26f, 0.9f, 0.5f, 4, 28.0f, 1.0f),
        ["cloth"]    = new("#3a332c", 0f, 0.9f, 0f, 0.4f, 0.15f, "#544a40", 0f, 0.9f, 1.0f, 0.3f, 5, 60f, 0.8f),
        ["leather"]  = new("#4b3524", 0f, 0.5f, 0.35f, 0.4f, 0.5f, "#7a5a3e", 0f, 0.55f, 1.6f, 0.5f, 6, 9f, 0.6f),
        ["wood"]     = new("#5a3a22", 0f, 0.45f, 0.4f, 0.4f, 0.4f, "#8a6440", 0f, 0.5f, 1.0f, 0.3f, 1, 0.6f, 0.8f),
        ["hull"]     = new("#4b4744", 0.35f, 0.5f, 0.5f, 0.6f, 0.9f, "#8c8478", 1f, 0.35f, 0.16f, 0.6f, 6, 0.4f, 0.25f, 0.25f),
        ["hull_pale"]= new("#9a9184", 0.05f, 0.55f, 0.5f, 0.6f, 0.9f, "#6a645b", 0.9f, 0.4f, 0.16f, 0.5f, 6, 0.4f, 0.2f, 0.2f),
        ["ice"]      = new("#c9d4d8", 0f, 0.35f, 0f, 0.1f, 0.6f, "#ffffff", 0f, 0.6f, 2.0f, 1.2f, 6, 14f, 1.0f),
        ["soil"]     = new("#17120d", 0f, 0.95f, 0f, 0.6f, 0.2f, "#2d241b", 0f, 0.95f, 1.6f, 1.4f, 6, 4f, 1.0f),
        ["gun"] = new("#3a3836", 1f, 0.27f, 0.7f, 0.35f, 0.6f, "#a09a90", 1f, 0.2f, 1.1f, 0.4f, 1, 0.8f, 0.35f),
    };

    static readonly Dictionary<string, Material> Cache = new();
    static Shader? _metal;

    public static Material Get(string name)
    {
        name = name.Split('.')[0];
        if (Cache.TryGetValue(name, out var hit)) return hit;
        var m = Build(name);
        Cache[name] = m;
        return m;
    }

    static Material Build(string name)
    {
        if (name.StartsWith("glow_")) return Glow(name);
        if (name.StartsWith("scr_"))
        {
            var sc = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/screen.gdshader") };
            sc.SetShaderParameter(Nm.Of("kind"), name switch { "scr_radar" => 0, "scr_bars" => 1, "scr_wave" => 2, "scr_orbit" => 3, "scr_dial" => 5, "scr_key" => 6, "scr_level" => 7, _ => 4 });
            return sc;
        }
        switch (name)
        {
            case "glass_floor": return Named("bow_floor");      // the bridge floor: dark glass that mirrors the room (see BowMirror)
            case "chrome": return Named("bow_chrome");          // rooms with glass: BowMirror adds the glow of the world outside
            case "chrome_in": { var c = Named("bow_chrome"); c.SetShaderParameter(Nm.Of("cool"), new Color("#d8cdbd")); c.SetShaderParameter(Nm.Of("studio"), 0.42f); return c; }
            case "glass": return Glass(new Color(0.80f, 0.90f, 0.94f), 0.05f, 0.03f);
            case "glass_warm": return Glass(new Color(1f, 0.88f, 0.70f), 0.10f, 0.05f);
            case "glass_frost": return Glass(new Color(0.86f, 0.92f, 0.95f), 0.32f, 0.55f);
            case "pool": case "life": case "lens": return Get("graphite");      // the Grove dresses these itself
            case "black": return new StandardMaterial3D { AlbedoColor = Colors.Black, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            case "screen": return new StandardMaterial3D { AlbedoColor = new Color(0.012f, 0.010f, 0.008f), Metallic = 0f, Roughness = 0.12f };
        }
        if (!Table.TryGetValue(name, out var t)) { GD.Print($"[mats] '{name}' is not in the table: graphite until somebody dresses it"); t = Table["graphite"]; }   // a plain line: a warning would bring its whole call stack along
        _metal ??= Keep.Load<Shader>("res://shaders/metal.gdshader");
        var s = new ShaderMaterial { Shader = _metal };
        s.SetShaderParameter(Nm.Of("base"), new Color(t.Base));
        s.SetShaderParameter(Nm.Of("metal"), t.Metal); s.SetShaderParameter(Nm.Of("rough"), t.Rough);
        s.SetShaderParameter(Nm.Of("scratch"), t.Scratch); s.SetShaderParameter(Nm.Of("grime"), t.Grime);
        s.SetShaderParameter(Nm.Of("wear"), t.Wear); s.SetShaderParameter(Nm.Of("wear_color"), new Color(t.WearColor));
        s.SetShaderParameter(Nm.Of("wear_metal"), t.WearMetal); s.SetShaderParameter(Nm.Of("wear_rough"), t.WearRough);
        s.SetShaderParameter(Nm.Of("scale"), t.Scale); s.SetShaderParameter(Nm.Of("bump"), t.Bump);
        s.SetShaderParameter(Nm.Of("pattern"), t.Pattern); s.SetShaderParameter(Nm.Of("pattern_scale"), t.PatternScale); s.SetShaderParameter(Nm.Of("pattern_strength"), t.PatternStrength);
        s.SetShaderParameter(Nm.Of("vary"), t.Vary); s.SetShaderParameter(Nm.Of("clear"), t.Clear);
        Tex(s, "tex_masks", "tex_masks"); Tex(s, "tex_scratch_n", "tex_scratch_n");
        var pat = t.Pattern switch { 2 => "pat_foil_n", 3 => "pat_fibre_n", 5 => "pat_cloth_n", 6 => "pat_cast_n", _ => "" };
        if (pat != "") Tex(s, "tex_pattern_n", pat);
        return s;
    }

    /// <summary>A surface with a shader of its own in shaders/ship.</summary>
    static ShaderMaterial Named(string file) { var s = new ShaderMaterial { Shader = Keep.Load<Shader>($"res://shaders/ship/{file}.gdshader") }; Tex(s, "tex_masks", "tex_masks"); return s; }

    static void Tex(ShaderMaterial s, string slot, string file)
    {
        var p = $"res://assets/textures/{file}.png";
        if (ResourceLoader.Exists(p)) s.SetShaderParameter(slot, Keep.Load<Texture2D>(p));
    }

    static Material Glow(string name)
    {
        var (c, e) = name switch
        {
            "glow_lamp" => (new Color(1f, 0.70f, 0.38f), 9f),
            "glow_amber" => (new Color(1f, 0.55f, 0.14f), 3.2f),
            "glow_blue" => (new Color(0.35f, 0.65f, 1f), 14f),
            "glow_white" => (new Color(1f, 0.93f, 0.82f), 8f),
            "glow_red" => (new Color(1f, 0.16f, 0.06f), 4f),
            "glow_archive" => (new Color(0.25f, 0.95f, 0.62f), 2.2f),
            "glow_life" => (new Color(0.55f, 0.95f, 0.22f), 2.6f),
            _ => (new Color(1f, 0.7f, 0.4f), 3f),
        };
        var s = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/glow.gdshader") };
        s.SetShaderParameter(Nm.Of("tint"), c); s.SetShaderParameter(Nm.Of("energy"), e);
        return s;
    }

    static Material Glass(Color tint, float rough, float haze, float shine = 1f)
    {
        var s = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/glass.gdshader") };
        s.SetShaderParameter(Nm.Of("tint"), tint); s.SetShaderParameter(Nm.Of("rough"), rough); s.SetShaderParameter(Nm.Of("haze"), haze); s.SetShaderParameter(Nm.Of("shine"), shine);
        if (ResourceLoader.Exists("res://assets/textures/tex_masks.png")) s.SetShaderParameter(Nm.Of("tex_masks"), Keep.Load<Texture2D>("res://assets/textures/tex_masks.png"));
        return s;
    }

    /// <summary>Swap every named material under a loaded model for the game's own.</summary>
    public static void Dress(Node root)
    {
        if (root is MeshInstance3D mi && mi.Mesh != null)
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var n = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName;
                if (string.IsNullOrEmpty(n) && mi.Mesh is ArrayMesh am) n = am.SurfaceGetName(i);
                mi.SetSurfaceOverrideMaterial(i, Get(string.IsNullOrEmpty(n) ? "graphite" : n));
            }
        foreach (var c in root.GetChildren()) Dress(c);
    }
}
