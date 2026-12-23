using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ascension.Core.Survey;

/// <summary>Every tunable number. The values that matter are in data/survey_rules.json.</summary>
public sealed class SurveyConfig
{
    /// <summary>Days that pass in a second of real time: when something is going on, and at most when nothing is.</summary>
    public double DaysPerSecond { get; set; } = 1.2;
    public double BriskDaysPerSecond { get; set; } = 3.4;
    /// <summary>Half the width of a pass in degrees, and what a well-tuned gyroscope adds to it.</summary>
    public double BandHalf { get; set; } = 10.5;
    public double BandGyro { get; set; } = 3.5;
    /// <summary>How far the storms travel in a day, in degrees to the east.</summary>
    public double StormSpeed { get; set; } = 1;
    /// <summary>The scout drone: days and fuel for a flight, and what it takes off the danger of a place that it has seen.</summary>
    public double ScoutDays { get; set; } = 5;
    public double ScoutFuel { get; set; } = 0.8;
    public double ScoutHelps { get; set; } = 0.75;
    public double ScoutFinds { get; set; } = 0.16;
    /// <summary>Days that pass while he guides a team, and while he is down there himself.</summary>
    public double GuideDays { get; set; } = 12;
    public double DownDays { get; set; } = 16;
    public int MaxTeams { get; set; } = 4;
    public int MaxCraft { get; set; } = 8;
    public double Round { get; set; } = 19;
    public double Descend { get; set; } = 6;
    public double Climb { get; set; } = 6;
    /// <summary>Extra days to climb back when the Ark has moved to another world.</summary>
    public double AwayClimb { get; set; } = 9;
    public double Hold { get; set; } = 10;
    public double Turnaround { get; set; } = 14;
    /// <summary>Days an unanswered event waits before the team takes the safe way out.</summary>
    public double AnswerDays { get; set; } = 24;
    public double EventChance { get; set; } = 0.42;
    public double[] WarnAt { get; set; } = { 0.25, 0.05 };
    public double FuelMargin { get; set; } = 10;
    public double SensorSaving { get; set; } = 0.62;
    public double SharpBase { get; set; } = 0.62;
    public double SharpGyro { get; set; } = 0.36;
    public double SharpSensors { get; set; } = 0.08;
    public double SharpAgain { get; set; } = 0.34;
    public double KnownHelps { get; set; } = 0.72;
    public double HurtFactor { get; set; } = 1.6;
    public double HurtLoss { get; set; } = 0.5;
    public double RoundGrowth { get; set; } = 0.16;
    public double FindBase { get; set; } = 0.8;
    public double DeepWithout { get; set; } = 0.3;
    public int Slots { get; set; } = 3;
    public double WiltWarn { get; set; } = 30;
    public double HarvestDays { get; set; } = 66;
    public double HarvestNear { get; set; } = 22;
    public double HarvestFuel { get; set; } = 22;
    public double HarvestCost { get; set; } = 1.5;
    public int HarvestRuns { get; set; } = 2;
    public double ForgeDays { get; set; } = 74;
    public double ForgeMaterials { get; set; } = 26;
    public double ForgeCost { get; set; } = 1.5;
    public double RepairMaterials { get; set; } = 9;
    public double RepairDays { get; set; } = 12;
    public double BuildMaterials { get; set; } = 24;
    public double BuildDays { get; set; } = 30;
    public double TestDays { get; set; } = 2;
    public double CultureDays { get; set; } = 5;
    public double ArchiveDays { get; set; } = 2;
    public double FailedCultureDays { get; set; } = 8;
    public double ExtraTestAt { get; set; } = 0.6;
    public double ExtraNerveAt { get; set; } = 0.35;
}

public sealed class ScanDef { public double Days { get; set; } public double Fuel { get; set; } public string Name { get; set; } = ""; public string Layer { get; set; } = ""; public string Never { get; set; } = ""; public string Blur { get; set; } = ""; public string Gives { get; set; } = ""; /* which of the five it tells of */ public List<Want> Shows { get; set; } = new(); }
public sealed class PassageDef { public int A { get; set; } public int B { get; set; } public double Days { get; set; } public double Fuel { get; set; } }
public sealed class FitDef { public string Name { get; set; } = ""; public double Stay { get; set; } public double Pace { get; set; } = 1; public double Find { get; set; } = 1; public double Fuel { get; set; } = 3; /* sample cases aboard */ public int Cases { get; set; } = 3; public string Note { get; set; } = ""; }

public sealed class HazardDef
{
    /// <summary>The only pass that can see it.</summary>
    public Scan Scan { get; set; }
    public double Base { get; set; }
    public double[]? Period { get; set; }
    /// <summary>How many times worse it is at its height, and what is left of it at its ebb.</summary>
    public double Peak { get; set; } = 1.7;
    public double Ebb { get; set; } = 0.25;
    /// <summary>How much worse it gets with each round spent there.</summary>
    public double Growth { get; set; }
    /// <summary>How much of it a craft meets on the way up.</summary>
    public double Lift { get; set; }
    /// <summary>Share of accidents that take the whole craft.</summary>
    public double Lost { get; set; }
    public string Name { get; set; } = "";
    public string Rise { get; set; } = "";
    public string Fall { get; set; } = "";
    public string Calm { get; set; } = "";
    public string Steady { get; set; } = "";
    public Dictionary<CraftFit, double> Fit { get; set; } = new();
    public string Hurt { get; set; } = "";
    public string Gone { get; set; } = "";
}

public sealed class TerrainDef { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public int World { get; set; } public Dictionary<Hazard, double> Hazards { get; set; } = new(); public List<Form> Forms { get; set; } = new(); }
/// <summary>A real place on a world's map, and the kinds of ground it could be.</summary>
public sealed class SpotDef { public double Lat { get; set; } public double Lon { get; set; } public List<string> Grounds { get; set; } = new(); }
public sealed class KindDef { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public Form Form { get; set; } public int World { get; set; } public string Grows { get; set; } = ""; public Want Want { get; set; } }
/// <summary>One of the great storms: where it stood on the day the fleet arrived, and how far it reaches, in degrees.</summary>
public sealed class StormDef { public double Lat { get; set; } public double Lon { get; set; } public double Reach { get; set; } = 12; }
public sealed class FormDef { public string Name { get; set; } = ""; public int Nerve { get; set; } = 2; public double Wilts { get; set; } public List<LabTest> Opaque { get; set; } = new(); public Dictionary<LabTest, double> Tells { get; set; } = new(); }
public sealed class TruthDef { public string Name { get; set; } = ""; public double Weight { get; set; } = 1; public bool Alive { get; set; } public int[] Finds { get; set; } = { 4, 5 }; public double[] Mix { get; set; } = { 0.4, 0.4, 0.2 }; public Hazard? Brings { get; set; } public string Sign { get; set; } = ""; public string Learnt { get; set; } = ""; }
public sealed class GlimpseDef { public List<string> Plain { get; set; } = new(); public List<string> Inert { get; set; } = new(); public List<string> Danger { get; set; } = new(); }

/// <summary>Something that happens to a team, a Harvester or a Forge and needs an answer (SUR-23).</summary>
public sealed class EventDef
{
    public string Id { get; set; } = "";
    public string Who { get; set; } = "team";
    public int[]? Worlds { get; set; }
    public string[]? Terrains { get; set; }
    public Hazard? Hazard { get; set; }
    /// <summary>Extra test, for example "flag:cut_reed" or "rounds>1".</summary>
    public string Needs { get; set; } = "";
    /// <summary>Only happens because of an earlier choice.</summary>
    public bool Follow { get; set; }
    public string Text { get; set; } = "";
    public List<ChoiceDef> Choices { get; set; } = new();
}
public sealed class ChoiceDef
{
    public string Label { get; set; } = "";
    public string Note { get; set; } = "";
    /// <summary>What would improve this choice, as a condition. The screen shows whether the player has it.</summary>
    public string Helps { get; set; } = "";
    public bool Safe { get; set; }
    public List<OutcomeDef> Out { get; set; } = new();
}
public sealed class OutcomeDef { public string If { get; set; } = ""; public double P { get; set; } = 1; public string Text { get; set; } = ""; public List<string> Fx { get; set; } = new(); }

/// <summary>The lists and numbers the survey runs on.</summary>
public sealed class SurveyData
{
    public SurveyConfig Config { get; set; } = new();
    public Dictionary<Scan, ScanDef> Scans { get; set; } = new();
    public List<PassageDef> Passages { get; set; } = new();
    public Dictionary<CraftFit, FitDef> Fits { get; set; } = new();
    public Dictionary<Hazard, HazardDef> Hazards { get; set; } = new();
    public List<TerrainDef> Terrains { get; set; } = new();
    public int[] SiteCounts { get; set; } = { 7, 5, 6, 0 };
    /// <summary>Latitude and longitude of the middle of the side that faces the ship, for each world.</summary>
    public double[][] Faces { get; set; } = Array.Empty<double[]>();
    /// <summary>Where a craft could land on each world. They match the map the player sees (PLN-05).</summary>
    public List<List<SpotDef>> Spots { get; set; } = new();
    public List<List<StormDef>> Storms { get; set; } = new();
    public List<KindDef> Kinds { get; set; } = new();
    public Dictionary<Form, FormDef> Forms { get; set; } = new();
    public Dictionary<Truth, TruthDef> Truths { get; set; } = new();
    public Dictionary<Form, GlimpseDef> Glimpses { get; set; } = new();
    public List<EventDef> Events { get; set; } = new();

    public TerrainDef Terrain(string id) => Terrains.First(t => t.Id == id);
    public KindDef? Kind(string id) => Kinds.FirstOrDefault(k => k.Id == id);
    public EventDef? Event(string id) => Events.FirstOrDefault(e => e.Id == id);

    static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, Converters = { new JsonStringEnumConverter() } };

    /// <summary>Build from the two data files' text.</summary>
    public static SurveyData Parse(string rulesJson, string eventsJson)
    {
        var d = JsonSerializer.Deserialize<SurveyData>(rulesJson, Options) ?? throw new InvalidDataException("survey_rules.json is empty");
        d.Events = JsonSerializer.Deserialize<List<EventDef>>(eventsJson, Options) ?? throw new InvalidDataException("survey_events.json is empty");
        return d;
    }
}
