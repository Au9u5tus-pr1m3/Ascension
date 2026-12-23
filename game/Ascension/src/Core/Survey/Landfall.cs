namespace Ascension.Core.Survey;

/// <summary>How he goes down to a site: on his own feet, through the eyes of the team's crawler, or over it with the scout drone.</summary>
public enum How { OnFoot, Crawler, Drone }

/// <summary>
/// What comes back from the ground. The contract between the survey table and the landing (src/Land):
/// <c>Landing.I.Go(SiteState site, How how) : Task&lt;LandingResult&gt;</c>.
/// The landing reads the site: Seed (the ground), World and Terrain (what sort of place), Truth (how alive it is), Hazards with their Swells
/// (what is dangerous there today, 0 to 1), and Finds (what is worth collecting: each is the creature that later lies on the lab bench,
/// grown by SampleBody.Grow(find.Form, find.Look); Deep ones lie in caves, cracks or under water; Marked ones have been seen already).
/// The survey holds the clock meanwhile, and looks after craft, days, fuel and the lab when the result is in.
/// </summary>
public sealed class LandingResult
{
    public How How { get; set; }
    /// <summary>Ids of finds that came back with him, or that the team sent up.</summary>
    public List<int> Taken { get; set; } = new();
    /// <summary>Ids of finds he had in hand and lost, by falling or by leaving them.</summary>
    public List<int> Lost { get; set; } = new();
    /// <summary>Ids of finds that were seen and marked, for the next team.</summary>
    public List<int> Marked { get; set; } = new();
    /// <summary>Dangers seen with his own eyes. They are known from now on.</summary>
    public List<Hazard> Met { get; set; } = new();
    /// <summary>His body gave out and he woke in the pod.</summary>
    public bool Fell { get; set; }
    /// <summary>He turned back before doing what he went for.</summary>
    public bool GaveUp { get; set; }
    /// <summary>0 to 1: harm to the craft or the crawler.</summary>
    public double Harm { get; set; }
    /// <summary>Real minutes it took.</summary>
    public double Minutes { get; set; }
    /// <summary>One sentence about how it went, or empty.</summary>
    public string News { get; set; } = "";
}

/// <summary>Where the two meet. The landing puts itself here when its scene code has loaded; until then the survey uses <see cref="SurveyRules.StandIn"/>.</summary>
public static class Landfall
{
    /// <summary>Take the player to a place and come back with what happened. The landing owns the camera, the controls and the picture from the moment this is called until it returns, and leaves the screen black at both ends.</summary>
    public static Func<SiteState, How, Task<LandingResult>>? Go;
    /// <summary>Which of the three the landing can play so far. It adds the others when they are ready; until then the table plays them itself, over a small relief of the place.</summary>
    public static readonly HashSet<How> Plays = new() { How.OnFoot };
    /// <summary>The worlds whose ground is built, by number: 0 living, 1 ice, 2 ember. Going down himself is offered only there. The landing adds the others when it has them.</summary>
    public static readonly HashSet<int> Worlds = new() { 0 };
}
