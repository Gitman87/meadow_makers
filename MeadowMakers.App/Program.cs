using MeadowMakers.Core;
using Raylib_cs;

namespace MeadowMakers.App;

internal class Program
{
    private const int WindowWidth = 960;
    private const int WindowHeight = 720;
    private const string WindowTitle = "Meadow Makers";

    private static void Main()
    {
        Raylib.InitWindow(WindowWidth, WindowHeight, WindowTitle);
        Raylib.SetTargetFPS(60);

        string backgroundPath = Path.Combine(
            AppContext.BaseDirectory,
            "assets",
            "meadow_maker_bckg_960x720.png"
        );

        Texture2D background = Raylib.LoadTexture(backgroundPath);

        MeadowBounds bounds = new MeadowBounds(WindowWidth, WindowHeight, MeadowBounds.DefaultMargin);
        Meadow meadow = new Meadow(bounds);
        MeadowRenderer meadowRenderer = new MeadowRenderer(meadow, background);
        GameHud hud = new GameHud(meadow, WindowWidth, WindowHeight);

        // Polymorphic render order: meadow objects underneath, UI always on top
        List<IRenderable> renderLayers = new List<IRenderable>
        {
            meadowRenderer,
            hud
        };

        while (!Raylib.WindowShouldClose())
        {
            float deltaTime = MathF.Min(Raylib.GetFrameTime(), 0.1f);

            if (Raylib.IsKeyPressed(KeyboardKey.F1))
            {
                meadowRenderer.ShowActionFields = !meadowRenderer.ShowActionFields;
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                meadow.TogglePause();
            }

            hud.HandleInput(deltaTime);
            meadow.Update(deltaTime);

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.DarkGreen);

            for (int i = 0; i < renderLayers.Count; i++)
            {
                renderLayers[i].Draw();
            }

            Raylib.EndDrawing();
        }

        if (background.Id != 0)
        {
            Raylib.UnloadTexture(background);
        }

        Raylib.CloseWindow();
    }
}
