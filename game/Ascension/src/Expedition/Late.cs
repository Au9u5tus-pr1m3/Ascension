using System.Reflection;

namespace Ascension;

/// <summary>Calls into parts of the ship that may be missing from a build, without stopping the story when they are.</summary>
public static class Late
{
    const BindingFlags F = BindingFlags.Public | BindingFlags.Instance;
    public static bool Has(object? o, string m) => o?.GetType().GetMethods(F).Any(x => x.Name == m) == true;
    /// <summary>Run a method and wait for it. Missing methods and wrong arguments are skipped.</summary>
    public static Task Run(object? o, string m, params object[] a)
    {
        var f = o?.GetType().GetMethods(F).FirstOrDefault(x => x.Name == m && x.GetParameters().Length >= a.Length && x.GetParameters().Skip(a.Length).All(p => p.IsOptional)); if (f == null) return Task.CompletedTask;
        try { var ps = f.GetParameters(); var v = ps.Select((p, i) => i < a.Length ? (p.ParameterType.IsInstanceOfType(a[i]) ? a[i] : Convert.ChangeType(a[i], p.ParameterType)) : p.DefaultValue).ToArray(); return f.Invoke(o, v) as Task ?? Task.CompletedTask; }
        catch (Exception e) { Godot.GD.PushWarning($"[late] {m}: {(e.InnerException ?? e).Message}"); return Task.CompletedTask; }
    }
    public static void Set(object? o, string p, object v)
    {
        if (o == null) return; try { if (o.GetType().GetProperty(p, F) is { CanWrite: true } q) q.SetValue(o, Convert.ChangeType(v, q.PropertyType)); else if (o.GetType().GetField(p, F) is { } f) f.SetValue(o, Convert.ChangeType(v, f.FieldType)); } catch (Exception e) { Godot.GD.PushWarning($"[late] {p}: {e.Message}"); }
    }
    public static T Get<T>(object? o, string p, T d) { if (o == null) return d; var v = o.GetType().GetProperty(p, F)?.GetValue(o) ?? o.GetType().GetField(p, F)?.GetValue(o); return v is T t ? t : d; }
}
