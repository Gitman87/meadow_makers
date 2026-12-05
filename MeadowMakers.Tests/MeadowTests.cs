using MeadowMakers.Core;

namespace MeadowMakers.Tests;

public class MeadowTests
{
    [Fact]
    public void StartGame_SpawnsTwoStageThreeRabbitsAndThirtyToNinetyStrawberries()
    {
        Meadow meadow = new Meadow(new MeadowBounds(), new Random(10));

        meadow.StartGame();

        Assert.Equal(GameState.Running, meadow.State);
        Assert.Equal(2, meadow.RabbitCount);
        Assert.Equal(1, meadow.MaleRabbitCount);
        Assert.Equal(1, meadow.FemaleRabbitCount);
        Assert.InRange(meadow.Strawberries.Count, 30, 90);

        int males = 0;
        int females = 0;
        for (int i = 0; i < meadow.Animals.Count; i++)
        {
            Rabbit rabbit = Assert.IsType<Rabbit>(meadow.Animals[i]);
            Assert.Equal(3, rabbit.Stage);
            Assert.Equal(2, rabbit.FoodEaten);
            Assert.True(meadow.Bounds.Contains(rabbit.Position));

            if (rabbit.Sex == RabbitSex.Male)
            {
                males++;
            }
            else
            {
                females++;
            }
        }

        Assert.Equal(1, males);
        Assert.Equal(1, females);
    }

    [Fact]
    public void Strawberries_SpawnPassivelyEverySecondAndRespectCapOfFourHundred()
    {
        Meadow meadow = new Meadow(new MeadowBounds(), new Random(11));
        meadow.StartEmpty();
        meadow.AddAnimal(new Rabbit(new Position(480f, 360f), RabbitSex.Male, meadow.Bounds, new Random(12), 3, 2));

        meadow.Update(3.2f);
        Assert.Equal(3, meadow.Strawberries.Count);

        for (int i = 0; i < 500; i++)
        {
            meadow.SpawnManualStrawberry();
        }

        Assert.Equal(Meadow.MaxStrawberries, meadow.Strawberries.Count);
    }

    [Fact]
    public void CycleTimeScale_FollowsExactSpecificationSteps()
    {
        Meadow meadow = new Meadow();
        float[] expected = { 1.0f, 1.2f, 1.4f, 1.6f, 1.8f, 2.0f, 1.0f };

        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], meadow.TimeScale, precision: 2);
            meadow.CycleTimeScale();
        }
    }

    [Fact]
    public void GameOver_TriggersWhenAllRabbitsDie()
    {
        Meadow meadow = new Meadow(new MeadowBounds(), new Random(13));
        meadow.StartEmpty();

        Rabbit rabbit = new Rabbit(new Position(480f, 360f), RabbitSex.Male, meadow.Bounds, new Random(14), 3, 2);
        meadow.AddAnimal(rabbit);

        rabbit.Kill();
        meadow.Update(0.1f);

        Assert.Equal(0, meadow.RabbitCount);
        Assert.Equal(GameState.GameOver, meadow.State);
    }

    [Fact]
    public void Reproduction_MatingAndBirthProducesOneToSixEvenlySplitNewborns()
    {
        MeadowBounds bounds = new MeadowBounds();
        Random random = new Random(20);
        Meadow meadow = new Meadow(bounds, random);
        meadow.StartEmpty();

        Rabbit female = new Rabbit(new Position(400f, 360f), RabbitSex.Female, bounds, random, 3, 3);
        Rabbit male = new Rabbit(new Position(425f, 360f), RabbitSex.Male, bounds, random, 3, 3);
        meadow.AddAnimal(female);
        meadow.AddAnimal(male);

        // Male detects and reaches female -> both enter Mating
        meadow.Update(0.1f);
        Assert.True(male.Mating);
        Assert.True(female.Mating);

        // Mating lasts 3 seconds
        for (int i = 0; i < 31; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.False(male.Mating);
        Assert.False(male.SexReady);
        Assert.Equal(2, male.FoodEaten);
        Assert.Equal(RabbitState.Resting, male.State);

        Assert.False(female.Mating);
        Assert.False(female.SexReady);
        Assert.Equal(1, female.FoodEaten);
        Assert.Equal(RabbitState.Pregnant, female.State);

        // Male rests for 2 seconds after mating before resuming wandering
        Position maleRestPos = male.Position;
        for (int i = 0; i < 15; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.Equal(RabbitState.Resting, male.State);
        Assert.Equal(maleRestPos.X, male.Position.X);
        Assert.Equal(maleRestPos.Y, male.Position.Y);

        // Female finishes remaining pregnancy time and gives birth, then rests 3 seconds
        for (int i = 0; i < 16; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.Equal(RabbitState.Resting, female.State);
        Position femaleRestPos = female.Position;

        for (int i = 0; i < 25; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.Equal(RabbitState.Resting, female.State);
        Assert.Equal(femaleRestPos.X, female.Position.X);
        Assert.Equal(femaleRestPos.Y, female.Position.Y);

        for (int i = 0; i < 6; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.Equal(RabbitState.Wandering, female.State);

        int newborns = meadow.RabbitCount - 2;
        Assert.InRange(newborns, 1, 6);

        int newbornMales = 0;
        int newbornFemales = 0;
        for (int i = 0; i < meadow.Animals.Count; i++)
        {
            Rabbit r = Assert.IsType<Rabbit>(meadow.Animals[i]);
            if (r != male && r != female)
            {
                Assert.Equal(1, r.Stage);
                Assert.Equal(0, r.FoodEaten);
                if (r.Sex == RabbitSex.Male)
                {
                    newbornMales++;
                }
                else
                {
                    newbornFemales++;
                }
            }
        }

        Assert.True(Math.Abs(newbornMales - newbornFemales) <= 1);
    }

    [Fact]
    public void Reproduction_TwoCompetingMalesOnlyOneMatesWithFemale()
    {
        MeadowBounds bounds = new MeadowBounds();
        Random random = new Random(25);
        Meadow meadow = new Meadow(bounds, random);
        meadow.StartEmpty();

        Rabbit female = new Rabbit(new Position(400f, 360f), RabbitSex.Female, bounds, random, 3, 3);
        Rabbit male1 = new Rabbit(new Position(410f, 360f), RabbitSex.Male, bounds, random, 3, 3);
        Rabbit male2 = new Rabbit(new Position(390f, 360f), RabbitSex.Male, bounds, random, 3, 3);

        meadow.AddAnimal(female);
        meadow.AddAnimal(male1);
        meadow.AddAnimal(male2);

        meadow.Update(0.1f);

        Assert.True(female.Mating);
        int matingMales = (male1.Mating ? 1 : 0) + (male2.Mating ? 1 : 0);
        Assert.Equal(1, matingMales);
    }

    [Fact]
    public void Birth_RespectsGlobalPopulationCapOfTwoHundred()
    {
        MeadowBounds bounds = new MeadowBounds();
        Random random = new Random(30);
        Meadow meadow = new Meadow(bounds, random);
        meadow.StartEmpty();

        Rabbit female = new Rabbit(new Position(400f, 360f), RabbitSex.Female, bounds, random, 3, 3);
        Rabbit male = new Rabbit(new Position(410f, 360f), RabbitSex.Male, bounds, random, 3, 3);
        meadow.AddAnimal(female);
        meadow.AddAnimal(male);

        // Fill up to 199 rabbits so at most 1 newborn can be born
        for (int i = 0; i < 197; i++)
        {
            meadow.AddAnimal(new Rabbit(new Position(100f, 100f), RabbitSex.Male, bounds, random, 3, 2));
        }

        Assert.Equal(199, meadow.RabbitCount);

        for (int i = 0; i < 70; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.Equal(Meadow.MaxRabbits, meadow.RabbitCount);
    }

    [Fact]
    public void MeadowEvents_FireForMatingBirthDeathAndGameOver()
    {
        MeadowBounds bounds = new MeadowBounds();
        Random random = new Random(40);
        Meadow meadow = new Meadow(bounds, random);
        meadow.StartEmpty();

        int matingEvents = 0;
        int birthEvents = 0;
        int deathEvents = 0;
        int gameOverEvents = 0;

        meadow.MatingStarted += () => matingEvents++;
        meadow.RabbitBorn += () => birthEvents++;
        meadow.RabbitDied += () => deathEvents++;
        meadow.GameOverReached += () => gameOverEvents++;

        Rabbit female = new Rabbit(new Position(400f, 360f), RabbitSex.Female, bounds, random, 3, 3);
        Rabbit male = new Rabbit(new Position(410f, 360f), RabbitSex.Male, bounds, random, 3, 3);
        meadow.AddAnimal(female);
        meadow.AddAnimal(male);

        meadow.Update(0.1f);
        Assert.Equal(1, matingEvents);

        for (int i = 0; i < 65; i++)
        {
            meadow.Update(0.1f);
        }

        Assert.Equal(1, birthEvents);

        int totalBeforeKill = meadow.RabbitCount;
        for (int i = 0; i < meadow.Animals.Count; i++)
        {
            meadow.Animals[i].Kill();
        }

        meadow.Update(0.1f);
        Assert.Equal(totalBeforeKill, deathEvents);
        Assert.Equal(1, gameOverEvents);
    }

    [Fact]
    public void StopGame_ClearsMeadowAndReturnsToNotStarted()
    {
        Meadow meadow = new Meadow(new MeadowBounds(), new Random(50));
        meadow.StartGame();
        meadow.CycleTimeScale();

        meadow.StopGame();

        Assert.Equal(GameState.NotStarted, meadow.State);
        Assert.Equal(0, meadow.RabbitCount);
        Assert.Empty(meadow.Animals);
        Assert.Empty(meadow.Strawberries);
        Assert.Equal(1.0f, meadow.TimeScale, precision: 2);
    }
}
