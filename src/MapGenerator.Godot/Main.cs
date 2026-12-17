using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class Main : Label
{
    public override void _Ready()
    {
        Text = ProductInfo.Name;
    }
}
