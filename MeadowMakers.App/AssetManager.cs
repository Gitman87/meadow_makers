using Raylib_cs;

namespace MeadowMakers.App;

public sealed class AssetManager : IDisposable
{
    private readonly List<Texture2D> loadedTextures = new List<Texture2D>();

    public Texture2D Background { get; }

    public Texture2D FemaleMove { get; }
    public Texture2D FemaleSit { get; }
    public Texture2D FemaleLay { get; }
    public Texture2D FemaleMating { get; }

    public Texture2D MaleMove { get; }
    public Texture2D MaleSit { get; }
    public Texture2D MaleLay { get; }
    public Texture2D MaleMating { get; }

    public Texture2D Strawberry { get; }
    public Texture2D StrawberryButton { get; }
    public Texture2D StrawberryButtonPressed { get; }

    public Texture2D Bell { get; }
    public Texture2D BellOff { get; }

    public Texture2D FoxButtonInactive { get; }
    public Texture2D ShotgunButtonInactive { get; }

    public AssetManager()
    {
        string assetsDir = Path.Combine(AppContext.BaseDirectory, "assets");
        string graphicsDir = Path.Combine(assetsDir, "graphics");

        string backgroundInGraphics = Path.Combine(graphicsDir, "meadow_maker_bckg_960x720.png");
        string backgroundInAssets = Path.Combine(assetsDir, "meadow_maker_bckg_960x720.png");
        string backgroundPath = File.Exists(backgroundInGraphics) ? backgroundInGraphics : backgroundInAssets;
        Background = LoadTextureSafe(backgroundPath, smoothFilter: false);

        FemaleMove = LoadGraphic(graphicsDir, "female_move.png");
        FemaleSit = LoadGraphic(graphicsDir, "female_sit.png");
        FemaleLay = LoadGraphic(graphicsDir, "female_lay.png");
        FemaleMating = LoadGraphic(graphicsDir, "female_mating.png");

        MaleMove = LoadGraphic(graphicsDir, "male_move.png");
        MaleSit = LoadGraphic(graphicsDir, "male_sit.png");
        MaleLay = LoadGraphic(graphicsDir, "male_lay.png");
        MaleMating = LoadGraphic(graphicsDir, "male_mating.png");

        Strawberry = LoadGraphic(graphicsDir, "strawberry.png");
        StrawberryButton = LoadGraphic(graphicsDir, "strawberry_button.png");
        StrawberryButtonPressed = LoadGraphic(graphicsDir, "strawberry_button_pressed.png");

        Bell = LoadGraphic(graphicsDir, "bell.png");
        BellOff = LoadGraphic(graphicsDir, "bell_x.png");

        FoxButtonInactive = LoadGraphic(graphicsDir, "fox_button_inactive.png");
        ShotgunButtonInactive = LoadGraphic(graphicsDir, "shotgun_button_inactive.png");
    }

    private Texture2D LoadGraphic(string graphicsDir, string fileName)
    {
        return LoadTextureSafe(Path.Combine(graphicsDir, fileName), smoothFilter: true);
    }

    private Texture2D LoadTextureSafe(string fullPath, bool smoothFilter)
    {
        if (!File.Exists(fullPath))
        {
            return default;
        }

        Texture2D texture = Raylib.LoadTexture(fullPath);
        if (texture.Id != 0)
        {
            if (smoothFilter)
            {
                Raylib.SetTextureFilter(texture, TextureFilter.Bilinear);
            }

            loadedTextures.Add(texture);
        }

        return texture;
    }

    public void Dispose()
    {
        for (int i = 0; i < loadedTextures.Count; i++)
        {
            Raylib.UnloadTexture(loadedTextures[i]);
        }

        loadedTextures.Clear();
    }
}
