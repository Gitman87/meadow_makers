namespace MeadowMakers.Core;

public interface IConsumable
{
    Position Position { get; }
    bool BeingEaten { get; }
    bool IsConsumed { get; }

    bool TryStartEating();
    bool AdvanceEating(float deltaTime);
    void CancelEating();
}
