namespace MeadowMakers.Core;

public readonly struct Position
{
    public float X { get; }
    public float Y { get; }

    public Position(float x, float y)
    {
        X = x;
        Y = y;
    }

    public float DistanceTo(Position other)
    {
        float dx = X - other.X;
        float dy = Y - other.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    public Position Move(float dx, float dy)
    {
        return new Position(X + dx, Y + dy);
    }
}
