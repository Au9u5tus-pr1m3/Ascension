using Ascension.Game.Ark;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game;

/// <summary>Entry point. Boots the session, ticks it, autosaves, and builds the scene tree in code.</summary>
public partial class Main : Node
{
    private double _sinceSave;
    private ArkHub? _hub;

    public override void _Ready()
    {
        GD.Print("Ascension booting");
        G.Boot();
        AddChild(new Hud { Name = "Hud" });
        AddChild(new PanelHost { Name = "PanelHost" });

        if (!G.Ui.OpeningDone)
        {
            var opening = new OpeningSequence { Name = "Opening" };
            opening.Finished += () =>
            {
                G.Ui.OpeningDone = true;
                opening.QueueFree();
                StartHub();
                G.Save();
            };
            AddChild(opening);
        }
        else
        {
            StartHub();
        }
    }

    private void StartHub()
    {
        _hub = new ArkHub { Name = "ArkHub" };
        AddChild(_hub);
        MoveChild(_hub, 0);
    }

    public override void _Process(double delta)
    {
        G.Session.Tick(delta);
        G.Pump();
        _sinceSave += delta;
        if (_sinceSave >= 30)
        {
            _sinceSave = 0;
            G.Save();
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            G.Save();
            GetTree().Quit();
        }
    }
}
