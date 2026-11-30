namespace MeadowMakers.Core;

public abstract class Entity
{
    public Position Position { get; protected set; }
    public float Radius { get; protected set; }
    public bool IsActive { get; protected set; }

    protected Entity(Position position, float radius)
    {
        if (radius <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be positive.");
        }

        Position = position;
        Radius = radius;
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
