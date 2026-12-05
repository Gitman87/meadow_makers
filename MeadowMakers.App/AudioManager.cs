using MeadowMakers.Core;
using Raylib_cs;

namespace MeadowMakers.App;

public sealed class AudioManager : IDisposable
{
    private const float MaxGrasshopperDelaySeconds = 5.0f;

    private readonly Meadow meadow;
    private readonly Random random;

    private readonly bool audioReady;
    private readonly List<Sound> loadedSounds = new List<Sound>();
    private readonly List<Music> loadedMusic = new List<Music>();

    private Music introMusic;
    private Music mainThemeMusic;
    private bool hasIntroMusic;
    private bool hasMainThemeMusic;
    private bool introPaused;
    private bool mainThemePaused;

    private Sound buttonClickSound;
    private Sound inactiveButtonSound;
    private Sound strawberryButtonSound;
    private Sound timeSpeedButtonSound;
    private Sound matingSound;
    private Sound birthSound;
    private Sound rabbitDeathSound;
    private Sound gameOverSound;
    private Sound grasshopperSound;

    private float grasshopperTimer;

    public bool SoundEnabled { get; private set; }

    public AudioManager(Meadow meadow, Random? random = null)
    {
        this.meadow = meadow;
        this.random = random ?? new Random();
        SoundEnabled = true;

        Raylib.InitAudioDevice();
        audioReady = Raylib.IsAudioDeviceReady();

        if (audioReady)
        {
            string soundsDir = Path.Combine(AppContext.BaseDirectory, "assets", "sounds");

            introMusic = LoadMusicSafe(soundsDir, "intro.wav", out hasIntroMusic);
            mainThemeMusic = LoadMusicSafe(soundsDir, "main_theme.wav", out hasMainThemeMusic);

            buttonClickSound = LoadSoundSafe(soundsDir, "button_click.wav");
            inactiveButtonSound = LoadSoundSafe(soundsDir, "inactive_button.wav");
            strawberryButtonSound = LoadSoundSafe(soundsDir, "strawberry_button.wav");
            timeSpeedButtonSound = LoadSoundSafe(soundsDir, "time_speed_button.wav");
            matingSound = LoadSoundSafe(soundsDir, "mating.wav");
            birthSound = LoadSoundSafe(soundsDir, "birth (2).wav");
            rabbitDeathSound = LoadSoundSafe(soundsDir, "rabbit_death.wav");
            gameOverSound = LoadSoundSafe(soundsDir, "game_over.wav");
            grasshopperSound = LoadSoundSafe(soundsDir, "grasshopper.wav");

            if (hasIntroMusic)
            {
                Raylib.SetMusicVolume(introMusic, 0.55f);
            }

            if (hasMainThemeMusic)
            {
                Raylib.SetMusicVolume(mainThemeMusic, 0.45f);
            }

            if (grasshopperSound.FrameCount > 0)
            {
                Raylib.SetSoundVolume(grasshopperSound, 0.5f);
            }
        }

        grasshopperTimer = GetNextGrasshopperDelay();

        meadow.MatingStarted += OnMatingStarted;
        meadow.RabbitBorn += OnRabbitBorn;
        meadow.RabbitDied += OnRabbitDied;
        meadow.GameOverReached += OnGameOverReached;
    }

    public void ToggleSound()
    {
        SoundEnabled = !SoundEnabled;

        if (!audioReady)
        {
            return;
        }

        if (!SoundEnabled)
        {
            if (hasIntroMusic && Raylib.IsMusicStreamPlaying(introMusic))
            {
                Raylib.PauseMusicStream(introMusic);
                introPaused = true;
            }

            if (hasMainThemeMusic && Raylib.IsMusicStreamPlaying(mainThemeMusic))
            {
                Raylib.PauseMusicStream(mainThemeMusic);
                mainThemePaused = true;
            }

            if (grasshopperSound.FrameCount > 0 && Raylib.IsSoundPlaying(grasshopperSound))
            {
                Raylib.StopSound(grasshopperSound);
            }
        }
        else
        {
            PlayButtonClick();
        }
    }

    public void Update(float deltaTime)
    {
        if (!audioReady || !SoundEnabled)
        {
            return;
        }

        UpdateMusicForGameState();
        UpdateGrasshopperAmbient(deltaTime);
    }

    public void PlayButtonClick() => PlaySoundIfEnabled(buttonClickSound);
    public void PlayInactiveButton() => PlaySoundIfEnabled(inactiveButtonSound);
    public void PlayStrawberryButton() => PlaySoundIfEnabled(strawberryButtonSound);
    public void PlayTimeSpeedButton() => PlaySoundIfEnabled(timeSpeedButtonSound);

    private void OnMatingStarted() => PlaySoundIfEnabled(matingSound);
    private void OnRabbitBorn() => PlaySoundIfEnabled(birthSound);
    private void OnRabbitDied() => PlaySoundIfEnabled(rabbitDeathSound);
    private void OnGameOverReached() => PlaySoundIfEnabled(gameOverSound);

    private void UpdateMusicForGameState()
    {
        if (meadow.State == GameState.NotStarted)
        {
            StopIfPlaying(mainThemeMusic, hasMainThemeMusic, ref mainThemePaused);
            EnsurePlayingAndUpdate(introMusic, hasIntroMusic, ref introPaused);
        }
        else if (meadow.State == GameState.Running)
        {
            StopIfPlaying(introMusic, hasIntroMusic, ref introPaused);
            EnsurePlayingAndUpdate(mainThemeMusic, hasMainThemeMusic, ref mainThemePaused);
        }
        else if (meadow.State == GameState.Paused)
        {
            if (hasMainThemeMusic && Raylib.IsMusicStreamPlaying(mainThemeMusic))
            {
                Raylib.PauseMusicStream(mainThemeMusic);
                mainThemePaused = true;
            }
        }
        else if (meadow.State == GameState.GameOver)
        {
            StopIfPlaying(introMusic, hasIntroMusic, ref introPaused);
            StopIfPlaying(mainThemeMusic, hasMainThemeMusic, ref mainThemePaused);
        }
    }

    private void UpdateGrasshopperAmbient(float deltaTime)
    {
        if (meadow.State != GameState.Running || grasshopperSound.FrameCount == 0)
        {
            return;
        }

        if (Raylib.IsSoundPlaying(grasshopperSound))
        {
            return;
        }

        grasshopperTimer -= deltaTime;
        if (grasshopperTimer <= 0f)
        {
            Raylib.PlaySound(grasshopperSound);
            grasshopperTimer = GetNextGrasshopperDelay();
        }
    }

    private float GetNextGrasshopperDelay()
    {
        return (float)random.NextDouble() * MaxGrasshopperDelaySeconds;
    }

    private void PlaySoundIfEnabled(Sound sound)
    {
        if (audioReady && SoundEnabled && sound.FrameCount > 0)
        {
            Raylib.PlaySound(sound);
        }
    }

    private static void EnsurePlayingAndUpdate(Music music, bool isLoaded, ref bool isPaused)
    {
        if (!isLoaded)
        {
            return;
        }

        if (isPaused)
        {
            Raylib.ResumeMusicStream(music);
            isPaused = false;
        }
        else if (!Raylib.IsMusicStreamPlaying(music))
        {
            Raylib.PlayMusicStream(music);
        }

        Raylib.UpdateMusicStream(music);
    }

    private static void StopIfPlaying(Music music, bool isLoaded, ref bool isPaused)
    {
        if (isLoaded && (Raylib.IsMusicStreamPlaying(music) || isPaused))
        {
            Raylib.StopMusicStream(music);
        }

        isPaused = false;
    }

    private Sound LoadSoundSafe(string soundsDir, string fileName)
    {
        string path = Path.Combine(soundsDir, fileName);
        if (!File.Exists(path))
        {
            return default;
        }

        Sound sound = Raylib.LoadSound(path);
        if (sound.FrameCount > 0)
        {
            loadedSounds.Add(sound);
        }

        return sound;
    }

    private Music LoadMusicSafe(string soundsDir, string fileName, out bool isLoaded)
    {
        string path = Path.Combine(soundsDir, fileName);
        if (!File.Exists(path))
        {
            isLoaded = false;
            return default;
        }

        Music music = Raylib.LoadMusicStream(path);
        if (music.FrameCount > 0)
        {
            music.Looping = true;
            loadedMusic.Add(music);
            isLoaded = true;
            return music;
        }

        isLoaded = false;
        return default;
    }

    public void Dispose()
    {
        meadow.MatingStarted -= OnMatingStarted;
        meadow.RabbitBorn -= OnRabbitBorn;
        meadow.RabbitDied -= OnRabbitDied;
        meadow.GameOverReached -= OnGameOverReached;

        if (!audioReady)
        {
            return;
        }

        for (int i = 0; i < loadedMusic.Count; i++)
        {
            Raylib.UnloadMusicStream(loadedMusic[i]);
        }

        for (int i = 0; i < loadedSounds.Count; i++)
        {
            Raylib.UnloadSound(loadedSounds[i]);
        }

        loadedMusic.Clear();
        loadedSounds.Clear();
        Raylib.CloseAudioDevice();
    }
}
