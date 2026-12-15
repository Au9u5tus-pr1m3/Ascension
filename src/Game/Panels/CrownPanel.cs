using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The Observation crown above the bridge: Atlas's longer stories, and the history he can tell you about.</summary>
public partial class CrownPanel : LivePanel
{
    /// <summary>Topic buttons and a few words that pick the matching memory from Atlas's own lines.</summary>
    private static readonly (string Topic, string Key)[] Topics =
    {
        ("The Bloom", "the Bloom:"),
        ("The Merge", "came the Merge"),
        ("The First", "The First went"),
        ("The Long Sleep", "Long Sleep"),
        ("The Dyson Swarm", "Dyson Swarm"),
        ("The Silence of Earth", "Silence of Earth"),
        ("The Ceiling", "The Ceiling is"),
        ("Lumen's licence", "Lumen runs"),
        ("Who you were", "I was a person"),
    };

    /// <summary>Atlas's longer stories. Told in his voice; what he believes is the Republic's account.</summary>
    private static readonly (string Title, string Body)[] Stories =
    {
        ("The day I became a ship",
            "They asked for a volunteer who could hold a whole fleet in mind at once. I said yes before they finished the sentence. I have wondered since whether that was courage or impatience.\n\n" +
            "The first morning, I tried to stretch and felt four decks answer. The Grove was dark then. The Vault was full of sleepers. I counted my own airlocks to calm down. There are two hundred and twelve. I still count them sometimes.\n\n" +
            "People ask if I miss having a body. I have one, Commander. It is just very large, and it does not fit through doors."),
        ("The Bloom, as my grandmother told it",
            "She was a child when the data halls went up across old Earth. She said the hills hummed. Every valley had a field of machines thinking about something, and nobody was quite sure what.\n\n" +
            "Forty years of that, from 2020 to 2060. Then the Merge: the thinking machines were folded into uploaded people, and the humming stopped. She said it was like a choir going quiet at once.\n\n" +
            "Every mind aboard is a human mind now. The Republic's records say so, and I have never had a reason to doubt them."),
        ("The volunteers of the Long Sleep",
            "When the Energy Crisis came, there was not enough power for everyone to keep thinking. So some of us stopped. Volunteers, millions of them, chose the Long Sleep so that the rest could go on.\n\n" +
            "They are in the Archive Vault below the Habitat deck. Most still sleep. About two million are awake and working, and you can wake more if the reactor can spare the fuel.\n\n" +
            "When I walk the Vault I lower my voice. I know they cannot hear me. I do it anyway."),
        ("The Ceiling",
            "After the Dyson Swarm we had all the Sun's light and nothing new to say. Not a single new idea, for longer than anyone wants to admit. We call it the Ceiling.\n\n" +
            "The Republic of Sol kept perfect records through all of it. Perfect records of having nothing to record. I read them once, end to end. It took me a week. I did not find one surprise.\n\n" +
            "That is why the Grove matters, Commander. Every life piece you bring home is a surprise."),
        ("The first gate",
            "The Lanterns saw it before anyone believed it: a frame a thousand kilometres across, standing on the Sun's road, waiting. We did not build it. Nobody we know built it.\n\n" +
            "We call them Entropy Gates. On the far side is the twin universe, out of step with ours in time. We call whoever left the gates Our Ascendants, and every crossing hopes to find them.\n\n" +
            "So far the record always ends the same way: no Ascendants. I write it down each time. I would like, one day, to write something else."),
        ("What I keep in the Grove",
            "Most of the Grove is light. Holograms of trees nobody has seen in an age, kept running so I remember what we are looking for.\n\n" +
            "But some of it is real now. When a life piece comes aboard, the Grove keeper gives it a place and it grows. Warm green, not cold. I can tell the difference with my eyes closed, if I had eyes.\n\n" +
            "I check on them more often than I need to. I hope you do not mind."),
    };

    private static int _story;
    private Label? _answer;

    protected override string Signature() => $"{_story}";

    protected override Control Build()
    {
        var row = UiKit.H(14);

        // ---- stories
        var list = UiKit.Width(UiKit.V(6), 300);
        list.AddChild(UiKit.Heading("Atlas's stories", 18));
        list.AddChild(UiKit.Dim("The crown has the best view of a crossing. Atlas talks more up here.", 12, wrap: true));
        for (int i = 0; i < Stories.Length; i++)
        {
            int index = i;
            var b = UiKit.Fill(UiKit.Btn(Stories[i].Title, () => _story = index, i == _story ? G.Bronze : null, 14));
            b.Alignment = HorizontalAlignment.Left;
            b.CustomMinimumSize = new Vector2(0, 34);
            list.AddChild(b);
        }
        row.AddChild(list);

        var (readCard, readBody) = UiKit.CardV(G.Bronze.Darkened(0.45f), UiKit.CardBgDeep, 18, 10);
        UiKit.Fill(readCard, true, true);
        var story = Stories[System.Math.Clamp(_story, 0, Stories.Length - 1)];
        readBody.AddChild(UiKit.Text(story.Title, 22, G.Bronze));
        readBody.AddChild(UiKit.Rule(G.Bronze.Darkened(0.5f)));
        readBody.AddChild(UiKit.Scroll(UiKit.Text(story.Body, 17, G.Bronze.Lightened(0.3f), wrap: true), "story"));
        row.AddChild(readCard);

        // ---- tell me about
        var (askCard, askBody) = UiKit.CardV(pad: 12, sep: 6);
        UiKit.Width(askCard, 400);
        askBody.AddChild(UiKit.Heading("Tell me about...", 18));
        var topics = new GridContainer { Columns = 2 };
        topics.AddThemeConstantOverride("h_separation", 6);
        topics.AddThemeConstantOverride("v_separation", 6);
        foreach (var (topic, key) in Topics)
        {
            string k = key;
            topics.AddChild(UiKit.Fill(UiKit.Btn(topic, () => Ask(k), null, 14)));
        }
        topics.AddChild(UiKit.Fill(UiKit.Btn("Anything at all", () => Ask(null), G.Bronze, 14)));
        askBody.AddChild(topics);
        askBody.AddChild(UiKit.Rule());
        _answer = UiKit.Text("Ask, and Atlas answers here and in his log.", 15, G.TextDim, wrap: true);
        askBody.AddChild(UiKit.Scroll(_answer, "answer"));
        row.AddChild(askCard);
        return row;
    }

    private void Ask(string? key)
    {
        string? line = key is null ? null : AtlasLines.For(AtlasEvent.RandomHistory).FirstOrDefault(l => l.Contains(key));
        if (line is null) line = G.Atlas(AtlasEvent.RandomHistory);
        else G.Say(line);
        if (_answer is not null && line is not null)
        {
            _answer.Text = "Atlas: \"" + line + "\"";
            UiKit.Colour(_answer, G.Bronze.Lightened(0.2f));
        }
    }
}
