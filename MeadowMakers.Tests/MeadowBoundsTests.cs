using MeadowMakers.Core;

namespace MeadowMakers.Tests;

public class MeadowBoundsTests
{
    [Fact]
    public void Position_DistanceTo_ReturnsExpectedDistance()
    {
        Position a = new Position(0f, 0f);
        Position b = new Position(3f, 4f);

        Assert.Equal(5f, a.DistanceTo(b), precision: 4);
        Assert.Equal(0f, a.DistanceTo(a), precision: 4);
    }

    [Fact]
    public void Position_Move_OffsetsCoordinates()
    {
        Position start = new Position(10f, 20f);
        Position moved = start.Move(5f, -3f);

        Assert.Equal(15f, moved.X);
        Assert.Equal(17f, moved.Y);
    }

    [Fact]
    public void MeadowBounds_DefaultValues_MatchSpecification()
    {
        MeadowBounds bounds = new MeadowBounds();

        Assert.Equal(40f, bounds.MinX);
        Assert.Equal(920f, bounds.MaxX);
        Assert.Equal(40f, bounds.MinY);
        Assert.Equal(680f, bounds.MaxY);
        Assert.Equal(880f, bounds.PlayableWidth);
        Assert.Equal(640f, bounds.PlayableHeight);
    }

    [Theory]
    [InlineData(0f, 720f, 40f)]
    [InlineData(960f, -10f, 40f)]
    [InlineData(960f, 720f, -1f)]
    [InlineData(80f, 720f, 40f)]
    public void MeadowBounds_InvalidDimensions_ThrowsArgumentOutOfRangeException(
        float width,
        float height,
        float margin)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MeadowBounds(width, height, margin));
    }

    [Fact]
    public void MeadowBounds_Contains_ChecksPlayableArea()
    {
        MeadowBounds bounds = new MeadowBounds();

        Assert.True(bounds.Contains(new Position(480f, 360f)));
        Assert.True(bounds.Contains(new Position(40f, 40f)));
        Assert.True(bounds.Contains(new Position(920f, 680f)));

        Assert.False(bounds.Contains(new Position(39f, 360f)));
        Assert.False(bounds.Contains(new Position(921f, 360f)));
        Assert.False(bounds.Contains(new Position(480f, 39f)));
        Assert.False(bounds.Contains(new Position(480f, 681f)));
    }

    [Fact]
    public void MeadowBounds_Clamp_KeepsPositionInsideBounds()
    {
        MeadowBounds bounds = new MeadowBounds();

        Position clampedLow = bounds.Clamp(new Position(0f, 10f));
        Position clampedHigh = bounds.Clamp(new Position(1000f, 900f));

        Assert.Equal(40f, clampedLow.X);
        Assert.Equal(40f, clampedLow.Y);
        Assert.Equal(920f, clampedHigh.X);
        Assert.Equal(680f, clampedHigh.Y);
    }

    [Fact]
    public void MeadowBounds_GetRandomPosition_AlwaysStaysInsideBounds()
    {
        MeadowBounds bounds = new MeadowBounds();
        Random random = new Random(42);

        for (int i = 0; i < 100; i++)
        {
            Position pos = bounds.GetRandomPosition(random);
            Assert.True(bounds.Contains(pos));
        }
    }
}
