using System.Collections.Generic;
using System.Linq;

namespace Ascension.Game.Ui;

/// <summary>One named member of the Ark's crew. Every crew member is an uploaded human mind wearing a sleeve.</summary>
public sealed record CrewMember(string Id, string Name, string Role, string Post, string Note);

/// <summary>
/// The ten named crew roles. Shared by the Administration panel and the Ark (which places them in rooms),
/// so a name changed here changes everywhere. Look people up by <see cref="CrewMember.Id"/>.
/// </summary>
public static class CrewRoster
{
    public static readonly IReadOnlyList<CrewMember> All = new CrewMember[]
    {
        new("chief-engineer", "Ines Okafor", "Chief engineer", "Fabrication", "Keeps the Ark's body sound. Talks to Atlas about his hull the way a doctor talks to a patient."),
        new("hangar-chief", "Tomas Reyes", "Hangar chief", "Drydock", "Runs the yards and the refits. Knows every Tender by its dents."),
        new("security-chief", "Mara Lindqvist", "Security chief", "Security post", "Guards the Ark's doors and the Lumen channel. Says little."),
        new("chief-medic", "Dr. Anil Rao", "Chief medic", "Medical bay", "Fits and mends sleeves. Woke you into yours."),
        new("quartermaster", "Odile Brandt", "Quartermaster", "Administration", "Counts every gram of ore and fuel, and answers the Republic's quota letters."),
        new("grove-keeper", "Sefa Mensah", "Grove keeper", "The Great Grove", "Tends the holograms and the few real trees. Names none of them."),
        new("cradle-biologist", "Dr. Yuki Tanabe", "Cradle biologist", "Cradle bay", "Studies every life sample the fleet brings home. Sleeps in the Cradle bay."),
        new("navigator", "Leon Abara", "Navigator", "Bridge", "Plots each crossing and reads the gate countdowns aloud, every morning."),
        new("comms-officer", "Priya Nandakumar", "Comms officer", "Comms", "Keeps the logs, the Republic line and, quietly, the Lumen channel."),
        new("core-keeper", "Bram Holt", "Reactor core keeper", "Reactor core", "Watches the fusion core that powers the Ark and the woken minds in the Vault."),
    };

    public static CrewMember? Find(string id) => All.FirstOrDefault(c => c.Id == id);
}
