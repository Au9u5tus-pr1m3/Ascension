namespace Ascension.Core.Survey;

/// <summary>The lab bench: what each test shows, how much a sample can stand, and what happens where it is sent (SUR-20, SUR-31).</summary>
public sealed partial class SurveyRules
{
    /// <summary>The bench can also shut out the light and watch, which harms nothing. Needs a well-joined fibre arch.</summary>
    public bool HasDark => _g.Jobs.Of(Job.FibreArch) >= C.ExtraTestAt;
    /// <summary>With lab power, even samples that hide from a test give something away.</summary>
    public bool ClearLab => _g.Jobs.Power == PowerRoute.Lab;
    public double TestDays => ClearLab ? C.TestDays * 0.5 : C.TestDays;
    public SampleState? Sample(int id) => S.Samples.FirstOrDefault(s => s.Id == id);
    /// <summary>Tests this sample can still stand. The dark costs it nothing.</summary>
    public int NerveLeft(SampleState s) => Math.Max(0, Data.Forms[s.Form].Nerve - s.Done.Count(t => t != LabTest.Dark));

    void Spend(double days) { _g.Clock.Days += days; Tick(); }

    /// <summary>What a test would show. Danger looks alive to every test but the one that gives it away.</summary>
    public Reading Read(SampleState s, LabTest test)
    {
        if (s.Nature == Nature.Inert) return Data.Forms[s.Form].Opaque.Contains(test) && !ClearLab ? Reading.Murky : Reading.Still;
        if (test == LabTest.Dark) return s.Nature == Nature.Danger ? Reading.Wrong : Reading.Alive;
        if (Data.Forms[s.Form].Opaque.Contains(test) && !ClearLab) return Reading.Murky;
        return s.Nature == Nature.Danger && s.Tell == test ? Reading.Wrong : Reading.Alive;
    }

    /// <summary>
    /// If everything seen so far looked well, the chance that this one is dangerous all the same, and why (UI-12).
    /// Worked out from what is known of the place it came from and the tests that were not run.
    /// </summary>
    public (double risk, string why) StillHidden(SampleState s)
    {
        var form = Data.Forms[s.Form]; var site = Site(s.Site); double danger = 0.2, good = 0.4;
        if (site is { TruthKnown: true }) { var mix = Data.Truths[site.Truth].Mix; good = mix[0]; danger = mix[2]; }
        if (HasDark && s.Done.Contains(LabTest.Dark)) return (0, "watched in the dark");
        double hidden = 0, sum = 0, top = 0; string why = "";
        foreach (var (t, w) in form.Tells) { sum += w; if (s.Done.Contains(t)) continue; hidden += w; if (w > top) { top = w; why = t switch { LabTest.Warm => "never warmed", LabTest.Light => "never lit", LabTest.Press => "never pressed", _ => "" }; } }
        double d = danger * hidden / Math.Max(0.01, sum); return (d / Math.Max(0.01, d + good), d < 0.001 ? "every test was run" : why);
    }

    /// <summary>Run a test. One more than it can stand kills it.</summary>
    public Act Test(int sampleId, LabTest test, out Reading reading)
    {
        reading = Reading.Murky; if (Sample(sampleId) is not { } s) return Act.No("There is nothing on the bench.");
        if (test == LabTest.Dark && !HasDark) return Act.No("The fibre arch can't carry it.");
        if (s.Done.Contains(test)) { reading = Read(s, test); return Act.Yes; }
        bool tooMuch = test != LabTest.Dark && NerveLeft(s) == 0; if (tooMuch) Spoil(s.Id);
        reading = Read(s, test); s.Done.Add(test); Spend(TestDays); return Act.Yes;
    }

    /// <summary>Too much heat, too much weight or one test too many.</summary>
    public void Spoil(int sampleId) { if (Sample(sampleId) is { } s) { s.Spoiled = true; s.Nature = Nature.Inert; s.Wilts = 0; } }

    public int Slots(int cradle) => S.Cradles[cradle].Sealed ? 0 : C.Slots - S.Cradles[cradle].Pieces.Count;
    public LifePiece? Holding(string kind) => S.Cradles.SelectMany(c => c.Pieces).FirstOrDefault(p => p.Kind == kind);

    /// <summary>Send a sample somewhere. A dangerous one in a Cradle seals it, with everything inside.</summary>
    public Verdict Judge(int sampleId, Place where)
    {
        if (Sample(sampleId) is not { } s) return new(false, Nature.Inert, where, "There is nothing on the bench.");
        if (where is Place.CradleA or Place.CradleB)
        {
            int i = (int)where; var c = S.Cradles[i]; if (c.Sealed) return new(false, s.Nature, where, "That Cradle is sealed.");
            if (Slots(i) <= 0 && Holding(s.Kind) == null) return new(false, s.Nature, where, "That Cradle is full.");
            S.Samples.Remove(s);
            if (s.Nature == Nature.Danger)
            {
                c.Sealed = true; c.SealedBy = Data.Forms[s.Form].Name; int lost = c.Pieces.Count; c.Pieces.Clear(); S.Samples.RemoveAll(x => x.Cradle == i);
                Tell("sealed", lost > 0 ? "with life" : ""); return new(true, Nature.Danger, where, s.Done.Contains(s.Tell) ? "The bench had shown it." : $"Nobody ran the test that would have shown it.", null, true);
            }
            if (s.Nature == Nature.Inert) { S.Knowledge += 1; Spend(C.FailedCultureDays); return new(true, Nature.Inert, where, s.Spoiled ? "It was dead before it got there." : "Nothing grew. There was nothing in it to grow."); }
            var k = Data.Kind(s.Kind)!; var p = Holding(k.Id); bool again = p != null;
            if (p != null) p.Vigour = Math.Min(1, p.Vigour + s.Value * 0.4); else { p = new LifePiece { Kind = k.Id, Name = k.Name, Form = k.Form, World = k.World, Grows = k.Grows, Vigour = Math.Clamp(0.25 + s.Value * 0.6, 0, 1), Look = s.Look }; c.Pieces.Add(p); }
            S.Knowledge += again ? 1 : 3; Spend(C.CultureDays); return new(true, Nature.Useful, where, again ? "More of the same, and stronger for it." : "It has taken. It is growing.", p);
        }
        S.Samples.Remove(s);
        if (where == Place.Archive)
        {
            Spend(C.ArchiveDays); if (s.Nature == Nature.Danger) { S.Knowledge = Math.Max(0, S.Knowledge - 4); return new(true, s.Nature, where, "It ate the label, then the shelf. Some records are gone."); }
            S.Knowledge += s.Nature == Nature.Inert ? 2 + 4 * s.Value : 2; return new(true, s.Nature, where, s.Nature == Nature.Inert ? "A good record. The archive is pleased to have it." : "Recorded, and no longer alive. It might have grown.");
        }
        if (s.Nature == Nature.Danger) S.Knowledge += 1;
        return new(true, s.Nature, where, s.Nature switch { Nature.Danger => "Gone, and just as well.", Nature.Useful => "Gone. It might have grown.", _ => "Gone. It would have made a good record." });
    }
}
