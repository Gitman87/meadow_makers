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
    private readonly AssetManager assets;
    private readonly AudioManager audio;
    private readonly int windowWidth;
    private readonly int windowHeight;

    private readonly Rectangle startButtonRect;
    private readonly Rectangle restartButtonRect;
    private readonly Rectangle speedButtonRect;
    private readonly Rectangle confirmYesRect;
    private readonly Rectangle confirmNoRect;

    private readonly CircleButton audioButton;
    private readonly CircleButton pauseButton;
    private readonly CircleButton stopButton;
    private readonly CircleButton strawberryButton;
    private readonly CircleButton foxPlaceholderButton;
    private readonly CircleButton shotgunPlaceholderButton;

    private bool isStrawberryButtonHeld;
    private float strawberryHoldTimer;
    private float strawberryPressVisualTimer;
    private bool wasPausedBeforeStopConfirm;

    public bool IsStopConfirmOpen { get; private set; }

    public GameHud(
        Meadow meadow,
        AssetManager assets,
        AudioManager audio,
        int windowWidth,
        int windowHeight)
    {
        this.meadow = meadow;
        this.assets = assets;
        this.audio = audio;
        this.windowWidth = windowWidth;
        this.windowHeight = windowHeight;

        startButtonRect = new Rectangle(windowWidth / 2f - 100f, windowHeight / 2f - 28f, 200f, 56f);
        restartButtonRect = new Rectangle(windowWidth / 2f - 110f, windowHeight / 2f + 24f, 220f, 52f);
        confirmYesRect = new Rectangle(windowWidth / 2f - 130f, windowHeight / 2f + 22f, 115f, 46f);
        confirmNoRect = new Rectangle(windowWidth / 2f + 15f, windowHeight / 2f + 22f, 115f, 46f);

        // Top-left single audio toggle (controls both music and SFX)
        audioButton = new CircleButton(38f, 38f, 24f, enabled: true, tooltip: "Toggle Audio");

        // Top-right controls
        stopButton = new CircleButton(windowWidth - 34f, 34f, 22f, enabled: true, tooltip: "Stop / Restart");
        pauseButton = new CircleButton(windowWidth - 84f, 34f, 22f, enabled: true, tooltip: "Pause / Resume");
        speedButtonRect = new Rectangle(windowWidth - 182f, 14f, 68f, 40f);

        // Bottom-right strawberry spawner
        strawberryButton = new CircleButton(windowWidth - 48f, windowHeight - 48f, 34f, enabled: true, tooltip: "Spawn Strawberry");

        // Bottom-left reserved placeholders for teammates (Fox and Double-Barreled Shotgun)
        foxPlaceholderButton = new CircleButton(48f, windowHeight - 48f, 34f, enabled: false, tooltip: "Fox (Teammate)");
        shotgunPlaceholderButton = new CircleButton(126f, windowHeight - 48f, 34f, enabled: false, tooltip: "Shotgun (Teammate)");
    }

    public void HandleInput(float deltaTime)
    {
        Vector2 mouse = Raylib.GetMousePosition();
        bool leftClicked = Raylib.IsMouseButtonPressed(MouseButton.Left);
        bool leftDown = Raylib.IsMouseButtonDown(MouseButton.Left);

        if (audioButton.IsClicked(mouse, leftClicked))
        {
            audio.ToggleSound();
            return;
        }

        if (meadow.State == GameState.NotStarted)
        {
            ResetStrawberryHold();
            if (leftClicked && Raylib.CheckCollisionPointRec(mouse, startButtonRect))
            {
                audio.PlayButtonClick();
                meadow.StartGame();
            }

            return;
        }

        if (meadow.State == GameState.GameOver)
        {
            IsStopConfirmOpen = false;
            ResetStrawberryHold();
            if (leftClicked && Raylib.CheckCollisionPointRec(mouse, restartButtonRect))
            {
                audio.PlayButtonClick();
                meadow.StartGame();
            }

            return;
        }

        if (IsStopConfirmOpen)
        {
            if (leftClicked && Raylib.CheckCollisionPointRec(mouse, confirmYesRect))
            {
                IsStopConfirmOpen = false;
                audio.PlayButtonClick();
                meadow.StopGame();
            }
            else if (leftClicked && Raylib.CheckCollisionPointRec(mouse, confirmNoRect))
            {
                IsStopConfirmOpen = false;
                audio.PlayButtonClick();
                if (!wasPausedBeforeStopConfirm && meadow.State == GameState.Paused)
                {
                    meadow.TogglePause();
                }
            }

            return;
        }

        if (stopButton.IsClicked(mouse, leftClicked))
        {
            ResetStrawberryHold();
            audio.PlayButtonClick();
            wasPausedBeforeStopConfirm = meadow.State == GameState.Paused;
            if (meadow.State == GameState.Running)
            {
                meadow.TogglePause();
            }

            IsStopConfirmOpen = true;
            return;
        }

        if (pauseButton.IsClicked(mouse, leftClicked))
        {
            audio.PlayButtonClick();
            meadow.TogglePause();
        }
        else if (leftClicked && Raylib.CheckCollisionPointRec(mouse, speedButtonRect))
        {
            audio.PlayTimeSpeedButton();
            meadow.CycleTimeScale();
        }
        else if (leftClicked && (foxPlaceholderButton.IsHovered(mouse) || shotgunPlaceholderButton.IsHovered(mouse)))
        {
            audio.PlayInactiveButton();
        }
        else if (strawberryButton.IsClicked(mouse, leftClicked))
        {
            if (meadow.SpawnManualStrawberry())
            {
                strawberryPressVisualTimer = StrawberryPressVisualDuration;
                audio.PlayStrawberryButton();
                isStrawberryButtonHeld = true;
                strawberryHoldTimer = 0f;
            }
            else
            {
                audio.PlayInactiveButton();
            }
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
                audio.PlayStrawberryButton();
            }
            else
            {
                isStrawberryButtonHeld = false;
                strawberryHoldTimer = 0f;
                break;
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
            DrawTopLeftAudioButton(mouse);
            return;
        }

        DrawTopLeftAudioButton(mouse);
        DrawTopRightControls(mouse);
        DrawBottomLeftPlaceholders();
        DrawBottomRightStrawberryButton(mouse);

        if (IsStopConfirmOpen)
        {
            DrawStopConfirmOverlay(mouse);
        }
        else if (meadow.State == GameState.Paused)
        {
            DrawPausedBanner();
        }
        else if (meadow.State == GameState.GameOver)
        {
            DrawGameOverOverlay(mouse);
        }
    }

    private void DrawStopConfirmOverlay(Vector2 mouse)
    {
        Raylib.DrawRectangle(0, 0, windowWidth, windowHeight, new Color(0, 0, 0, 140));

        Rectangle panel = new Rectangle(windowWidth / 2f - 180f, windowHeight / 2f - 90f, 360f, 185f);
        Raylib.DrawRectangleRounded(panel, 0.15f, 8, new Color(35, 40, 35, 240));
        Raylib.DrawRectangleRoundedLinesEx(panel, 0.15f, 8, 2f, Color.White);

        string title = "Stop Game?";
        int titleSize = 34;
        int titleWidth = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (windowWidth - titleWidth) / 2, (int)panel.Y + 22, titleSize, Color.White);

        string subtitle = "Return to the Start screen?";
        int subSize = 19;
        int subWidth = Raylib.MeasureText(subtitle, subSize);
        Raylib.DrawText(subtitle, (windowWidth - subWidth) / 2, (int)panel.Y + 68, subSize, Color.RayWhite);

        bool yesHovered = Raylib.CheckCollisionPointRec(mouse, confirmYesRect);
        Color yesColor = yesHovered ? new Color(210, 75, 75, 255) : new Color(175, 55, 55, 255);
        Raylib.DrawRectangleRounded(confirmYesRect, 0.25f, 8, yesColor);
        Raylib.DrawRectangleRoundedLinesEx(confirmYesRect, 0.25f, 8, 2f, Color.White);

        int yesWidth = Raylib.MeasureText("Yes", 22);
        Raylib.DrawText(
            "Yes",
            (int)(confirmYesRect.X + (confirmYesRect.Width - yesWidth) / 2f),
            (int)(confirmYesRect.Y + (confirmYesRect.Height - 22) / 2f),
            22,
            Color.White);

        bool noHovered = Raylib.CheckCollisionPointRec(mouse, confirmNoRect);
        Color noColor = noHovered ? new Color(70, 190, 90, 255) : new Color(50, 155, 70, 255);
        Raylib.DrawRectangleRounded(confirmNoRect, 0.25f, 8, noColor);
        Raylib.DrawRectangleRoundedLinesEx(confirmNoRect, 0.25f, 8, 2f, Color.White);

        int noWidth = Raylib.MeasureText("No", 22);
        Raylib.DrawText(
            "No",
            (int)(confirmNoRect.X + (confirmNoRect.Width - noWidth) / 2f),
            (int)(confirmNoRect.Y + (confirmNoRect.Height - 22) / 2f),
            22,
            Color.White);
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

    private void DrawTopLeftAudioButton(Vector2 mouse)
    {
        Texture2D icon = audio.SoundEnabled ? assets.Bell : assets.BellOff;
        if (icon.Id != 0)
        {
            bool hovered = audioButton.IsHovered(mouse);
            float maxSize = hovered ? 48f : 44f;
            DrawCenteredTextureFit(icon, audioButton.Center, maxSize, Color.White);
            return;
        }

        Color bg = audio.SoundEnabled ? new Color(45, 130, 80, 220) : new Color(90, 90, 90, 200);
        DrawCircleBase(audioButton, mouse, bg);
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

        // Stop / Restart button (returns to Start screen)
        DrawCircleBase(stopButton, mouse, new Color(175, 55, 55, 225));
        DrawStopIcon(stopButton.Center);
    }

    private void DrawBottomLeftPlaceholders()
    {
        float buttonDiameter = foxPlaceholderButton.Radius * 2f;

        if (assets.FoxButtonInactive.Id != 0)
        {
            DrawCenteredTextureFit(assets.FoxButtonInactive, foxPlaceholderButton.Center, buttonDiameter, Color.White);
        }
        else
        {
            Raylib.DrawCircleV(foxPlaceholderButton.Center, foxPlaceholderButton.Radius, new Color(75, 75, 75, 170));
        }

        if (assets.ShotgunButtonInactive.Id != 0)
        {
            DrawCenteredTextureFit(assets.ShotgunButtonInactive, shotgunPlaceholderButton.Center, buttonDiameter, Color.White);
        }
        else
        {
            Raylib.DrawCircleV(shotgunPlaceholderButton.Center, shotgunPlaceholderButton.Radius, new Color(75, 75, 75, 170));
        }
    }

    private void DrawBottomRightStrawberryButton(Vector2 mouse)
    {
        bool atLimit = meadow.Strawberries.Count >= Meadow.MaxStrawberries;
        bool showPressedOrInactive = strawberryPressVisualTimer > 0f || atLimit;

        Texture2D buttonTex = showPressedOrInactive
            ? assets.StrawberryButtonPressed
            : assets.StrawberryButton;

        if (buttonTex.Id != 0)
        {
            float diameter = strawberryButton.Radius * 2f;
            Vector2 center = strawberryButton.Center;

            if (strawberryPressVisualTimer > 0f)
            {
                center = new Vector2(center.X, center.Y + 1.5f);
            }

            Color tint = !showPressedOrInactive && strawberryButton.IsHovered(mouse)
                ? new Color(255, 255, 255, 255)
                : new Color(242, 242, 242, 255);

            DrawCenteredTextureFit(buttonTex, center, diameter, tint);
            return;
        }

        Color bg = showPressedOrInactive ? new Color(25, 85, 40, 245) : new Color(45, 135, 70, 230);
        DrawCircleBase(strawberryButton, mouse, bg);
    }

    private static void DrawCenteredTextureFit(Texture2D texture, Vector2 center, float maxSize, Color tint)
    {
        float scale = MathF.Min(maxSize / texture.Width, maxSize / texture.Height);
        float width = texture.Width * scale;
        float height = texture.Height * scale;

        Rectangle source = new Rectangle(0f, 0f, texture.Width, texture.Height);
        Rectangle dest = new Rectangle(center.X, center.Y, width, height);
        Vector2 origin = new Vector2(width / 2f, height / 2f);

        Raylib.DrawTexturePro(texture, source, dest, origin, 0f, tint);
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

    private static void DrawStopIcon(Vector2 center)
    {
        int cx = (int)center.X;
        int cy = (int)center.Y;
        Raylib.DrawRectangle(cx - 7, cy - 7, 14, 14, Color.White);
    }
}
