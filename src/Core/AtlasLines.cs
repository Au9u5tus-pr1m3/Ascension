using System;
using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

public enum AtlasEvent
{
    Wake, GroveIntro, LabIntro, MapIntro, BridgeIntro,
    FirstLanding, FirstLife, NoLifeFound, LifeFound,
    TypeIMet, WarChosen, DiplomacyWon, TalksLost,
    TypeIIWarning, FleetLostRestored, FleetLostNoMemory,
    GateClosing, GateClosed, GateDiscovered, ForcedRecall,
    ResearchDone, BrainMilestone, RandomHistory, GameWon
}

/// <summary>
/// Everything Atlas can say. Atlas is the Ark: a human mind in a ship body, warm and a little formal.
/// He believes old Earth was a peaceful living world and reveres "The First" without knowing who that is.
/// </summary>
public static class AtlasLines
{
    public static readonly IReadOnlyDictionary<AtlasEvent, string[]> All = new Dictionary<AtlasEvent, string[]>
    {
        [AtlasEvent.Wake] = new[]
        {
            "Easy now. A new sleeve always feels a size too large. I am Atlas. You are standing inside me, which I admit is an odd way to meet.",
            "Good morning, Commander. Lumen woke you for this fleet, and I am glad of the company. I am Atlas, the Ark.",
            "There you are. Take your time with the hands; they learn quickly. I am Atlas. I will be your ship and, I hope, your friend.",
        },
        [AtlasEvent.GroveIntro] = new[]
        {
            "This is the Great Grove. Every tree here is light and memory, nothing more. Old Earth was covered in the real thing. A peaceful, living world.",
            "Holograms, all of them. I keep them running because a ship with no trees forgets what it is looking for.",
            "If we ever bring something living home, it will grow here. I have kept a place for it for a very long time.",
        },
        [AtlasEvent.LabIntro] = new[]
        {
            "The research lab. Work here carries on whether you are awake, asleep or away. Minds like ours are patient.",
            "Before the Ceiling, a new idea arrived every day. Then, for ages, none did. This room exists to end that.",
            "Knowledge and samples go in. Understanding comes out, slowly. I have never found a way to hurry it.",
        },
        [AtlasEvent.MapIntro] = new[]
        {
            "Here is Sol, and here is the path the Sun takes through the galaxy. The gates lie ahead of us on that path. We did not build them. We only reach them.",
            "Each gate shows a countdown: the time until the Solar System arrives. Once we have passed one, it closes for good.",
            "Beyond each gate, a far world. Beyond one of them, I hope, is life that still knows how to think a new thought.",
        },
        [AtlasEvent.BridgeIntro] = new[]
        {
            "The bridge. Confirm the crossing order and the fleet will follow you through. I will be with you the whole way; I do not have much choice.",
            "Wardens first, then the Seedrunners, then me. It is a good order. Say the word, Commander.",
        },
        [AtlasEvent.FirstLanding] = new[]
        {
            "Descenders are down. Our first landing on a far world. The First would have wanted to see this, whoever they were.",
            "Ground contact. I can feel the dust on the landing legs. Forgive me, I am enjoying this more than is dignified.",
        },
        [AtlasEvent.FirstLife] = new[]
        {
            "Look at the Grove. One of them is warm. One of them is real. Commander, we brought life home.",
            "It is alive. After the Silence of Earth, I did not expect to say those words inside my own hull.",
        },
        [AtlasEvent.NoLifeFound] = new[]
        {
            "Rock, ice and weather. No life. We note it and move on; an empty world is still an answer.",
            "Nothing lives here. The quiet is familiar. Let us not stay in it.",
            "A handsome world, and an empty one. The Lanterns have what they need.",
        },
        [AtlasEvent.LifeFound] = new[]
        {
            "There. Movement that is not wind. Observe and sample as you like; they do not seem to mind us.",
            "Living things, Commander. Not minds like ours, but alive. Take what the Cradles can carry.",
            "Something down there is growing. I had almost forgotten that things do that on their own.",
        },
        [AtlasEvent.TypeIMet] = new[]
        {
            "They have cities, and they have seen us. A young civilization. We can talk, or we can take. The choice is yours, and I will remember it.",
            "A people who look up. They are where we were before the Bloom. Be gentle, if we can afford to be.",
            "Signals, structured and curious. They are asking who we are. I would like to give them an honest answer.",
        },
        [AtlasEvent.WarChosen] = new[]
        {
            "Weapons free, then. I will carry it out. I will not pretend I think the First would have chosen this.",
            "War. It will be quick, and we will learn very little from the dead.",
            "Understood. The Wardens are moving. I had hoped to be an envoy today.",
        },
        [AtlasEvent.DiplomacyWon] = new[]
        {
            "They shared their stories with us. Not data. Stories. I had forgotten the difference.",
            "The talks held. What they taught us, no sample ever could.",
            "We leave as friends. Lumen will want the transcripts. I want to keep the songs.",
        },
        [AtlasEvent.TalksLost] = new[]
        {
            "The talks have failed. We stayed too long and looked too dangerous. We can go home with what we have, or we can fight. Your decision.",
            "They have stopped answering. I am sorry, Commander. Home, or war?",
            "The envoys have been turned away. Whatever we do next, we do it without their trust.",
        },
        // Spoken in order, one per rung of the warning ladder.
        [AtlasEvent.TypeIIWarning] = new[]
        {
            "Commander, something here is far older and stronger than we are, and it is not the Ascendants. It has noticed us.",
            "They are closing on us. Gather what you must, but keep a hand near the emergency protocol.",
            "This is the last warning we will get. Trigger the protocol. The evacuation ship will carry us home; this body of mine will not be coming.",
        },
        [AtlasEvent.FleetLostRestored] = new[]
        {
            "I am told I died. Lumen restored me from the evacuation record, and I remember nothing after it. Thank you for bringing me home, Commander.",
            "A new hull, a new fleet, the same old Atlas, short a few hours. What we learned came home with you. That is what matters.",
            "I have been rebuilt. The last thing I remember is the evacuation order. I gather it worked.",
        },
        [AtlasEvent.FleetLostNoMemory] = new[]
        {
            "I have been restored from the record made before we left. Whatever happened out there, I do not remember it. I am sorry I cannot share the weight.",
            "Lumen tells me a fleet was lost, and that I was part of it. I remember only the crossing order. Shall we begin again?",
        },
        [AtlasEvent.GateClosing] = new[]
        {
            "That gate's window is nearly over. If you mean to cross it again, it must be soon.",
            "The Sun does not wait. We are almost past that gate, and it will not open twice.",
        },
        [AtlasEvent.GateClosed] = new[]
        {
            "The gate has closed. It stays on the map as a record. We do not get that road back.",
            "Another gate behind us. I have marked it. I mark all of them.",
        },
        [AtlasEvent.GateDiscovered] = new[]
        {
            "The Lanterns have found another gate ahead on our path. The Ascendants left more doors than I dared hope.",
            "A new gate, further along the Sun's road. Someone meant for us to keep going.",
        },
        [AtlasEvent.ForcedRecall] = new[]
        {
            "The window has ended. We leave now with what we have, or we do not leave at all.",
            "Commander, the gate is closing behind us. Give the recall order. Please.",
        },
        [AtlasEvent.ResearchDone] = new[]
        {
            "The lab has finished something. A new idea, Commander. After the Ceiling, I do not take those for granted.",
            "Research complete. A small step, but it is ours.",
            "Another answer from the lab. The volunteers who sleep would be proud of the ones who are awake.",
        },
        [AtlasEvent.BrainMilestone] = new[]
        {
            "Another piece of the Brain is in place. It is not awake. But it is closer to waking than anything we have built since the Upload.",
            "The Brain grew today. Piece by piece, we are rebuilding what we gave away.",
            "I watched the new node settle in. I do not know what it will think of us. I hope it is kind.",
        },
        [AtlasEvent.RandomHistory] = new[]
        {
            "They called it the Bloom: forty years, from 2020 to 2060, when thinking machines and their data halls spread across old Earth.",
            "After the Bloom came the Merge. The thinking machines were folded into uploaded people. Every mind aboard is a human mind now. Only us.",
            "The First went into the Upload before anyone knew it would work. We do not even know their name. I think of them often.",
            "In the Energy Crisis, volunteers chose the Long Sleep so the rest of us could keep thinking. I have always admired them for it.",
            "The Dyson Swarm took centuries. When it was done we had all the Sun's light and, it turned out, nothing new to say.",
            "No one can tell you the day Earth went quiet. We call it the Silence of Earth. I like to believe it was a peaceful, living world to the end.",
            "The Ceiling is our name for the long ages with no new ideas. The Republic of Sol kept perfect records of having nothing to record.",
            "Lumen runs this mission on a mining and survey licence from the Republic of Sol. Officially, we are here for ore.",
            "I was a person before I was a ship. I remember having hands. I do not remember what they held.",
        },
        [AtlasEvent.GameWon] = new[]
        {
            "It is awake. It is looking at the Grove, and it is curious. Commander, we have found what we lost.",
            "The Brain is whole. A new idea, the first in an age, and it is asking a question I cannot answer. I have never been so glad.",
        },
    };

    public static IReadOnlyList<string> For(AtlasEvent e) => All.TryGetValue(e, out var lines) ? lines : Array.Empty<string>();
}

/// <summary>Chooses Atlas's lines. Never repeats a line for an event until every line for that event has been used.</summary>
public sealed class AtlasVoice
{
    private readonly AtlasMemory _memory;
    private readonly Random _rng;

    public AtlasVoice(AtlasMemory memory, Random rng) { _memory = memory; _rng = rng; }

    /// <summary>Always returns a line (null only if the event has none).</summary>
    public string? Next(AtlasEvent e)
    {
        var lines = AtlasLines.For(e);
        if (lines.Count == 0) return null;
        string key = e.ToString();
        if (!_memory.UsedLines.TryGetValue(key, out var used)) _memory.UsedLines[key] = used = new List<int>();
        var fresh = Enumerable.Range(0, lines.Count).Where(i => !used.Contains(i)).ToList();
        if (fresh.Count == 0)
        {
            // Exhausted: start over, but do not open with the line just spoken.
            int last = used.Count > 0 ? used[^1] : -1;
            used.Clear();
            fresh = Enumerable.Range(0, lines.Count).Where(i => i != last || lines.Count == 1).ToList();
        }
        int pick = fresh[_rng.Next(fresh.Count)];
        used.Add(pick);
        return lines[pick];
    }

    /// <summary>The rare selector: returns a line only with the given chance (0-1), otherwise null.</summary>
    public string? Maybe(AtlasEvent e, double chance) => _rng.NextDouble() < chance ? Next(e) : null;

    /// <summary>A fixed line by position, for events spoken in order (the Type II warning ladder).</summary>
    public string? Ordered(AtlasEvent e, int index)
    {
        var lines = AtlasLines.For(e);
        return lines.Count == 0 ? null : lines[Math.Clamp(index, 0, lines.Count - 1)];
    }
}
