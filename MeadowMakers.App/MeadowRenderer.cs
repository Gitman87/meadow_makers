using System.Numerics;
using MeadowMakers.Core;
using Raylib_cs;

namespace MeadowMakers.App;

public class MeadowRenderer : IRenderable
{
    private readonly Meadow meadow;
    private readonly Texture2D background;

    public bool ShowActionFields { get; set; }

    public MeadowRenderer(Meadow meadow, Texture2D background)
    {
        this.meadow = meadow;
        this.background = background;
        ShowActionFields = false;
    }

    public void Draw()
    {
        if (background.Id != 0)
        {
            Raylib.DrawTexture(background, 0, 0, Color.White);
        }

        if (meadow.State == GameState.NotStarted)
        {
            return;
        }

        DrawStrawberries();
        DrawAnimals();
    }

    private void DrawStrawberries()
    {
        IReadOnlyList<Strawberry> strawberries = meadow.Strawberries;
        for (int i = 0; i < strawberries.Count; i++)
        {
            Strawberry strawberry = strawberries[i];
            if (!strawberry.IsActive || strawberry.IsConsumed)
            {
                continue;
            }

            float x = strawberry.Position.X;
            float y = strawberry.Position.Y;
            float r = strawberry.Radius;

            if (strawberry.BeingEaten)
            {
                float progress = strawberry.EatProgress / Strawberry.EatDurationSeconds;
                float ringRadius = r + 4f - progress * 3f;
                Raylib.DrawCircleLines((int)x, (int)y, ringRadius, Color.Gold);
            }

            Color berryColor = strawberry.BeingEaten
                ? new Color(210, 60, 75, 220)
                : new Color(225, 35, 55, 255);

            Raylib.DrawCircle((int)x, (int)y, r, berryColor);
            Raylib.DrawCircleLines((int)x, (int)y, r, new Color(130, 15, 25, 255));

            Vector2 leafTop = new Vector2(x, y - r - 3f);
            Vector2 leafLeft = new Vector2(x - 4f, y - r + 2f);
            Vector2 leafRight = new Vector2(x + 4f, y - r + 2f);
            Raylib.DrawTriangle(leafTop, leafLeft, leafRight, new Color(45, 160, 55, 255));
        }
    }

    private void DrawAnimals()
    {
        IReadOnlyList<Animal> animals = meadow.Animals;
        for (int i = 0; i < animals.Count; i++)
        {
            Animal animal = animals[i];
            if (!animal.Alive)
            {
                continue;
            }

            if (ShowActionFields)
            {
                Raylib.DrawCircleLines(
                    (int)animal.Position.X,
                    (int)animal.Position.Y,
                    animal.ActionFieldRadius,
                    new Color(255, 255, 255, 110));
            }

            if (animal is Rabbit rabbit)
            {
                DrawRabbit(rabbit);
            }
        }
    }

    private static void DrawRabbit(Rabbit rabbit)
    {
        float x = rabbit.Position.X;
        float y = rabbit.Position.Y;
        float r = rabbit.Radius;

        float radians = rabbit.AngleDegrees * (MathF.PI / 180f);
        float fx = MathF.Sin(radians);
        float fy = -MathF.Cos(radians);
        float rx = MathF.Cos(radians);
        float ry = MathF.Sin(radians);

        Color bodyColor = rabbit.Sex == RabbitSex.Male
            ? new Color(205, 226, 248, 255)
            : new Color(252, 220, 232, 255);

        Color outlineColor = rabbit.Sex == RabbitSex.Male
            ? new Color(50, 95, 150, 255)
            : new Color(165, 65, 105, 255);

        DrawRabbitStateRing(rabbit, x, y, r);

        // Two ears positioned behind the center to reinforce orientation
        Vector2 leftEar = new Vector2(x - fx * (r * 0.45f) - rx * (r * 0.45f), y - fy * (r * 0.45f) - ry * (r * 0.45f));
        Vector2 rightEar = new Vector2(x - fx * (r * 0.45f) + rx * (r * 0.45f), y - fy * (r * 0.45f) + ry * (r * 0.45f));
        float earRadius = r * 0.34f;
        Raylib.DrawCircleV(leftEar, earRadius, bodyColor);
        Raylib.DrawCircleLines((int)leftEar.X, (int)leftEar.Y, earRadius, outlineColor);
        Raylib.DrawCircleV(rightEar, earRadius, bodyColor);
        Raylib.DrawCircleLines((int)rightEar.X, (int)rightEar.Y, earRadius, outlineColor);

        if (rabbit.State == RabbitState.WaitingForMate)
        {
            // Flattened oval posture for waiting female
            Raylib.DrawEllipse((int)x, (int)y, r * 1.15f, r * 0.8f, bodyColor);
            Raylib.DrawEllipseLines((int)x, (int)y, r * 1.15f, r * 0.8f, outlineColor);
        }
        else
        {
            Raylib.DrawCircle((int)x, (int)y, r, bodyColor);
            Raylib.DrawCircleLines((int)x, (int)y, r, outlineColor);
        }

        // Directional pointer triangle showing exact facing direction
        Vector2 noseTip = new Vector2(x + fx * (r * 1.45f), y + fy * (r * 1.45f));
        Vector2 baseLeft = new Vector2(x + fx * (r * 0.55f) - rx * (r * 0.45f), y + fy * (r * 0.55f) - ry * (r * 0.45f));
        Vector2 baseRight = new Vector2(x + fx * (r * 0.55f) + rx * (r * 0.45f), y + fy * (r * 0.55f) + ry * (r * 0.45f));

        Raylib.DrawTriangle(noseTip, baseLeft, baseRight, outlineColor);
        Raylib.DrawCircleV(noseTip, MathF.Max(2f, r * 0.16f), Color.Black);
    }

    private static void DrawRabbitStateRing(Rabbit rabbit, float x, float y, float r)
    {
        if (rabbit.State == RabbitState.WaitingForMate)
        {
            Raylib.DrawCircleLines((int)x, (int)y, r + 5f, new Color(255, 90, 175, 255));
        }
        else if (rabbit.Mating)
        {
            Raylib.DrawCircleLines((int)x, (int)y, r + 5f, Color.Gold);
            Raylib.DrawCircleLines((int)x, (int)y, r + 7f, new Color(255, 105, 180, 220));
        }
        else if (rabbit.State == RabbitState.Pregnant)
        {
            Raylib.DrawCircleLines((int)x, (int)y, r + 5f, new Color(255, 180, 60, 255));
        }
        else if (rabbit.State == RabbitState.Eating)
        {
            Raylib.DrawCircleLines((int)x, (int)y, r + 3f, new Color(220, 50, 65, 220));
        }
        else if (rabbit.SearchingFemale)
        {
            Raylib.DrawCircleLines((int)x, (int)y, r + 4f, new Color(80, 175, 255, 220));
        }
    }
}
