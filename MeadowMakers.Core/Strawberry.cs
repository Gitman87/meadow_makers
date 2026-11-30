namespace MeadowMakers.Core;

public sealed class Strawberry : Entity, IConsumable
{
    public const float DefaultRadius = 7f;
    public const float EatDurationSeconds = 2f;

    private float eatProgress;

    public bool BeingEaten { get; private set; }
    public bool IsConsumed { get; private set; }
    public float EatProgress => eatProgress;

    public Strawberry(Position position)
        : base(position, DefaultRadius)
    {
        BeingEaten = false;
        IsConsumed = false;
        eatProgress = 0f;
    }

    public bool TryStartEating()
    {
        if (BeingEaten || IsConsumed || !IsActive)
        {
            return false;
        }

        BeingEaten = true;
        return true;
    }

    public bool AdvanceEating(float deltaTime)
    {
        if (!BeingEaten || IsConsumed || deltaTime <= 0f)
        {
            return IsConsumed;
        }

        eatProgress += deltaTime;
        if (eatProgress >= EatDurationSeconds)
        {
            eatProgress = EatDurationSeconds;
            BeingEaten = false;
            IsConsumed = true;
            Deactivate();
            return true;
        }

        return false;
    }

    public void CancelEating()
    {
        if (!IsConsumed)
        {
            BeingEaten = false;
            eatProgress = 0f;
        }
    }
}
