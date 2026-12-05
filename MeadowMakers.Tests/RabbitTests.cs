using MeadowMakers.Core;

namespace MeadowMakers.Tests;

public class RabbitTests
{
    [Fact]
    public void Rabbit_ActionFieldRadius_IsThreeTimesBodyRadius()
    {
        MeadowBounds bounds = new MeadowBounds();
        Random random = new Random(1);

        Rabbit stage1 = new Rabbit(new Position(300f, 300f), RabbitSex.Male, bounds, random, 1, 0);
        Rabbit stage2 = new Rabbit(new Position(300f, 300f), RabbitSex.Male, bounds, random, 2, 1);
        Rabbit stage3 = new Rabbit(new Position(300f, 300f), RabbitSex.Male, bounds, random, 3, 2);

        Assert.Equal(stage1.Radius * 3f, stage1.ActionFieldRadius);
        Assert.Equal(stage2.Radius * 3f, stage2.ActionFieldRadius);
        Assert.Equal(stage3.Radius * 3f, stage3.ActionFieldRadius);

        Assert.Equal(Rabbit.Stage1Speed, stage1.Speed);
        Assert.Equal(Rabbit.Stage2Speed, stage2.Speed);
        Assert.Equal(Rabbit.Stage3Speed, stage3.Speed);
    }

    [Fact]
    public void Rabbit_StarvesAfterMaxHungerSecondsWithoutFood()
    {
        MeadowBounds bounds = new MeadowBounds();
        Rabbit rabbit = new Rabbit(new Position(400f, 300f), RabbitSex.Male, bounds, new Random(2));

        rabbit.Update(Rabbit.MaxHungerSeconds - 0.5f);
        Assert.True(rabbit.Alive);

        rabbit.Update(0.5f);
        Assert.False(rabbit.Alive);
        Assert.False(rabbit.IsActive);
    }

    [Fact]
    public void Rabbit_GrowsAcrossStagesAndBecomesSexReadyOnThirdStrawberry()
    {
        MeadowBounds bounds = new MeadowBounds();
        Rabbit rabbit = new Rabbit(new Position(400f, 300f), RabbitSex.Male, bounds, new Random(3), 1, 0);

        FeedRabbitOneStrawberry(rabbit);
        Assert.Equal(2, rabbit.Stage);
        Assert.Equal(1, rabbit.FoodEaten);
        Assert.False(rabbit.SexReady);
        Assert.Equal(0f, rabbit.Hunger);
        Assert.Equal(RabbitState.Resting, rabbit.State);

        rabbit.Update(Rabbit.AfterEatRestSeconds);
        Assert.Equal(RabbitState.Wandering, rabbit.State);

        FeedRabbitOneStrawberry(rabbit);
        Assert.Equal(3, rabbit.Stage);
        Assert.Equal(2, rabbit.FoodEaten);
        Assert.False(rabbit.SexReady);

        rabbit.Update(Rabbit.AfterEatRestSeconds);

        FeedRabbitOneStrawberry(rabbit);
        Assert.Equal(3, rabbit.Stage);
        Assert.Equal(3, rabbit.FoodEaten);
        Assert.True(rabbit.SexReady);
        Assert.True(rabbit.SearchingFemale);

        // Once SearchingFemale is true, the male ignores strawberries and only seeks a female
        rabbit.Update(Rabbit.AfterEatRestSeconds);
        Assert.Equal(RabbitState.Wandering, rabbit.State);

        Strawberry nearbyBerry = new Strawberry(rabbit.Position);
        rabbit.ScanForFood(new List<Strawberry> { nearbyBerry });
        Assert.Equal(RabbitState.Wandering, rabbit.State);
        Assert.False(nearbyBerry.BeingEaten);
    }

    [Fact]
    public void Rabbit_RestsForTwoSecondsAfterFinishingWanderMove()
    {
        MeadowBounds bounds = new MeadowBounds();
        Rabbit rabbit = new Rabbit(new Position(400f, 360f), RabbitSex.Male, bounds, new Random(5), 3, 0);
        rabbit.SetDirectionForTesting(90f, 70f);

        // Moves 70 px at 140 px/s -> finishes move in 0.5 s and starts resting
        rabbit.Update(0.5f);
        Assert.Equal(RabbitState.Resting, rabbit.State);
        Position restPosition = rabbit.Position;

        rabbit.Update(1.5f);
        Assert.Equal(RabbitState.Resting, rabbit.State);
        Assert.Equal(restPosition.X, rabbit.Position.X);
        Assert.Equal(restPosition.Y, rabbit.Position.Y);

        rabbit.Update(0.6f);
        Assert.Equal(RabbitState.Wandering, rabbit.State);
    }

    [Fact]
    public void Rabbit_RestsForThreeSecondsAfterEatingStrawberry()
    {
        MeadowBounds bounds = new MeadowBounds();
        Rabbit rabbit = new Rabbit(new Position(400f, 360f), RabbitSex.Male, bounds, new Random(6), 1, 0);

        FeedRabbitOneStrawberry(rabbit);
        Assert.Equal(RabbitState.Resting, rabbit.State);
        Position restPosition = rabbit.Position;

        rabbit.Update(2.5f);
        Assert.Equal(RabbitState.Resting, rabbit.State);
        Assert.Equal(restPosition.X, rabbit.Position.X);
        Assert.Equal(restPosition.Y, rabbit.Position.Y);

        rabbit.Update(0.6f);
        Assert.Equal(RabbitState.Wandering, rabbit.State);
    }

    [Fact]
    public void FemaleRabbit_WaitsTenSecondsThenDropsFoodEatenFromThreeToOne()
    {
        MeadowBounds bounds = new MeadowBounds();
        Rabbit female = new Rabbit(new Position(400f, 300f), RabbitSex.Female, bounds, new Random(4), 3, 2);

        FeedRabbitOneStrawberry(female);
        Assert.True(female.SexReady);
        Assert.Equal(RabbitState.WaitingForMate, female.State);
        Position waitPosition = female.Position;

        female.Update(5f);
        Assert.Equal(RabbitState.WaitingForMate, female.State);
        Assert.Equal(waitPosition.X, female.Position.X);
        Assert.Equal(waitPosition.Y, female.Position.Y);

        female.Update(5.1f);
        Assert.False(female.SexReady);
        Assert.Equal(1, female.FoodEaten);
        Assert.Equal(3, female.Stage);
        Assert.Equal(RabbitState.Wandering, female.State);
    }

    [Fact]
    public void Rabbit_WallBounce_StaysWithinSpecifiedInwardAngleRanges()
    {
        MeadowBounds bounds = new MeadowBounds();

        // Top edge -> 90 to 270
        for (int seed = 0; seed < 20; seed++)
        {
            Rabbit r = new Rabbit(new Position(400f, bounds.MinY + 1f), RabbitSex.Male, bounds, new Random(seed));
            r.SetDirectionForTesting(0f, 200f);
            r.Update(0.1f);
            Assert.InRange(r.AngleDegrees, 90f, 270f);
        }

        // Right edge -> 180 to 360
        for (int seed = 0; seed < 20; seed++)
        {
            Rabbit r = new Rabbit(new Position(bounds.MaxX - 1f, 300f), RabbitSex.Male, bounds, new Random(seed));
            r.SetDirectionForTesting(90f, 200f);
            r.Update(0.1f);
            Assert.InRange(r.AngleDegrees, 180f, 360f);
        }

        // Bottom edge -> 270 to 360 or 0 to 90
        for (int seed = 0; seed < 20; seed++)
        {
            Rabbit r = new Rabbit(new Position(400f, bounds.MaxY - 1f), RabbitSex.Male, bounds, new Random(seed));
            r.SetDirectionForTesting(180f, 200f);
            r.Update(0.1f);
            bool validBottomBounce = r.AngleDegrees >= 270f || r.AngleDegrees <= 90f;
            Assert.True(validBottomBounce);
        }

        // Left edge -> 0 to 180
        for (int seed = 0; seed < 20; seed++)
        {
            Rabbit r = new Rabbit(new Position(bounds.MinX + 1f, 300f), RabbitSex.Male, bounds, new Random(seed));
            r.SetDirectionForTesting(270f, 200f);
            r.Update(0.1f);
            Assert.InRange(r.AngleDegrees, 0f, 180f);
        }
    }

    private static void FeedRabbitOneStrawberry(Rabbit rabbit)
    {
        Strawberry berry = new Strawberry(rabbit.Position);
        rabbit.ScanForFood(new List<Strawberry> { berry });
        rabbit.Update(0.05f);
        rabbit.Update(2.0f);
    }
}
