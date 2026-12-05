namespace MeadowMakers.Core;

public class Rabbit : Animal
{
    public const int MaxFoodEaten = 3;
    public const float MaxHungerSeconds = 90f;
    public const float FemaleWaitSeconds = 10f;
    public const float MatingDurationSeconds = 3f;
    public const float PregnancyDurationSeconds = 3f;
    public const float MoveRestSeconds = 2f;
    public const float AfterEatRestSeconds = 3f;
    public const float AfterBirthRestSeconds = 3f;
    public const float AfterMatingRestSeconds = 2f;
    public const float MinWanderDistance = 60f;
    public const float MaxWanderDistance = 600f;

    public const float Stage1Radius = 10f;
    public const float Stage2Radius = 14f;
    public const float Stage3Radius = 18f;

    public const float Stage1Speed = 80f;
    public const float Stage2Speed = 100f;
    public const float Stage3Speed = 140f;

    private readonly MeadowBounds bounds;
    private readonly Random random;

    private float remainingWanderDistance;
    private float stateTimer;
    private Strawberry? targetStrawberry;
    private Rabbit? targetMate;
    private Rabbit? matePartner;
    private bool justStartedMating;

    public RabbitSex Sex { get; }
    public int Stage { get; private set; }
    public int FoodEaten { get; private set; }
    public float Hunger { get; private set; }
    public bool SexReady { get; private set; }
    public bool SearchingFemale => Alive && Sex == RabbitSex.Male && SexReady && !Mating;
    public bool Mating { get; private set; }
    public RabbitState State { get; private set; }
    public bool ReadyToGiveBirth { get; private set; }

    public override float Speed
    {
        get
        {
            if (Stage == 1)
            {
                return Stage1Speed;
            }

            if (Stage == 2)
            {
                return Stage2Speed;
            }

            return Stage3Speed;
        }
    }

    public Rabbit(
        Position position,
        RabbitSex sex,
        MeadowBounds bounds,
        Random random,
        int initialStage = 1,
        int initialFoodEaten = 0)
        : base(position, GetRadiusForStage(initialStage), 0f)
    {
        if (bounds == null)
        {
            throw new ArgumentNullException(nameof(bounds));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        if (initialStage < 1 || initialStage > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(initialStage), "Stage must be 1, 2, or 3.");
        }

        if (initialFoodEaten < 0 || initialFoodEaten > MaxFoodEaten)
        {
            throw new ArgumentOutOfRangeException(nameof(initialFoodEaten), "Food eaten must be between 0 and 3.");
        }

        this.bounds = bounds;
        this.random = random;

        Sex = sex;
        Stage = initialStage;
        FoodEaten = initialFoodEaten;
        Hunger = 0f;
        Position = bounds.Clamp(position);

        if (Stage == 3 && FoodEaten >= MaxFoodEaten)
        {
            SexReady = true;
            if (Sex == RabbitSex.Female)
            {
                EnterWaitingForMate();
                return;
            }
        }

        PickRandomWander();
    }

    public static float GetRadiusForStage(int stage)
    {
        if (stage == 1)
        {
            return Stage1Radius;
        }

        if (stage == 2)
        {
            return Stage2Radius;
        }

        if (stage == 3)
        {
            return Stage3Radius;
        }

        throw new ArgumentOutOfRangeException(nameof(stage), "Stage must be 1, 2, or 3.");
    }

    public bool IsEligibleForMating()
    {
        return Alive
            && Sex == RabbitSex.Female
            && SexReady
            && !Mating
            && State == RabbitState.WaitingForMate;
    }

    public void SetDirectionForTesting(float angleDegrees, float distance)
    {
        AngleDegrees = NormalizeAngle(angleDegrees);
        remainingWanderDistance = Math.Max(0f, distance);
    }

    public void ScanForMate(IReadOnlyList<Rabbit> rabbits)
    {
        if (!Alive || Sex != RabbitSex.Male || !SexReady || Mating)
        {
            return;
        }

        if (State != RabbitState.Wandering && State != RabbitState.SeekingFood)
        {
            return;
        }

        List<Rabbit> candidates = new List<Rabbit>();
        for (int i = 0; i < rabbits.Count; i++)
        {
            Rabbit other = rabbits[i];
            if (other != this && other.IsEligibleForMating() && IsWithinActionField(other.Position))
            {
                candidates.Add(other);
            }
        }

        if (candidates.Count == 0)
        {
            return;
        }

        targetStrawberry = null;
        targetMate = candidates[random.Next(candidates.Count)];
        State = RabbitState.SeekingMate;
        AngleDegrees = GetAngleTo(targetMate.Position);
    }

    public void ScanForFood(IReadOnlyList<Strawberry> strawberries)
    {
        if (!Alive || State != RabbitState.Wandering || SearchingFemale)
        {
            return;
        }

        Strawberry? nearest = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < strawberries.Count; i++)
        {
            Strawberry strawberry = strawberries[i];
            if (!strawberry.IsActive || strawberry.BeingEaten || strawberry.IsConsumed)
            {
                continue;
            }

            float distance = Position.DistanceTo(strawberry.Position);
            if (distance <= ActionFieldRadius && distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = strawberry;
            }
        }

        if (nearest != null)
        {
            targetStrawberry = nearest;
            State = RabbitState.SeekingFood;
            AngleDegrees = GetAngleTo(nearest.Position);
        }
    }

    public override void Update(float deltaTime)
    {
        if (!Alive || deltaTime <= 0f)
        {
            return;
        }

        Hunger += deltaTime;
        if (Hunger >= MaxHungerSeconds)
        {
            Kill();
            return;
        }

        switch (State)
        {
            case RabbitState.Wandering:
                UpdateWandering(deltaTime);
                break;

            case RabbitState.Resting:
                UpdateResting(deltaTime);
                break;

            case RabbitState.SeekingFood:
                UpdateSeekingFood(deltaTime);
                break;

            case RabbitState.Eating:
                UpdateEating(deltaTime);
                break;

            case RabbitState.WaitingForMate:
                UpdateWaitingForMate(deltaTime);
                break;

            case RabbitState.SeekingMate:
                UpdateSeekingMate(deltaTime);
                break;

            case RabbitState.Mating:
                UpdateMating(deltaTime);
                break;

            case RabbitState.Pregnant:
                UpdatePregnant(deltaTime);
                break;
        }
    }

    public bool ConsumeJustStartedMating()
    {
        if (!justStartedMating)
        {
            return false;
        }

        justStartedMating = false;
        return true;
    }

    public void FinishGivingBirth()
    {
        ReadyToGiveBirth = false;
        if (Alive)
        {
            EnterResting(AfterBirthRestSeconds);
        }
    }

    public override void Kill()
    {
        if (!Alive)
        {
            return;
        }

        if (State == RabbitState.Eating && targetStrawberry != null)
        {
            targetStrawberry.CancelEating();
        }

        targetStrawberry = null;
        targetMate = null;

        Rabbit? partner = matePartner;
        matePartner = null;
        Mating = false;

        base.Kill();

        if (partner != null && partner.Alive)
        {
            partner.OnPartnerDied();
        }
    }

    public void PickRandomWander()
    {
        targetStrawberry = null;
        targetMate = null;
        State = RabbitState.Wandering;
        AngleDegrees = (float)random.NextDouble() * 360f;
        remainingWanderDistance = MinWanderDistance
            + (float)random.NextDouble() * (MaxWanderDistance - MinWanderDistance);
    }

    private void UpdateWandering(float deltaTime)
    {
        float step = Speed * deltaTime;
        if (step > remainingWanderDistance)
        {
            step = remainingWanderDistance;
        }

        MoveForward(step);
        remainingWanderDistance -= step;

        bool bounced = HandleWallBounce();
        if (!bounced && remainingWanderDistance <= 0.01f)
        {
            EnterResting(MoveRestSeconds);
        }
    }

    private void EnterResting(float durationSeconds)
    {
        targetStrawberry = null;
        targetMate = null;
        State = RabbitState.Resting;
        stateTimer = durationSeconds;
    }

    private void UpdateResting(float deltaTime)
    {
        stateTimer -= deltaTime;
        if (stateTimer <= 0f)
        {
            PickRandomWander();
        }
    }

    private void UpdateSeekingFood(float deltaTime)
    {
        if (targetStrawberry == null
            || !targetStrawberry.IsActive
            || targetStrawberry.BeingEaten
            || targetStrawberry.IsConsumed)
        {
            PickRandomWander();
            return;
        }

        float distanceToTarget = Position.DistanceTo(targetStrawberry.Position);
        float reachDistance = Radius + targetStrawberry.Radius;

        if (distanceToTarget > reachDistance)
        {
            AngleDegrees = GetAngleTo(targetStrawberry.Position);
            float step = MathF.Min(Speed * deltaTime, distanceToTarget - reachDistance * 0.5f);
            MoveForward(step);
            Position = bounds.Clamp(Position);
            distanceToTarget = Position.DistanceTo(targetStrawberry.Position);
        }

        if (distanceToTarget <= reachDistance)
        {
            if (targetStrawberry.TryStartEating())
            {
                State = RabbitState.Eating;
            }
            else
            {
                PickRandomWander();
            }
        }
    }

    private void UpdateEating(float deltaTime)
    {
        if (targetStrawberry == null || targetStrawberry.IsConsumed)
        {
            PickRandomWander();
            return;
        }

        bool finished = targetStrawberry.AdvanceEating(deltaTime);
        if (finished)
        {
            targetStrawberry = null;
            CompleteEating();
        }
    }

    private void CompleteEating()
    {
        Hunger = 0f;

        if (FoodEaten < MaxFoodEaten)
        {
            FoodEaten++;
        }

        if (Stage == 1 && FoodEaten >= 1)
        {
            Stage = 2;
            Radius = Stage2Radius;
        }
        else if (Stage == 2 && FoodEaten >= 2)
        {
            Stage = 3;
            Radius = Stage3Radius;
        }

        if (Stage == 3 && FoodEaten >= MaxFoodEaten)
        {
            SexReady = true;
            if (Sex == RabbitSex.Female)
            {
                EnterWaitingForMate();
                return;
            }
        }

        EnterResting(AfterEatRestSeconds);
    }

    private void EnterWaitingForMate()
    {
        targetStrawberry = null;
        targetMate = null;
        State = RabbitState.WaitingForMate;
        stateTimer = FemaleWaitSeconds;
    }

    private void UpdateWaitingForMate(float deltaTime)
    {
        stateTimer -= deltaTime;
        if (stateTimer <= 0f)
        {
            SexReady = false;
            FoodEaten = Math.Max(0, FoodEaten - 2);
            PickRandomWander();
        }
    }

    private void UpdateSeekingMate(float deltaTime)
    {
        if (targetMate == null || !targetMate.IsEligibleForMating())
        {
            PickRandomWander();
            return;
        }

        float distanceToMate = Position.DistanceTo(targetMate.Position);
        float reachDistance = Radius + targetMate.Radius;

        if (distanceToMate > reachDistance)
        {
            AngleDegrees = GetAngleTo(targetMate.Position);
            float step = MathF.Min(Speed * deltaTime, distanceToMate - reachDistance * 0.5f);
            MoveForward(step);
            Position = bounds.Clamp(Position);
            distanceToMate = Position.DistanceTo(targetMate.Position);
        }

        if (distanceToMate <= reachDistance)
        {
            // Concurrency re-check right before starting mating
            if (targetMate.IsEligibleForMating())
            {
                Rabbit female = targetMate;
                BeginMatingWith(female);
                female.BeginMatingWith(this);
                justStartedMating = true;
            }
            else
            {
                PickRandomWander();
            }
        }
    }

    private void BeginMatingWith(Rabbit partner)
    {
        targetStrawberry = null;
        targetMate = null;
        matePartner = partner;
        Mating = true;
        State = RabbitState.Mating;
        stateTimer = MatingDurationSeconds;
        AngleDegrees = GetAngleTo(partner.Position);
    }

    private void UpdateMating(float deltaTime)
    {
        stateTimer -= deltaTime;
        if (stateTimer > 0f)
        {
            return;
        }

        Mating = false;
        SexReady = false;
        matePartner = null;

        if (Sex == RabbitSex.Male)
        {
            FoodEaten = Math.Max(0, FoodEaten - 1);
            EnterResting(AfterMatingRestSeconds);
        }
        else
        {
            FoodEaten = Math.Max(0, FoodEaten - 2);
            State = RabbitState.Pregnant;
            stateTimer = PregnancyDurationSeconds;
        }
    }

    private void UpdatePregnant(float deltaTime)
    {
        stateTimer -= deltaTime;
        if (stateTimer <= 0f)
        {
            ReadyToGiveBirth = true;
        }
    }

    private void OnPartnerDied()
    {
        matePartner = null;
        Mating = false;
        if (Sex == RabbitSex.Female && SexReady)
        {
            EnterWaitingForMate();
        }
        else
        {
            PickRandomWander();
        }
    }

    private bool HandleWallBounce()
    {
        bool hitLeft = Position.X <= bounds.MinX;
        bool hitRight = Position.X >= bounds.MaxX;
        bool hitTop = Position.Y <= bounds.MinY;
        bool hitBottom = Position.Y >= bounds.MaxY;

        if (!hitLeft && !hitRight && !hitTop && !hitBottom)
        {
            return false;
        }

        Position = bounds.Clamp(Position);

        if (hitTop && hitLeft)
        {
            AngleDegrees = 90f + (float)random.NextDouble() * 90f;
        }
        else if (hitTop && hitRight)
        {
            AngleDegrees = 180f + (float)random.NextDouble() * 90f;
        }
        else if (hitBottom && hitRight)
        {
            AngleDegrees = 270f + (float)random.NextDouble() * 90f;
        }
        else if (hitBottom && hitLeft)
        {
            AngleDegrees = (float)random.NextDouble() * 90f;
        }
        else if (hitTop)
        {
            AngleDegrees = 90f + (float)random.NextDouble() * 180f;
        }
        else if (hitRight)
        {
            AngleDegrees = 180f + (float)random.NextDouble() * 180f;
        }
        else if (hitBottom)
        {
            AngleDegrees = NormalizeAngle(270f + (float)random.NextDouble() * 180f);
        }
        else
        {
            AngleDegrees = (float)random.NextDouble() * 180f;
        }

        remainingWanderDistance = MinWanderDistance
            + (float)random.NextDouble() * (MaxWanderDistance - MinWanderDistance);

        return true;
    }
}
