using System.Numerics;
using MeadowMakers.Core;
using Raylib_cs;

namespace MeadowMakers.App;

public class GameHud : IRenderable
{
    private const float StrawberryHoldRateMultiplier = 6f;
    private const float StrawberryHoldInterval = Meadow.PassiveStrawberrySpawnInterval / StrawberryHoldRateMultiplier;
    private const float StrawberryPressVisualDuration = StrawberryHoldInterval * 0.5f;

    private readonly Meadow meadow;
    private readonly int windowWidth;
    private readonly int windowHeight;

    private readonly Rectangle startButtonRect;
    private readonly Rectangle restartButtonRect;
    private readonly Rectangle speedButtonRect;

    private readonly CircleButton musicButton;
    private readonly CircleButton sfxButton;
    private readonly CircleButton pauseButton;
    private readonly CircleButton strawberryButton;
    private readonly CircleButton foxPlaceholderButton;
    private readonly CircleButton shotgunPlaceholderButton;

    private bool isStrawberryButtonHeld;
    private float strawberryHoldTimer;
    private float strawberryPressVisualTimer;

    public bool MusicEnabled { get; private set; }
    public bool SfxEnabled { get; private set; }

    public GameHud(Meadow meadow, int windowWidth, int windowHeight)
    {
        this.meadow = meadow;
        this.windowWidth = windowWidth;
        this.windowHeight = windowHeight;

        MusicEnabled = true;
        SfxEnabled = true;

        startButtonRect = new Rectangle(windowWidth / 2f - 100f, windowHeight / 2f - 28f, 200f, 56f);
        restartButtonRect = new Rectangle(windowWidth / 2f - 110f, windowHeight / 2f + 24f, 220f, 52f);

        // Top-left audio toggles
        musicButton = new CircleButton(34f, 34f, 22f, enabled: true, tooltip: "Toggle Music");
        sfxButton = new CircleButton(86f, 34f, 22f, enabled: true, tooltip: "Toggle SFX");

        // Top-right controls
        pauseButton = new CircleButton(windowWidth - 34f, 34f, 22f, enabled: true, tooltip: "Pause / Resume");
        speedButtonRect = new Rectangle(windowWidth - 134f, 14f, 68f, 40f);

        // Bottom-right strawberry spawner
        strawberryButton = new CircleButton(windowWidth - 44f, windowHeight - 44f, 30f, enabled: true, tooltip: "Spawn Strawberry");

        // Bottom-left reserved placeholders for teammates (Fox and Double-Barreled Shotgun)
        foxPlaceholderButton = new CircleButton(44f, windowHeight - 44f, 30f, enabled: false, tooltip: "Fox (Teammate)");
        shotgunPlaceholderButton = new CircleButton(116f, windowHeight - 44f, 30f, enabled: false, tooltip: "Shotgun (Teammate)");
    }

    public void HandleInput(float deltaTime)
    {
        Vector2 mouse = Raylib.GetMousePosition();
        bool leftClicked = Raylib.IsMouseButtonPressed(MouseButton.Left);
        bool leftDown = Raylib.IsMouseButtonDown(MouseButton.Left);

        if (meadow.State == GameState.NotStarted)
        {
            ResetStrawberryHold();
            if (leftClicked && Raylib.CheckCollisionPointRec(mouse, startButtonRect))
            {
                meadow.StartGame();
            }

            return;
        }

        if (meadow.State == GameState.GameOver)
        {
            ResetStrawberryHold();
            if (leftClicked && Raylib.CheckCollisionPointRec(mouse, restartButtonRect))
            {
                meadow.StartGame();
            }

            return;
        }

        if (musicButton.IsClicked(mouse, leftClicked))
        {
            MusicEnabled = !MusicEnabled;
        }
        else if (sfxButton.IsClicked(mouse, leftClicked))
        {
            SfxEnabled = !SfxEnabled;
        }
        else if (pauseButton.IsClicked(mouse, leftClicked))
        {
            meadow.TogglePause();
        }
        else if (leftClicked && Raylib.CheckCollisionPointRec(mouse, speedButtonRect))
        {
            meadow.CycleTimeScale();
        }
        else if (strawberryButton.IsClicked(mouse, leftClicked))
        {
            if (meadow.SpawnManualStrawberry())
            {
                strawberryPressVisualTimer = StrawberryPressVisualDuration;
            }

            isStrawberryButtonHeld = true;
            strawberryHoldTimer = 0f;
        }

        UpdateStrawberryHold(mouse, leftDown, deltaTime);
    }

    private void UpdateStrawberryHold(Vector2 mouse, bool leftDown, float deltaTime)
    {
        if (strawberryPressVisualTimer > 0f)
        {
            strawberryPressVisualTimer = MathF.Max(0f, strawberryPressVisualTimer - deltaTime);
        }

        if (!isStrawberryButtonHeld)
        {
            return;
        }

        if (meadow.State != GameState.Running || !leftDown || !strawberryButton.IsHovered(mouse))
        {
            isStrawberryButtonHeld = false;
            strawberryHoldTimer = 0f;
            return;
        }

        strawberryHoldTimer += deltaTime;
        while (strawberryHoldTimer >= StrawberryHoldInterval)
        {
            strawberryHoldTimer -= StrawberryHoldInterval;
            if (meadow.SpawnManualStrawberry())
            {
                strawberryPressVisualTimer = StrawberryPressVisualDuration;
            }
        }
    }

    private void ResetStrawberryHold()
    {
        isStrawberryButtonHeld = false;
        strawberryHoldTimer = 0f;
        strawberryPressVisualTimer = 0f;
    }

    public void Draw()
    {
        Vector2 mouse = Raylib.GetMousePosition();

        if (meadow.State == GameState.NotStarted)
        {
            DrawStartOverlay(mouse);
            return;
        }

        DrawTopLeftControls(mouse);
        DrawTopRightControls(mouse);
        DrawBottomLeftPlaceholders(mouse);
        DrawBottomRightStrawberryButton(mouse);

        if (meadow.State == GameState.Paused)
        {
            DrawPausedBanner();
        }
        else if (meadow.State == GameState.GameOver)
        {
            DrawGameOverOverlay(mouse);
        }
    }

    private void DrawStartOverlay(Vector2 mouse)
    {
        Raylib.DrawRectangle(0, 0, windowWidth, windowHeight, new Color(0, 0, 0, 90));

        string title = "Meadow Makers";
        int titleSize = 48;
        int titleWidth = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (windowWidth - titleWidth) / 2, windowHeight / 2 - 110, titleSize, Color.White);

        bool hovered = Raylib.CheckCollisionPointRec(mouse, startButtonRect);
        Color buttonColor = hovered ? new Color(70, 190, 90, 255) : new Color(50, 155, 70, 255);

        Raylib.DrawRectangleRounded(startButtonRect, 0.25f, 8, buttonColor);
        Raylib.DrawRectangleRoundedLinesEx(startButtonRect, 0.25f, 8, 2f, Color.White);

        string label = "Start";
        int labelSize = 28;
        int labelWidth = Raylib.MeasureText(label, labelSize);
        Raylib.DrawText(
            label,
            (int)(startButtonRect.X + (startButtonRect.Width - labelWidth) / 2f),
            (int)(startButtonRect.Y + (startButtonRect.Height - labelSize) / 2f),
            labelSize,
            Color.White);
    }

    private void DrawGameOverOverlay(Vector2 mouse)
    {
        Raylib.DrawRectangle(0, 0, windowWidth, windowHeight, new Color(0, 0, 0, 140));

        Rectangle panel = new Rectangle(windowWidth / 2f - 180f, windowHeight / 2f - 95f, 360f, 200f);
        Raylib.DrawRectangleRounded(panel, 0.15f, 8, new Color(35, 40, 35, 235));
        Raylib.DrawRectangleRoundedLinesEx(panel, 0.15f, 8, 2f, new Color(220, 80, 80, 255));

        string title = "Game Over";
        int titleSize = 42;
        int titleWidth = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (windowWidth - titleWidth) / 2, (int)panel.Y + 24, titleSize, new Color(245, 95, 95, 255));

        string subtitle = "All rabbits have died.";
        int subSize = 20;
        int subWidth = Raylib.MeasureText(subtitle, subSize);
        Raylib.DrawText(subtitle, (windowWidth - subWidth) / 2, (int)panel.Y + 78, subSize, Color.RayWhite);

        bool hovered = Raylib.CheckCollisionPointRec(mouse, restartButtonRect);
        Color buttonColor = hovered ? new Color(70, 190, 90, 255) : new Color(50, 155, 70, 255);
        Raylib.DrawRectangleRounded(restartButtonRect, 0.25f, 8, buttonColor);
        Raylib.DrawRectangleRoundedLinesEx(restartButtonRect, 0.25f, 8, 2f, Color.White);

        string label = "Start";
        int labelSize = 24;
        int labelWidth = Raylib.MeasureText(label, labelSize);
        Raylib.DrawText(
            label,
            (int)(restartButtonRect.X + (restartButtonRect.Width - labelWidth) / 2f),
            (int)(restartButtonRect.Y + (restartButtonRect.Height - labelSize) / 2f),
            labelSize,
            Color.White);
    }

    private void DrawPausedBanner()
    {
        Rectangle banner = new Rectangle(windowWidth / 2f - 95f, 66f, 190f, 38f);
        Raylib.DrawRectangleRounded(banner, 0.3f, 8, new Color(25, 25, 25, 200));
        Raylib.DrawRectangleRoundedLinesEx(banner, 0.3f, 8, 2f, Color.Gold);

        string text = "PAUSED";
        int width = Raylib.MeasureText(text, 22);
        Raylib.DrawText(text, (windowWidth - width) / 2, 74, 22, Color.Gold);
    }

    private void DrawTopLeftControls(Vector2 mouse)
    {
        DrawCircleBase(musicButton, mouse, MusicEnabled ? new Color(45, 130, 80, 220) : new Color(90, 90, 90, 200));
        DrawMusicIcon(musicButton.Center, MusicEnabled);

        DrawCircleBase(sfxButton, mouse, SfxEnabled ? new Color(45, 130, 80, 220) : new Color(90, 90, 90, 200));
        DrawSfxIcon(sfxButton.Center, SfxEnabled);
    }

    private void DrawTopRightControls(Vector2 mouse)
    {
        // Rabbit population gauge (male, female, total)
        string counterText = $"Male: {meadow.MaleRabbitCount}  Female: {meadow.FemaleRabbitCount}  Total: {meadow.RabbitCount}/{Meadow.MaxRabbits}";
        int fontSize = 18;
        int textWidth = Raylib.MeasureText(counterText, fontSize);
        Rectangle counterRect = new Rectangle(speedButtonRect.X - textWidth - 30f, 14f, textWidth + 20f, 40f);
        Raylib.DrawRectangleRounded(counterRect, 0.3f, 8, new Color(25, 35, 25, 205));
        Raylib.DrawRectangleRoundedLinesEx(counterRect, 0.3f, 8, 2f, new Color(235, 235, 235, 220));
        Raylib.DrawText(counterText, (int)counterRect.X + 10, (int)counterRect.Y + 11, fontSize, Color.White);

        // Speed multiplier button
        bool speedHovered = Raylib.CheckCollisionPointRec(mouse, speedButtonRect);
        Color speedBg = speedHovered ? new Color(65, 115, 175, 235) : new Color(40, 80, 135, 220);
        Raylib.DrawRectangleRounded(speedButtonRect, 0.3f, 8, speedBg);
        Raylib.DrawRectangleRoundedLinesEx(speedButtonRect, 0.3f, 8, 2f, Color.White);

        string speedText = $"{meadow.TimeScale:0.0}x";
        int speedWidth = Raylib.MeasureText(speedText, 20);
        Raylib.DrawText(
            speedText,
            (int)(speedButtonRect.X + (speedButtonRect.Width - speedWidth) / 2f),
            (int)speedButtonRect.Y + 10,
            20,
            Color.White);

        // Pause / Resume button
        Color pauseBg = meadow.State == GameState.Paused
            ? new Color(195, 140, 35, 230)
            : new Color(45, 110, 75, 220);
        DrawCircleBase(pauseButton, mouse, pauseBg);
        DrawPauseIcon(pauseButton.Center, meadow.State == GameState.Paused);
    }

    private void DrawBottomLeftPlaceholders(Vector2 mouse)
    {
        Color placeholderBg = new Color(75, 75, 75, 170);

        DrawCircleBase(foxPlaceholderButton, mouse, placeholderBg);
        DrawFoxIcon(foxPlaceholderButton.Center);

        DrawCircleBase(shotgunPlaceholderButton, mouse, placeholderBg);
        DrawShotgunIcon(shotgunPlaceholderButton.Center);
    }

    private void DrawBottomRightStrawberryButton(Vector2 mouse)
    {
        if (strawberryPressVisualTimer > 0f)
        {
            Vector2 pressedCenter = new Vector2(strawberryButton.Center.X, strawberryButton.Center.Y + 2f);
            float pressedRadius = strawberryButton.Radius - 2f;

            Raylib.DrawCircleV(pressedCenter, pressedRadius, new Color(25, 85, 40, 245));
            Raylib.DrawCircleLines(
                (int)pressedCenter.X,
                (int)pressedCenter.Y,
                pressedRadius,
                new Color(200, 200, 200, 230));
            DrawStrawberryIcon(pressedCenter);
            return;
        }

        Vector2 shadowCenter = new Vector2(strawberryButton.Center.X, strawberryButton.Center.Y + 3f);
        Raylib.DrawCircleV(shadowCenter, strawberryButton.Radius, new Color(0, 0, 0, 95));

        Color bg = new Color(45, 135, 70, 230);
        DrawCircleBase(strawberryButton, mouse, bg);
        DrawStrawberryIcon(strawberryButton.Center);
    }

    private static void DrawCircleBase(CircleButton button, Vector2 mouse, Color baseColor)
    {
        bool hovered = button.IsHovered(mouse);
        Color fill = baseColor;

        if (button.Enabled && hovered)
        {
            fill = new Color(
                (byte)Math.Min(255, baseColor.R + 25),
                (byte)Math.Min(255, baseColor.G + 25),
                (byte)Math.Min(255, baseColor.B + 25),
                baseColor.A);
        }

        Color border = button.Enabled ? Color.White : new Color(180, 180, 180, 180);

        Raylib.DrawCircleV(button.Center, button.Radius, fill);
        Raylib.DrawCircleLines((int)button.Center.X, (int)button.Center.Y, button.Radius, border);
    }

    private static void DrawMusicIcon(Vector2 center, bool enabled)
    {
        int cx = (int)center.X;
        int cy = (int)center.Y;
        Raylib.DrawCircle(cx - 4, cy + 6, 4f, Color.White);
        Raylib.DrawRectangle(cx - 1, cy - 8, 3, 14, Color.White);
        Raylib.DrawRectangle(cx - 1, cy - 8, 9, 3, Color.White);

        if (!enabled)
        {
            Raylib.DrawLineEx(new Vector2(cx - 12, cy - 12), new Vector2(cx + 12, cy + 12), 2.5f, Color.Red);
        }
    }

    private static void DrawSfxIcon(Vector2 center, bool enabled)
    {
        int cx = (int)center.X;
        int cy = (int)center.Y;
        Raylib.DrawRectangle(cx - 10, cy - 4, 6, 8, Color.White);
        Raylib.DrawTriangle(
            new Vector2(cx - 5, cy - 4),
            new Vector2(cx - 5, cy + 4),
            new Vector2(cx + 3, cy + 9),
            Color.White);
        Raylib.DrawTriangle(
            new Vector2(cx - 5, cy - 4),
            new Vector2(cx + 3, cy + 9),
            new Vector2(cx + 3, cy - 9),
            Color.White);

        if (enabled)
        {
            Raylib.DrawLineEx(new Vector2(cx + 6, cy - 4), new Vector2(cx + 10, cy - 7), 2f, Color.White);
            Raylib.DrawLineEx(new Vector2(cx + 6, cy), new Vector2(cx + 11, cy), 2f, Color.White);
            Raylib.DrawLineEx(new Vector2(cx + 6, cy + 4), new Vector2(cx + 10, cy + 7), 2f, Color.White);
        }
        else
        {
            Raylib.DrawLineEx(new Vector2(cx - 12, cy - 12), new Vector2(cx + 12, cy + 12), 2.5f, Color.Red);
        }
    }

    private static void DrawPauseIcon(Vector2 center, bool isPaused)
    {
        int cx = (int)center.X;
        int cy = (int)center.Y;

        if (isPaused)
        {
            Raylib.DrawTriangle(
                new Vector2(cx - 5, cy - 8),
                new Vector2(cx - 5, cy + 8),
                new Vector2(cx + 9, cy),
                Color.White);
        }
        else
        {
            Raylib.DrawRectangle(cx - 7, cy - 8, 5, 16, Color.White);
            Raylib.DrawRectangle(cx + 2, cy - 8, 5, 16, Color.White);
        }
    }

    private static void DrawStrawberryIcon(Vector2 center)
    {
        float cx = center.X;
        float cy = center.Y + 3f;

        Raylib.DrawCircle((int)cx, (int)cy, 12f, new Color(230, 35, 55, 255));
        Raylib.DrawCircleLines((int)cx, (int)cy, 12f, new Color(130, 15, 25, 255));

        Raylib.DrawTriangle(
            new Vector2(cx, cy - 17f),
            new Vector2(cx - 8f, cy - 8f),
            new Vector2(cx + 8f, cy - 8f),
            new Color(70, 200, 80, 255));
    }

    private static void DrawFoxIcon(Vector2 center)
    {
        float cx = center.X;
        float cy = center.Y + 2f;
        Color foxOrange = new Color(215, 120, 50, 200);

        Raylib.DrawTriangle(
            new Vector2(cx - 13f, cy - 4f),
            new Vector2(cx - 2f, cy - 8f),
            new Vector2(cx - 11f, cy - 16f),
            foxOrange);
        Raylib.DrawTriangle(
            new Vector2(cx + 13f, cy - 4f),
            new Vector2(cx + 11f, cy - 16f),
            new Vector2(cx + 2f, cy - 8f),
            foxOrange);
        Raylib.DrawTriangle(
            new Vector2(cx, cy + 12f),
            new Vector2(cx + 13f, cy - 5f),
            new Vector2(cx - 13f, cy - 5f),
            foxOrange);
    }

    private static void DrawShotgunIcon(Vector2 center)
    {
        float cx = center.X;
        float cy = center.Y;
        Color metal = new Color(210, 210, 215, 200);
        Color wood = new Color(165, 110, 65, 200);

        Raylib.DrawLineEx(new Vector2(cx - 14f, cy + 8f), new Vector2(cx - 4f, cy + 2f), 5f, wood);
        Raylib.DrawLineEx(new Vector2(cx - 5f, cy + 1f), new Vector2(cx + 14f, cy - 10f), 3f, metal);
        Raylib.DrawLineEx(new Vector2(cx - 3f, cy + 4f), new Vector2(cx + 16f, cy - 7f), 3f, metal);
    }
}
