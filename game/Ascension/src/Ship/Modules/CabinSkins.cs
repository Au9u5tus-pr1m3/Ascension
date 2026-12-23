using Godot;

namespace Ascension;

/// <summary>What everything in Noah's room is made of. Names are the ones used in art/mod_cabin.py.</summary>
static class CabinSkins
{
    static Color C(string s) => new(s);
    /// <summary>Every material that carries the room's own light, so that Cabin can turn it up and down.</summary>
    public static readonly List<ShaderMaterial> Lit = new();
    static readonly Dictionary<string, Material?> Made = new();

    static Material? Metal(string b, float metal, float rough, string wear, float wearRough = 0.30f, float brushed = 0, float grime = 0.5f, float worn = 0.9f, float gleam = 0.5f, float scale = 1.1f, float slab = 0, float cast = 0.05f, float scratch = 0.6f)
        => Of("cabin_metal", ("base", C(b)), ("metal", metal), ("rough", rough), ("wear_color", C(wear)), ("wear_rough", wearRough), ("brushed", brushed), ("grime", grime), ("wear", worn), ("gleam", gleam), ("scale", scale), ("slab", slab), ("cast_", cast), ("scratch", scratch));
    static Material? Wood(string early, string late, float polish = 0.5f, float worn = 0.6f, float vary = 0.3f) => Of("cabin_wood", ("early", C(early)), ("late", C(late)), ("polish", polish), ("worn", worn), ("vary", vary));
    static Material? Cloth(string b, string thread, float tile = 0.18f, float depth = 0.6f, string fuzz = "#d8b48c", float amount = 0.35f, float paper = 0, float blotch = 0.25f) => Of("cabin_cloth", ("base", C(b)), ("thread", C(thread)), ("tile", tile), ("depth", depth), ("fuzz", C(fuzz)), ("fuzz_amount", amount), ("paper", paper), ("blotch", blotch));
    static Material? Hide(string b, string rubbed, float worn = 0.7f, float shine = 0.5f, float relief = 0.40f) => Of("cabin_leather", ("base", C(b)), ("rubbed", C(rubbed)), ("worn", worn), ("shine", shine), ("relief", relief));
    static Material? Glow(Color c, float e) { var s = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/glow.gdshader") }; s.SetShaderParameter(Nm.Of("tint"), c); s.SetShaderParameter(Nm.Of("energy"), e); return s; }

    static readonly Dictionary<string, Func<Material?>> Skins = new()
    {
        ["graphite.room"] = () => Metal("#4a433c", 0.40f, 0.46f, "#94775a"), ["graphite.beam"] = () => Metal("#453e37", 0.42f, 0.43f, "#a07f60"), ["graphite.frame"] = () => Metal("#544c45", 0.50f, 0.40f, "#ad8e70"), ["graphite.panel"] = () => Metal("#3f3933", 0.30f, 0.50f, "#86694f"), ["graphite.slat"] = () => Metal("#2b2723", 0.6f, 0.38f, "#8a7058"),
        ["dark.room"] = () => Metal("#1a1816", 0.40f, 0.55f, "#5c4c3e"), ["black.room"] = () => Metal("#080707", 0f, 0.8f, "#1a1714", worn: 0.2f), ["black.mesh"] = () => Metal("#141210", 0.3f, 0.7f, "#4a3d32", cast: 1.6f, scale: 3f), ["hull"] = () => Metal("#3b3835", 0.35f, 0.5f, "#7d7468", scale: 0.4f),
        ["steel.room"] = () => Metal("#77716a", 1f, 0.34f, "#c0b4a4", 0.22f, 0.4f), ["steel.frame"] = () => Metal("#77716a", 0.80f, 0.35f, "#b0a292", 0.25f, 0.25f, 0.45f, 0.7f), ["steel.ledge"] = () => Metal("#57534d", 0.35f, 0.60f, "#8f8374", 0.44f, 0.2f, 0.45f, 0.7f), ["steel.warm"] = () => Metal("#8f7e69", 1f, 0.28f, "#d8c4a6", 0.2f, 0.4f, 0.4f, 0.6f),
        ["brass.room"] = () => Metal("#93703f", 1f, 0.34f, "#dcb473", 0.22f, 0.2f), ["brass.rail"] = () => Metal("#b8904f", 1f, 0.24f, "#eac98c", 0.18f, 0.2f, 0.4f, 0.6f, 0.8f), ["brass.dull"] = () => Metal("#6f5736", 1f, 0.42f, "#b8935c", 0.3f, 0.3f), ["brass.deep"] = () => Metal("#8a6533", 1f, 0.32f, "#c89a55", 0.25f, 0.4f, 0.5f, 0.5f, 1.4f), ["brass.bronze"] = () => Metal("#8c6a48", 1f, 0.36f, "#dcb585", 0.24f, 0.10f, 0.45f, 0.7f, 0.6f), ["brass.old"] = () => Metal("#66503a", 1f, 0.38f, "#b99468", 0.28f, 0.3f, 0.7f),
        ["copper.room"] = () => Metal("#93522d", 1f, 0.36f, "#e29a68", 0.25f, 0.4f, 0.4f, 0.7f, 0.9f), ["gun.room"] = () => Metal("#3f3b37", 1f, 0.32f, "#a89a8a", 0.22f, 0.3f), ["gun.box"] = () => Metal("#33353a", 0.7f, 0.42f, "#8f8a86", 0.28f), ["gun.globe"] = () => Metal("#4a3f33", 1f, 0.22f, "#c5a273", 0.18f), ["pale.room"] = () => Metal("#9d978b", 0f, 0.5f, "#6a645b"), ["pale.sand"] = () => Metal("#c9a878", 0f, 0.9f, "#c9a878", worn: 0), ["rubber.room"] = () => Metal("#111010", 0f, 0.7f, "#2a2725", worn: 0.2f),
        ["deck.slab"] = () => Metal("#38342f", 0.25f, 0.36f, "#77664f", 0.3f, 0, 0.55f, 0.55f, 0.6f, 0.8f, 1f, 0.03f, 0.75f),
        ["wood.case"] = () => Wood("#65442d", "#28160d", 0.55f), ["wood.back"] = () => Wood("#5b4130", "#33211a", 0.35f, 0.3f), ["wood.dark"] = () => Wood("#4c2e1b", "#1e1009", 0.4f), ["wood.ceil"] = () => Wood("#80492a", "#371b0d", 0.45f, 0.3f, 0.5f), ["wood.beam"] = () => Wood("#6b4026", "#2a150b", 0.55f, 0.5f),
        ["cloth.wall"] = () => Cloth("#54463a", "#6f5d4b", 0.13f, 0.75f), ["cloth.head"] = () => Cloth("#5c4c38", "#7c6748", 0.13f, 0.75f), ["cloth.sheet"] = () => Cloth("#877c6c", "#a89d8c", 0.085f, 0.22f, "#ffe9cc", 0.25f, 0, 0.14f), ["cloth.pillow"] = () => Cloth("#8f8475", "#b0a594", 0.085f, 0.20f, "#ffe9cc", 0.28f, 0, 0.12f), ["cloth.blanket"] = () => Cloth("#2f1d16", "#4d3226", 0.13f, 0.8f, "#a37a5a", 0.6f, 0, 0.35f), ["cloth.yarn"] = () => Cloth("#7d6a50", "#a8926f", 0.02f, 0.5f, "#ffe0b4", 0.4f, 0, 0.3f), ["cloth.paper"] = () => Cloth("#a58c66", "#cbb48c", 0.3f, 0.1f, "#ffffff", 0.05f, 1),
        ["leather.chair"] = () => Hide("#5a2e18", "#a5683d"), ["leather.side"] = () => Hide("#4f2614", "#935a34", 0.6f, 0.55f), ["leather.arm"] = () => Hide("#5c3019", "#b0744a", 0.95f, 0.6f), ["leather.pipe"] = () => Hide("#3a1c0e", "#8a5531", 0.8f, 0.5f, 0.2f),
        ["leather.book"] = () => Of("cabin_book"), ["rug.pile"] = () => Of("cabin_rug"), ["rug.edge"] = () => Of("cabin_rug", ("tile", 0.45f), ("depth", 0.5f)),
        ["steel.mirror"] = () => Metal("#b9b4ac", 1f, 0.07f, "#d8d2c8", 0.06f, 0, 0.15f, 0.3f, 0.35f, 1.1f, 0, 0.0f, 0.12f), ["pale.ship"] = () => Metal("#a49a88", 0.35f, 0.38f, "#c9b48c", 0.3f, 0, 0.7f, 0.5f), ["brass.ship"] = () => Metal("#8f7148", 1f, 0.34f, "#d9b67c", 0.25f, 0, 0.7f), ["pale.stone"] = () => Metal("#8b857b", 0f, 0.55f, "#a59e92", worn: 0.2f), ["ceramic.wall"] = () => Metal("#33322f", 0f, 0.34f, "#5d574f", 0.3f, 0, 0.5f, 0.3f, 0.5f, 0.7f, 0, 0.02f, 0.4f), ["cloth.towel"] = () => Cloth("#8d7f6a", "#b3a48c", 0.06f, 0.6f, "#ffe9cc", 0.45f, 0, 0.12f), ["glow_globe"] = () => Glow(new Color(1f, 0.66f, 0.36f), 6.5f),
        ["ceramic.stone"] = () => Metal("#191817", 0f, 0.28f, "#3a3632", 0.3f, worn: 0.3f), ["ceramic.dark"] = () => Metal("#26292b", 0f, 0.22f, "#6f5a45", 0.3f, worn: 0.5f),
        ["glass"] = () => Of("cabin_glass"), ["glass_warm.lumen"] = () => PortSide.Shade("cabin_pane", ("tint", new Color(1f, 0.62f, 0.28f)), ("body", 0.75f), ("haze", 0.05f)), ["screen.radio"] = () => Of("cabin_radio"),
        ["glow_lamp"] = () => Glow(new Color(1f, 0.62f, 0.28f), 6f), ["glow_lamp.ceil"] = () => Glow(new Color(1f, 0.62f, 0.28f), 5f), ["glow_lamp.shelf"] = () => Glow(new Color(1f, 0.52f, 0.18f), 3.6f), ["glow_lamp.bed"] = () => Glow(new Color(1f, 0.60f, 0.26f), 4.5f), ["glow_lumen"] = () => Glow(new Color(1f, 0.50f, 0.13f), 2.6f), ["amber"] = () => Glow(new Color(1f, 0.55f, 0.15f), 1.6f),
    };
    public static Material? Get(string n) { if (!Skins.TryGetValue(n, out var f)) return null; if (!Made.TryGetValue(n, out var m)) Made[n] = m = f(); return m; }

    /// <summary>A material from one of the cabin's shaders, with its pictures in place.</summary>
    static ShaderMaterial? Of(string file, params (string, Variant)[] set)
    {
        var m = PortSide.Shade(file, set); if (m == null) return null; string[] want = file switch { "cabin_wood" => ["tex_wood=cabin_wood", "tex_wood_n=cabin_wood_n"], "cabin_cloth" => ["tex_weave=cabin_weave", "tex_weave_n=cabin_weave_n"], "cabin_leather" => ["tex_hide=cabin_leather", "tex_hide_n=cabin_leather_n"], "cabin_book" => ["tex_spines=cabin_spines", "tex_hide=cabin_leather"], "cabin_rug" => ["tex_rug=cabin_rug", "tex_rug_n=cabin_rug_n"], _ => [] };
        foreach (var w in want) { var p = w.Split('='); if (PortSide.Tex(p[1]) is { } t) m.SetShaderParameter(p[0], t); else GD.Print($"[cabin] picture missing: {p[1]}"); }
        if (file is not ("cabin_glass" or "cabin_radio" or "cabin_pane")) Lit.Add(m); return m;
    }
    public static ShaderMaterial? Radio => Get("screen.radio") as ShaderMaterial;
}
