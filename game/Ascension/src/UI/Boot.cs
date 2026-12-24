using Godot;

namespace Ascension;

/// <summary>First scene. Goes to the title, or straight to a test scene when asked.</summary>
public partial class Boot : Node
{
    public override void _Ready()
    {
        if (Shot.I.Args.ContainsKey("idle")) return;
        if (Shot.I.Arg("saves") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new SaveTour()); if (Shot.I.Arg("perf") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new PerfTour()); if (Shot.I.Arg("pkeys") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new FilmKeys()); if (Shot.I.Arg("pipes") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new PipeList()); if (Shot.I.Arg("plain") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new PlainTest()); if (Shot.I.Arg("loop") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new LoopTest()); if (Shot.I.Arg("ui") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new UiTour()); if (Shot.I.Arg("padtour") != "") GetTree().Root.CallDeferred(Node.MethodName.AddChild, new PadTour());
        var s = Shot.I.Arg("scene");
        Director.I.Goto(s != "" ? "res://" + s : "res://scenes/title.tscn", 0f, 1.5f);
    }
}
