using MeadowMakers.Core;

namespace MeadowMakers.Tests;

public class StrawberryTests
{
    [Fact]
    public void TryStartEating_PreventsTwoRabbitsEatingSameStrawberry()
    {
        Strawberry strawberry = new Strawberry(new Position(200f, 200f));

        Assert.True(strawberry.TryStartEating());
        Assert.True(strawberry.BeingEaten);
        Assert.False(strawberry.TryStartEating());
    }

    [Fact]
    public void AdvanceEating_TakesTwoSecondsToConsume()
    {
        Strawberry strawberry = new Strawberry(new Position(200f, 200f));
        strawberry.TryStartEating();

        Assert.False(strawberry.AdvanceEating(1.0f));
        Assert.False(strawberry.IsConsumed);
        Assert.True(strawberry.IsActive);

        Assert.True(strawberry.AdvanceEating(1.0f));
        Assert.True(strawberry.IsConsumed);
        Assert.False(strawberry.BeingEaten);
        Assert.False(strawberry.IsActive);
    }

    [Fact]
    public void CancelEating_ReleasesStrawberryForOtherRabbits()
    {
        Strawberry strawberry = new Strawberry(new Position(200f, 200f));
        strawberry.TryStartEating();
        strawberry.AdvanceEating(0.8f);

        strawberry.CancelEating();

        Assert.False(strawberry.BeingEaten);
        Assert.False(strawberry.IsConsumed);
        Assert.Equal(0f, strawberry.EatProgress);
        Assert.True(strawberry.TryStartEating());
    }
}
