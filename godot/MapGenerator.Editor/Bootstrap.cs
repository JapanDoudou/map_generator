using Godot;
using MapGenerator.Editor.Adapters.Core;
using MapGenerator.Editor.Generation;

namespace MapGenerator.Editor;

public partial class Bootstrap : Control
{
    public override void _EnterTree() =>
        GetNode<GenerationPanel>("Generation").Generator = new TerrainGenerator();
}
