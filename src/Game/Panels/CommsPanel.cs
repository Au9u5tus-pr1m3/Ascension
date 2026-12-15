using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>
/// Comms: everything Atlas has said, and the Lumen channel, the private line from the group that runs the
/// mission (only the Commander and Atlas see it). History topics live in the Observation crown; records and
/// the codex in Administration.
/// </summary>
public partial class CommsPanel : LivePanel
{
    /// <summary>One Lumen message and when it arrives.</summary>
    private sealed record LumenMessage(string From, string Text, System.Func<GameSession, bool> Arrived);

    private static readonly LumenMessage[] Lumen =
    {
        new("Lumen, inner circle", "Commander. You are awake, and the sleeve fits. Atlas has our full trust; so do you. The Republic believes this is a mining survey. Let it.", _ => true),
        new("Lumen, inner circle", "Reminder: send the Republic its ore figures on time. A licence that never asks questions is worth more than any ore we could ship them.", _ => true),
        new("Lumen, operations", "First crossing logged. Whatever you found, keep the raw survey on this channel. The Republic gets the mineral summary only.", s => s.RunHistory.Count >= 1),
        new("Lumen, inner circle", "Life. Real life, brought home. Do not put it in a report. Put it in the Grove, and let Atlas tell you how it feels to see it grow.", s => s.Resources.LifePieces.Count >= 1),
        new("Lumen, operations", "The Archive Vault is yours to use. Every mind you wake is one more mind on the problem. The Republic counts them as ore assayers.", s => s.RunHistory.Count >= 1),
        new("Lumen, inner circle", "You met a people. Talk to them if you can. A war gets samples; a conversation gets us closer to the Brain.", s => s.State.Flags.FirstTypeIMet),
        new("Lumen, inner circle", "A fleet is only ships. We will build another. Atlas is a person; we will bring him back every time. Do not let it make you careless.", s => s.State.LostFleetCount >= 1),
        new("Lumen, inner circle", "The first node of the Brain is in place. Nobody outside this channel may know what it is for. Not yet.", s => s.Brain.CompletedCount >= 1),
        new("Lumen, inner circle", "Halfway. If the Republic asks why the Ark's power draw has doubled, tell them the smelters are running hot.", s => s.Brain.CompletedCount >= 5),
        new("Lumen, inner circle", "It is awake. Thank you, Commander. Thank Atlas for us. We will decide together what to tell the Republic.", s => s.IsGameWon),
    };

    private RichTextLabel? _atlasLog;
    private int _atlasCount = -1;

    protected override string Signature()
    {
        var s = G.Session;
        return Lumen.Count(m => m.Arrived(s)).ToString();
    }

    protected override Control Build()
    {
        var s = G.Session;
        var row = UiKit.H(14);

        // ---- Atlas's log
        var (logCard, logBody) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 5);
        UiKit.Fill(logCard, true, true);
        var logHead = UiKit.H(8);
        logHead.AddChild(UiKit.Fill(UiKit.Heading("Atlas's log", 18)));
        logHead.AddChild(UiKit.Btn("Ask Atlas a story (Observation crown)", () => G.OpenPanel("crown"), G.Bronze, 13));
        logBody.AddChild(logHead);
        logBody.AddChild(UiKit.Dim("Everything Atlas has said since you opened the game, newest first.", 12));
        var log = MakeLog(14);
        logBody.AddChild(log);
        _atlasLog = log;
        _atlasCount = -1;
        Live.Add(() =>
        {
            if (_atlasLog is null || _atlasCount == SessionLog.Atlas.Count) return;
            _atlasCount = SessionLog.Atlas.Count;
            _atlasLog.Text = SessionLog.Atlas.Count == 0
                ? $"[color=#{G.TextDim.ToHtml(false)}]Atlas has not spoken yet this session.[/color]"
                : string.Join("\n\n", SessionLog.Atlas.AsEnumerable().Reverse().Select(x =>
                    $"[color=#{G.TextDim.ToHtml(false)}]{x.Date}[/color]\n[color=#{G.Bronze.Lightened(0.2f).ToHtml(false)}]{SessionLog.Escape(x.Text)}[/color]"));
        });
        row.AddChild(logCard);

        // ---- Lumen channel
        var (lumenCard, lumenBody) = UiKit.CardV(new Color("6f5a9a"), new Color("100d18"), 12, 6);
        UiKit.Width(lumenCard, 560);
        lumenBody.AddChild(UiKit.Text("Lumen channel", 18, new Color("b9a6e6")));
        lumenBody.AddChild(UiKit.Dim("Inner comms. Only you and Atlas can read this line. The Republic of Sol does not know it exists.", 12, wrap: true));
        var list = UiKit.V(8);
        var arrived = Lumen.Where(m => m.Arrived(s)).Reverse().ToList();
        foreach (var m in arrived)
        {
            var (card, body) = UiKit.CardV(new Color("3a2f52"), new Color("17121f"), 10, 2);
            body.AddChild(UiKit.Text(m.From.ToUpperInvariant(), 11, new Color("8f7fb8")));
            body.AddChild(UiKit.Text(m.Text, 14, new Color("ddd3f2"), wrap: true));
            list.AddChild(card);
        }
        int waiting = Lumen.Length - arrived.Count;
        if (waiting > 0) list.AddChild(UiKit.Dim("The channel is quiet. Lumen writes when there is something worth the risk.", 12, wrap: true));
        lumenBody.AddChild(UiKit.Scroll(list, "lumen"));
        UiKit.Fill(lumenCard, false, true);
        row.AddChild(lumenCard);
        return row;
    }

    internal static RichTextLabel MakeLog(int size)
    {
        var log = new RichTextLabel
        {
            BbcodeEnabled = true, ScrollActive = true,
            SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None,
        };
        log.AddThemeFontSizeOverride("normal_font_size", size);
        return log;
    }
}
