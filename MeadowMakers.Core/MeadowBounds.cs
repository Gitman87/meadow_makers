namespace MeadowMakers.Core;

public sealed class MeadowBounds
{
    public const float DefaultWindowWidth = 960f;
    public const float DefaultWindowHeight = 720f;
    public const float DefaultMargin = 40f;

    public float WindowWidth { get; }
    public float WindowHeight { get; }
    public float Margin { get; }

    public float MinX => Margin;
    public float MaxX => WindowWidth - Margin;
    public float MinY => Margin;
    public float MaxY => WindowHeight - Margin;
    public float PlayableWidth => MaxX - MinX;
    public float PlayableHeight => MaxY - MinY;

    public MeadowBounds(
        float windowWidth = DefaultWindowWidth,
        float windowHeight = DefaultWindowHeight,
        float margin = DefaultMargin)
    {
        if (windowWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowWidth), "Window width must be positive.");
        }

        if (windowHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowHeight), "Window height must be positive.");
        }

        if (margin < 0 || margin * 2 >= windowWidth || margin * 2 >= windowHeight)
        {
            throw new ArgumentOutOfRangeException(nameof(margin), "Margin must leave a positive playable area.");
        }

        WindowWidth = windowWidth;
        WindowHeight = windowHeight;
        Margin = margin;
    }

    public bool Contains(Position position)
    {
        return position.X >= MinX
            && position.X <= MaxX
            && position.Y >= MinY
            && position.Y <= MaxY;
    }

    public Position Clamp(Position position)
    {
        float x = Math.Clamp(position.X, MinX, MaxX);
        float y = Math.Clamp(position.Y, MinY, MaxY);
        return new Position(x, y);
    }

    public Position GetRandomPosition(Random random)
    {
        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        float x = MinX + (float)random.NextDouble() * PlayableWidth;
        float y = MinY + (float)random.NextDouble() * PlayableHeight;
        return new Position(x, y);
    }
}
