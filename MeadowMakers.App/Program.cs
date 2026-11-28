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

        while (!Raylib.WindowShouldClose())
        {
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.DarkGreen);

            if (background.Id != 0)
            {
                Raylib.DrawTexture(background, 0, 0, Color.White);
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
