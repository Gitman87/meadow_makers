namespace MeadowMakers.Core;

public abstract class Animal : Entity, IUpdatable
{
    public const float ActionFieldMultiplier = 5f;

    public bool Alive { get; protected set; }
    public float AngleDegrees { get; protected set; }
    public abstract float Speed { get; }
    public float ActionFieldRadius => Radius * ActionFieldMultiplier;

    protected Animal(Position position, float radius, float initialAngleDegrees)
        : base(position, radius)
    {
        Alive = true;
        AngleDegrees = NormalizeAngle(initialAngleDegrees);
    }

    public virtual void Kill()
    {
        Alive = false;
        Deactivate();
    }

    public bool IsWithinActionField(Position target)
    {
        return Position.DistanceTo(target) <= ActionFieldRadius;
    }

    public abstract void Update(float deltaTime);

    protected void MoveForward(float distance)
    {
        // 0 deg = North (up), 90 deg = East (right), 180 deg = South (down), 270 deg = West (left)
        float radians = AngleDegrees * (MathF.PI / 180f);
        float dx = MathF.Sin(radians) * distance;
        float dy = -MathF.Cos(radians) * distance;
        Position = Position.Move(dx, dy);
    }

    protected float GetAngleTo(Position target)
    {
        float dx = target.X - Position.X;
        float dy = target.Y - Position.Y;
        float radians = MathF.Atan2(dx, -dy);
        return NormalizeAngle(radians * (180f / MathF.PI));
    }

    protected static float NormalizeAngle(float degrees)
    {
        float normalized = degrees % 360f;
        if (normalized < 0f)
        {
            normalized += 360f;
        }

        return normalized;
    }
}
