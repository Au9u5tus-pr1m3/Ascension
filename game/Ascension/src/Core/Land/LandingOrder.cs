using Ascension.Core.Survey;

namespace Ascension.Core.Land;

/// <summary>How a visit to the ground ended.</summary>
public enum LandEnd { Home, Fell, CalledOff }

/// <summary>
/// Everything the ground needs to know about one landing. The contract with the survey is in src/Core/Survey/Landfall.cs: Landing.I.Go(site, how) makes one of these.
/// </summary>
public sealed class LandingOrder
{
    public SiteState Site { get; set; } = new();
    public How How { get; set; }
    public CraftFit Fit { get; set; }
    /// <summary>In-world day of the landing, for the swell of each hazard when the site does not say.</summary>
    public double Day { get; set; }
    public ulong GroundSeed => Site.Seed != 0 ? Site.Seed : Rng.Mix(7919UL * (ulong)(Site.Id + 1), "ground");
    public WorldKind World => Site.World switch { 1 => WorldKind.Ice, 2 => WorldKind.Ember, _ => WorldKind.Living };
}

/// <summary>What came of it, in full. <see cref="Home"/> turns it into what the survey's table asks for.</summary>
public sealed class LandTale
{
    public How How { get; set; }
    public LandEnd End { get; set; }
    /// <summary>In his own six carriers when he came home, or in the machine's rack.</summary>
    public List<Find> Brought { get; set; } = new();
    /// <summary>Handed to the team and safe, whatever happened to him afterwards.</summary>
    public List<Find> SentUp { get; set; } = new();
    /// <summary>In his carriers when he fell. Gone.</summary>
    public List<Find> Lost { get; set; } = new();
    /// <summary>Read or seen, and left standing.</summary>
    public List<Find> Marked { get; set; } = new();
    /// <summary>Small finds that were not on the survey's list. They are in the lists above too.</summary>
    public HashSet<Find> Extra { get; set; } = new();
    public List<Hazard> Met { get; set; } = new();
    public double Seconds { get; set; }
    /// <summary>Knowledge gained by reading things and places.</summary>
    public double Knowledge { get; set; }
    /// <summary>Ids of the places he read.</summary>
    public List<string> Read { get; set; } = new();
    public double Harm { get; set; }
    public string News { get; set; } = "";
    public bool Fell => End == LandEnd.Fell;

    /// <summary>For the survey. Small finds that made it home are added to the site's own list first, each with a new number, so that every number in the result means something.</summary>
    public LandingResult Home(SiteState site, Func<int> number)
    {
        foreach (var f in Brought.Concat(SentUp)) if (Extra.Contains(f)) { if (f.Id == 0) f.Id = number(); if (!site.Finds.Contains(f)) site.Finds.Add(f); }
        foreach (var f in site.Finds) if (f.Id == 0) f.Id = number(); List<int> Ids(IEnumerable<Find> l) => l.Where(f => site.Finds.Contains(f)).Select(f => f.Id).ToList();
        return new LandingResult { How = How, Taken = Ids(Brought.Concat(SentUp)), Lost = Ids(Lost), Marked = Ids(Marked), Met = Met.ToList(), Fell = Fell, GaveUp = !Fell && Brought.Count + SentUp.Count == 0 && (How != How.Drone || Marked.Count + Met.Count == 0), Harm = Harm, Minutes = Seconds / 60, News = News };
    }
}
