using System.Collections.Generic;
using System.Linq;
using Ascension.Game.Ark.Layout;
using Ascension.Game.Ui;

namespace Ascension.Game.Ark;

/// <summary>Words aboard the Ark: the crew roster, short lines for rooms you can visit, and what each deck holds.</summary>
public static class ArkContent
{
    /// <summary>Named crew come from the shared <see cref="CrewRoster"/> (names and roles); here we add body, deck, post and lines.</summary>
    public static readonly CrewDef[] Crew =
    {
        Named("chief-engineer", MachineKind.Labour, "d4", "fab", false,
            "The hull is sound, Commander. I listen to it every morning, the way you would listen to a patient.",
            "If you hear a knock in the deck plates, that is me. Or the ship. Usually me."),
        Named("hangar-chief", MachineKind.Labour, "d4", "drydock", false,
            "Every Tender comes home with new dents. I know them all by their dents.",
            "Bring the Descenders back with all their bolts, please. I count them."),
        Named("security-chief", MachineKind.War, "d1", "security", false,
            "Command deck is secure. It is always secure. I check anyway.",
            "Nobody passes the Lumen door but you. I make sure of it."),
        Named("chief-medic", MachineKind.Research, "d2", "medical", false,
            "Your sleeve is settling well. Tell me if your hands ever feel like someone else's.",
            "I fitted you myself. Walk a little each day; the balance comes back on its own."),
        Named("quartermaster", MachineKind.Labour, "d1", "admin", false,
            "Every gram of ore and fuel counted, twice. The third count is for luck.",
            "The Republic wrote again about quotas. I answered very politely and very slowly."),
        Named("grove-keeper", MachineKind.Research, "d3", "grove", false,
            "The trees are light and memory. When something real takes root, you will see the difference.",
            "I do not name them. If I named them I would never stop talking to them."),
        Named("cradle-biologist", MachineKind.Research, "d3", "cradle", false,
            "Nothing alive leaves the Cradle uncleared. Not even if it asks nicely.",
            "Bring me something that breathes, Commander. I have been studying dust for a decade."),
        Named("navigator", MachineKind.Research, "d1", "bridge", true,
            "Course is plotted to the gate. I read the countdowns every morning; it calms me.",
            "I have no hands, Commander, so I steer with arithmetic. It has never once complained."),
        Named("comms-officer", MachineKind.Research, "d1", "comms", true,
            "The Republic still believes we are out here mining. I keep the story tidy.",
            "The logs are in order. The quiet line is in order too. You know the one."),
        Named("core-keeper", MachineKind.War, "d4", "reactor", false,
            "The core hums a low note today. That is a good day.",
            "Below us is the keel. I go down sometimes, just to hear the ship breathe."),
        // unnamed crew
        new(null, "research machine", MachineKind.Research, "d3", "lab-sci", false, System.Array.Empty<string>()),
        new(null, "research machine", MachineKind.Research, "d3", "lab-def", false, System.Array.Empty<string>()),
        new(null, "research machine", MachineKind.Research, "d3", "dna", false, System.Array.Empty<string>()),
        new(null, "war machine", MachineKind.War, "d1", "fleet", false, System.Array.Empty<string>(), Patrol: true),
        new(null, "war machine", MachineKind.War, "d4", "armoury", false, System.Array.Empty<string>()),
        new(null, "labour machine", MachineKind.Labour, "d4", "cargo", false, System.Array.Empty<string>()),
        new(null, "labour machine", MachineKind.Labour, "d2", "store2", false, System.Array.Empty<string>()),
        new(null, "labour machine", MachineKind.Labour, "d4", "hangar-stbd", false, System.Array.Empty<string>()),
    };

    private static CrewDef Named(string rosterId, MachineKind kind, string level, string room, bool thinker, params string[] lines)
    {
        var m = CrewRoster.Find(rosterId);
        string name = m?.Name ?? rosterId;
        string role = (m?.Role ?? rosterId).ToLowerInvariant();
        return new CrewDef(name, role, kind, level, room, thinker, lines);
    }

    /// <summary>Short lines for rooms you can visit (kind "place" or "sub"); falls back to the room's notes.</summary>
    public static readonly Dictionary<string, string> PlaceLines = new()
    {
        ["security"] = "War-machine crew keep the command area. They salute with whatever limb is nearest.",
        ["office"] = "Your office. A desk, a chair, and a plant someone keeps alive for you.",
        ["medical"] = "Sleeve-fitting cradles, still warm. You woke in one of these; Dr. Rao keeps them ready, just in case.",
        ["quarters"] = "Your quarters. Someone has folded a blanket very carefully. The crew have no use for blankets.",
        ["view-cmd"] = "A private window. The fleet keeps pace beside the Ark, small lights holding formation.",
        ["commons"] = "The communal hall. Games, music, memories traded like cards. Morale shows here first.",
        ["alcoves"] = "Charging alcoves. Each one holds a keepsake: a photograph, a pebble, a button from a coat long gone.",
        ["view-stbd"] = "The starboard window. Crew come here to watch the fleet and say very little.",
        ["view-port"] = "The port window. Somewhere back there is everything you left.",
        ["chapel"] = "A quiet room. The crew speak here of The First, and of what waits beyond the last gate.",
        ["workshop"] = "Sleeve frames on their racks. Spare bodies, waiting for nobody in particular.",
        ["canopy"] = "The canopy walk. Below, the Great Grove glows: every tree a memory of Earth, held in light.",
        ["biovault"] = "Cold storage for every sample. Frost on the drawers, and a careful label on each.",
        ["dna"] = "Earth's surviving genetic records. The Grove's trees are grown from these, as light.",
        ["xeno"] = "The xenobiology lab. Whatever we met out there, its life is studied here.",
        ["prep"] = "A Descender on its cradle, being readied for the next world.",
        ["reactor"] = "Two fusion reactors, glowing blue. Bram Holt knows every sound they make.",
        ["engineering"] = "Engineering control. Every system aboard reports here, and then, mostly, to Ines Okafor.",
        ["lifesupport"] = "Radiators and air. The algae tanks bubble quietly; the crew do not breathe, but the Grove does.",
        ["fuel"] = "Deuterium and helium-3 in their spheres. The Harvesters dock at the hull port outside.",
        ["armoury"] = "The Warden liaison and the armoury. Racked, counted, and hopefully never needed.",
        ["cargo"] = "Cargo holds, stacked high. The Forges dock at the hull ports.",
        ["hangar-port"] = "The port hangar. Descenders and Tenders on their pads, the launch bay behind them.",
        ["hangar-stbd"] = "The starboard hangar. A Tender's engines tick as they cool.",
        ["lumen"] = "The Lumen channel. Only you and Atlas come here. The line to Lumen is quiet, and listening.",
        ["crown"] = "The observation crown. The whole sky, and the fleet below it.",
        ["keel-core"] = "Reactor core access. The deepest hum in the ship, felt more than heard.",
        ["keel-evac"] = "The emergency evacuation ship. Fuelled, sealed, and waiting for the day we hope never comes.",
        ["keel-ballast"] = "Ballast and the structural spine. The bones of the Ark.",
    };

    public static string? LineFor(RoomPlan r) =>
        PlaceLines.TryGetValue(r.Id, out var line) ? line : r.Notes;

    /// <summary>Panel and place rooms on a level, for the lift panel.</summary>
    public static string Summary(DeckPlan d)
    {
        var names = d.Rooms.Where(r => !r.IsFiller).OrderBy(r => r.IsPanel ? 0 : 1).Select(r => r.Name).Take(7).ToList();
        if (d.HasCore) names.Add("Mind core");
        if (d.Tram != null) names.Add("Tram");
        return string.Join(" · ", names);
    }

    public const string CoreLine =
        "The mind core. Millions of thinkers are awake in there, without bodies, working. Say hello: someone always answers.";
    public const string CorePointOut =
        "That column is the mind core, Commander. It runs through every deck. Millions of thinkers live in it, awake and working, without bodies. They are crew, the same as anyone.";
}

/// <summary>Named hooks for sound, to be filled in once audio assets exist. Every method is a no-op for now.</summary>
public static class ArkAudio
{
    /// <summary>Low ship hum, a different pitch per deck (1-4; 0 crown, 5 keel).</summary>
    public static void DeckHum(int deck) { }
    /// <summary>A console or UI beep: "use", "deny", "lift", "tram", "hatch", "waypoint".</summary>
    public static void Beep(string kind) { }
    /// <summary>Vent and air-handling loop; louder in engineering.</summary>
    public static void Vents(bool on) { }
    /// <summary>Soft music while in or above the Great Grove.</summary>
    public static void GroveMusic(bool on) { }
    /// <summary>A sliding door opening or closing.</summary>
    public static void Door(bool opening) { }
    /// <summary>Red-alert klaxon loop during a Type II warning.</summary>
    public static void Alert(bool on) { }
}
