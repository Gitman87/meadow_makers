namespace MeadowMakers.Core;

public class Meadow : IUpdatable
{
    public const int MinInitialStrawberries = 30;
    public const int MaxInitialStrawberries = 90;
    public const int MaxStrawberries = 400;
    public const int MaxRabbits = 200;
    public const float PassiveStrawberrySpawnInterval = 1f;
    public const int MinLitterSize = 1;
    public const int MaxLitterSize = 6;

    private static readonly float[] SpeedSteps = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f, 2.0f };

    private readonly Random random;
    private readonly List<Animal> animals = new List<Animal>();
    private readonly List<Strawberry> strawberries = new List<Strawberry>();

    private float strawberrySpawnTimer;
    private int speedStepIndex;

    public MeadowBounds Bounds { get; }
    public GameState State { get; private set; }
    public float TimeScale => SpeedSteps[speedStepIndex];
    public IReadOnlyList<Animal> Animals => animals;
    public IReadOnlyList<Strawberry> Strawberries => strawberries;

    public event Action? MatingStarted;
    public event Action? RabbitBorn;
    public event Action? RabbitDied;
    public event Action? GameOverReached;

    public int RabbitCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i] is Rabbit && animals[i].Alive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public int MaleRabbitCount => CountAliveRabbitsBySex(RabbitSex.Male);
    public int FemaleRabbitCount => CountAliveRabbitsBySex(RabbitSex.Female);

    public Meadow(MeadowBounds? bounds = null, Random? random = null)
    {
        Bounds = bounds ?? new MeadowBounds();
        this.random = random ?? new Random();
        State = GameState.NotStarted;
        speedStepIndex = 0;
    }

    public void StartGame()
    {
        animals.Clear();
        strawberries.Clear();
        strawberrySpawnTimer = 0f;
        speedStepIndex = 0;

        int initialStrawberries = random.Next(MinInitialStrawberries, MaxInitialStrawberries + 1);
        for (int i = 0; i < initialStrawberries; i++)
        {
            SpawnStrawberryAt(Bounds.GetRandomPosition(random));
        }

        AddAnimal(new Rabbit(
            Bounds.GetRandomPosition(random),
            RabbitSex.Male,
            Bounds,
            random,
            initialStage: 3,
            initialFoodEaten: 2));

        AddAnimal(new Rabbit(
            Bounds.GetRandomPosition(random),
            RabbitSex.Female,
            Bounds,
            random,
            initialStage: 3,
            initialFoodEaten: 2));

        State = GameState.Running;
    }

    public void StartEmpty()
    {
        strawberrySpawnTimer = 0f;
        speedStepIndex = 0;
        State = GameState.Running;
    }

    public void StopGame()
    {
        animals.Clear();
        strawberries.Clear();
        strawberrySpawnTimer = 0f;
        speedStepIndex = 0;
        State = GameState.NotStarted;
    }

    public void TogglePause()
    {
        if (State == GameState.Running)
        {
            State = GameState.Paused;
        }
        else if (State == GameState.Paused)
        {
            State = GameState.Running;
        }
    }

    public void CycleTimeScale()
    {
        speedStepIndex = (speedStepIndex + 1) % SpeedSteps.Length;
    }

    public bool SpawnManualStrawberry()
    {
        if (State != GameState.Running)
        {
            return false;
        }

        return SpawnStrawberryAt(Bounds.GetRandomPosition(random));
    }

    public bool SpawnStrawberryAt(Position position)
    {
        if (strawberries.Count >= MaxStrawberries)
        {
            return false;
        }

        strawberries.Add(new Strawberry(Bounds.Clamp(position)));
        return true;
    }

    public void AddAnimal(Animal animal)
    {
        if (animal == null)
        {
            throw new ArgumentNullException(nameof(animal));
        }

        if (animal is Rabbit && RabbitCount >= MaxRabbits)
        {
            return;
        }

        animals.Add(animal);
    }

    public Rabbit? FindRabbitAt(Position point)
    {
        for (int i = animals.Count - 1; i >= 0; i--)
        {
            if (animals[i] is Rabbit rabbit && rabbit.Alive)
            {
                if (rabbit.Position.DistanceTo(point) <= rabbit.Radius)
                {
                    return rabbit;
                }
            }
        }

        return null;
    }

    public void Update(float deltaTime)
    {
        if (State != GameState.Running || deltaTime <= 0f)
        {
            return;
        }

        float scaledDelta = deltaTime * TimeScale;

        UpdatePassiveStrawberrySpawning(scaledDelta);
        RunRabbitSensing();
        UpdateAnimals(scaledDelta);
        HandleBirths();
        RemoveConsumedStrawberries();
        RemoveDeadAnimals();

        if (RabbitCount == 0)
        {
            State = GameState.GameOver;
            GameOverReached?.Invoke();
        }
    }

    private void UpdatePassiveStrawberrySpawning(float deltaTime)
    {
        strawberrySpawnTimer += deltaTime;
        while (strawberrySpawnTimer >= PassiveStrawberrySpawnInterval)
        {
            strawberrySpawnTimer -= PassiveStrawberrySpawnInterval;
            SpawnStrawberryAt(Bounds.GetRandomPosition(random));
        }
    }

    private void RunRabbitSensing()
    {
        List<Rabbit> rabbits = GetAliveRabbits();

        for (int i = 0; i < rabbits.Count; i++)
        {
            Rabbit rabbit = rabbits[i];
            rabbit.ScanForMate(rabbits);
            rabbit.ScanForFood(strawberries);
        }
    }

    private void UpdateAnimals(float deltaTime)
    {
        for (int i = 0; i < animals.Count; i++)
        {
            animals[i].Update(deltaTime);

            if (animals[i] is Rabbit rabbit && rabbit.ConsumeJustStartedMating())
            {
                MatingStarted?.Invoke();
            }
        }
    }

    private void HandleBirths()
    {
        List<Rabbit> newRabbits = new List<Rabbit>();
        int currentCount = RabbitCount;

        for (int i = 0; i < animals.Count; i++)
        {
            if (animals[i] is Rabbit mother && mother.Alive && mother.ReadyToGiveBirth)
            {
                int remainingCapacity = MaxRabbits - (currentCount + newRabbits.Count);
                if (remainingCapacity > 0)
                {
                    int desiredLitter = random.Next(MinLitterSize, MaxLitterSize + 1);
                    int actualLitter = Math.Min(desiredLitter, remainingCapacity);
                    SpawnLitter(mother.Position, actualLitter, newRabbits);
                }

                mother.FinishGivingBirth();
            }
        }

        for (int i = 0; i < newRabbits.Count; i++)
        {
            animals.Add(newRabbits[i]);
        }

        if (newRabbits.Count > 0)
        {
            RabbitBorn?.Invoke();
        }
    }

    private void SpawnLitter(Position motherPosition, int count, List<Rabbit> output)
    {
        int males = count / 2;
        int females = count / 2;

        if (count % 2 == 1)
        {
            if (random.Next(2) == 0)
            {
                males++;
            }
            else
            {
                females++;
            }
        }

        for (int i = 0; i < males; i++)
        {
            output.Add(new Rabbit(motherPosition, RabbitSex.Male, Bounds, random, initialStage: 1, initialFoodEaten: 0));
        }

        for (int i = 0; i < females; i++)
        {
            output.Add(new Rabbit(motherPosition, RabbitSex.Female, Bounds, random, initialStage: 1, initialFoodEaten: 0));
        }
    }

    private void RemoveConsumedStrawberries()
    {
        for (int i = strawberries.Count - 1; i >= 0; i--)
        {
            if (strawberries[i].IsConsumed || !strawberries[i].IsActive)
            {
                strawberries.RemoveAt(i);
            }
        }
    }

    private void RemoveDeadAnimals()
    {
        for (int i = animals.Count - 1; i >= 0; i--)
        {
            if (!animals[i].Alive || !animals[i].IsActive)
            {
                bool wasRabbit = animals[i] is Rabbit;
                animals.RemoveAt(i);
                if (wasRabbit)
                {
                    RabbitDied?.Invoke();
                }
            }
        }
    }

    private List<Rabbit> GetAliveRabbits()
    {
        List<Rabbit> rabbits = new List<Rabbit>();
        for (int i = 0; i < animals.Count; i++)
        {
            if (animals[i] is Rabbit rabbit && rabbit.Alive)
            {
                rabbits.Add(rabbit);
            }
        }

        return rabbits;
    }

    private int CountAliveRabbitsBySex(RabbitSex sex)
    {
        int count = 0;
        for (int i = 0; i < animals.Count; i++)
        {
            if (animals[i] is Rabbit rabbit && rabbit.Alive && rabbit.Sex == sex)
            {
                count++;
            }
        }

        return count;
    }
}
