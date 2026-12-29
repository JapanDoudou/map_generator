using Godot;
using MapGenerator.Editor.Adapters.Core;
using MapGenerator.Editor.Generation;

namespace MapGenerator.Editor;

public partial class Bootstrap
{
    public override void _Ready()
    {
        var world = GetNode<GenerationPanel>("Generation");
        var city = GetNode<CityPanel>("City");
        var settings = world.GetNode<MapSettings>("%Settings");
        city.Configure(new CityAdapter(), settings.SetProfiles);
        world.GetNode<Button>("%OpenCity").Pressed += () =>
        {
            world.Hide();
            city.Show();
            city.Open();
        };
        city.GetNode<Button>("%BackWorld").Pressed += () =>
        {
            city.Hide();
            world.Show();
        };
    }
}
