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

        MeadowBounds bounds = new MeadowBounds(WindowWidth, WindowHeight, MeadowBounds.DefaultMargin);
        Meadow meadow = new Meadow(bounds);

        using AssetManager assets = new AssetManager();
        using AudioManager audio = new AudioManager(meadow);

        MeadowRenderer meadowRenderer = new MeadowRenderer(meadow, assets);
        GameHud hud = new GameHud(meadow, assets, audio, WindowWidth, WindowHeight);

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

            if (!hud.IsStopConfirmOpen
                && Raylib.IsKeyPressed(KeyboardKey.Space)
                && (meadow.State == GameState.Running || meadow.State == GameState.Paused))
            {
                audio.PlayButtonClick();
                meadow.TogglePause();
            }

            hud.HandleInput(deltaTime);
            meadow.Update(deltaTime);
            audio.Update(deltaTime);

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.DarkGreen);

            for (int i = 0; i < renderLayers.Count; i++)
            {
                renderLayers[i].Draw();
            }

            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();
    }
}
