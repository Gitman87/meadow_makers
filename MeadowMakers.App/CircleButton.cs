using System.Numerics;

namespace MeadowMakers.App;

public sealed class CircleButton
{
    public Vector2 Center { get; }
    public float Radius { get; }
    public bool Enabled { get; }
    public string Tooltip { get; }

    public CircleButton(float x, float y, float radius, bool enabled = true, string tooltip = "")
    {
        Center = new Vector2(x, y);
        Radius = radius;
        Enabled = enabled;
        Tooltip = tooltip;
    }

    public bool IsHovered(Vector2 mousePosition)
    {
        return Vector2.Distance(Center, mousePosition) <= Radius;
    }

    public bool IsClicked(Vector2 mousePosition, bool mouseLeftPressed)
    {
        return Enabled && mouseLeftPressed && IsHovered(mousePosition);
    }
}
