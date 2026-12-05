using System.Numerics;
using MeadowMakers.Core;
using Raylib_cs;

namespace MeadowMakers.App;

public class MeadowRenderer : IRenderable
{
    private const float StrawberryDrawHeight = 24f;
    private const float RabbitHeightPerRadius = 3.0f;

    private readonly Meadow meadow;
    private readonly AssetManager assets;

    public bool ShowActionFields { get; set; }

    public MeadowRenderer(Meadow meadow, AssetManager assets)
    {
        this.meadow = meadow;
        this.assets = assets;
        ShowActionFields = false;
    }

    public void Draw()
    {
        if (assets.Background.Id != 0)
        {
            Raylib.DrawTexture(assets.Background, 0, 0, Color.White);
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
        Texture2D berryTex = assets.Strawberry;

        for (int i = 0; i < strawberries.Count; i++)
        {
            Strawberry strawberry = strawberries[i];
            if (!strawberry.IsActive || strawberry.IsConsumed)
            {
                continue;
            }

            float x = strawberry.Position.X;
            float y = strawberry.Position.Y;

            if (strawberry.BeingEaten)
            {
                float progress = strawberry.EatProgress / Strawberry.EatDurationSeconds;
                float ringRadius = strawberry.Radius + 6f - progress * 4f;
                Raylib.DrawCircleLines((int)x, (int)y, ringRadius, Color.Gold);
            }

            if (berryTex.Id != 0)
            {
                float aspect = berryTex.Width / (float)berryTex.Height;
                float height = StrawberryDrawHeight;
                float width = height * aspect;
                Color tint = strawberry.BeingEaten ? new Color(255, 230, 230, 215) : Color.White;
                DrawCenteredSprite(berryTex, x, y, width, height, flipHorizontal: false, tint);
            }
            else
            {
                Raylib.DrawCircle((int)x, (int)y, strawberry.Radius, Color.Red);
            }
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

    private void DrawRabbit(Rabbit rabbit)
    {
        Texture2D sprite = GetRabbitTexture(rabbit);

        if (sprite.Id == 0)
        {
            Raylib.DrawCircle((int)rabbit.Position.X, (int)rabbit.Position.Y, rabbit.Radius, Color.White);
            return;
        }

        float targetHeight = rabbit.Radius * RabbitHeightPerRadius;
        float aspect = sprite.Width / (float)sprite.Height;
        float targetWidth = targetHeight * aspect;

        // Sprites face right by default: 0..180 deg = right, >180 deg = flipped left
        bool faceLeft = rabbit.AngleDegrees > 180f;

        DrawCenteredSprite(
            sprite,
            rabbit.Position.X,
            rabbit.Position.Y,
            targetWidth,
            targetHeight,
            faceLeft,
            Color.White);
    }

    private Texture2D GetRabbitTexture(Rabbit rabbit)
    {
        if (rabbit.Sex == RabbitSex.Male)
        {
            return rabbit.State switch
            {
                RabbitState.Mating => assets.MaleMating,
                RabbitState.Resting => assets.MaleLay,
                RabbitState.Eating => assets.MaleSit,
                _ => assets.MaleMove
            };
        }

        return rabbit.State switch
        {
            RabbitState.Mating => assets.FemaleMating,
            RabbitState.WaitingForMate => assets.FemaleLay,
            RabbitState.Resting => assets.FemaleSit,
            RabbitState.Eating => assets.FemaleSit,
            RabbitState.Pregnant => assets.FemaleSit,
            _ => assets.FemaleMove
        };
    }

    private static void DrawCenteredSprite(
        Texture2D texture,
        float x,
        float y,
        float width,
        float height,
        bool flipHorizontal,
        Color tint)
    {
        Rectangle source = new Rectangle(
            0f,
            0f,
            flipHorizontal ? -texture.Width : texture.Width,
            texture.Height);

        Rectangle dest = new Rectangle(x, y, width, height);
        Vector2 origin = new Vector2(width / 2f, height / 2f);

        Raylib.DrawTexturePro(texture, source, dest, origin, 0f, tint);
    }
}
