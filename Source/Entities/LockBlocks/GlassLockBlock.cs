namespace Celeste.Mod.aonHelper.Entities.LockBlocks;

[CustomEntity("aonHelper/GlassLockBlock")]
[CustomEntity("MoreLockBlocks/GlassLockBlock")]
[Tracked]
public class GlassLockBlock : BaseLockBlock
{
    private const string SpriteID = "lockBlockLock";
    private static List<Rectangle?> spriteRenderBounds;

    private readonly GlassLockBlockRenderer.Rendered rendererComponent;

    public GlassLockBlock(
        EntityID id, Vector2 position,
        string spritePath,
        string unlockSfx, bool stepMusicProgress,
        OpeningSettings openingSettings,
        bool behindFgTiles)
        : base(id, position, spritePath, unlockSfx, stepMusicProgress, openingSettings)
    {
        Depth = behindFgTiles ? Depths.FGTerrain + 1 : Depths.FGTerrain;
        SurfaceSoundIndex = 32;
        
        Add(new LightOcclude());
        Add(new MirrorSurface());
        
        Add(rendererComponent = new GlassLockBlockRenderer.Rendered(Depths.FGTerrain + 10, camera => Collider.Bounds.Intersects(camera.GetBounds().Pad(8, 8))));
    }

    public GlassLockBlock(EntityData data, Vector2 offset, EntityID id)
        : this(id, data.Position + offset,
            data.String("spritePath"),
            data.String("unlockSfx"), data.Bool("stepMusicProgress"),
            OpeningSettings.From(data.Bool("useVanillaKeys", true), data.String("dzhakeHelperKeySettings")),
            data.Bool("behindFgTiles"))
    { }

    public Rectangle? RenderBounds
    {
        get
        {
            if (Sprite.Texture is null)
                return new Rectangle(-16, -16, 32, 32);

            if (TryGetFrameIndexFromPath(Sprite.Texture.AtlasPath, spriteRenderBounds.Count, out int index))
                return spriteRenderBounds[index];

            throw new KeyNotFoundException("Could not find metadata associated with current frame index, does your sprite match vanilla's format?");
        }
    }

    private static bool TryGetFrameIndexFromPath(string path, int max, out int index)
    {
        int lastDigitFromEndIndex = path.Length - 1 - path.Reverse().LastIndexWhere(char.IsDigit);
        bool result = int.TryParse(path.AsSpan(lastDigitFromEndIndex), out int i) && i < max;

        index = result ? i : 0;
        return result;
    }

    public override void Render()
    {
        if (RenderBounds is { } rb)
        {
            GlassLockBlockController controller = rendererComponent.Renderer.GetController();

            Rectangle outline = new((int) (Center.X + rb.Left), (int) (Center.Y + rb.Top), rb.Width, rb.Height);
            Color lineColor = controller?.LineColor ?? GlassLockBlockController.DefaultLineColor;

            if (controller?.VanillaEdgeBehavior ?? GlassLockBlockController.DefaultVanillaEdgeBehavior)
            {
                Draw.Line(outline.TopLeft() - Vector2.UnitY, outline.TopRight() - Vector2.UnitY, lineColor);
                Draw.Line(outline.TopRight() + Vector2.UnitX, outline.BottomRight() + Vector2.UnitX, lineColor);
                Draw.Line(outline.BottomRight() + Vector2.UnitY, outline.BottomLeft() + Vector2.UnitY, lineColor);
                Draw.Line(outline.BottomLeft() - Vector2.UnitX, outline.TopLeft() - Vector2.UnitX, lineColor);
            }
            else
                Draw.HollowRect(outline, lineColor);
        }

        base.Render();
    }

    #region Content Loading

    [OnLoadContent]
    internal static void LoadContent(bool _)
    {
        List<SpriteDataSource> spriteSources = aonHelperGFX.SpriteBank.SpriteData[SpriteID].Sources;
        if (spriteSources.Select(s => s.XML["Metadata"]).FirstOrDefault(s => s is not null) is not { } item)
            return;
        
        if (item.Attr("bounds") is not { } renderBoundsString)
            throw new KeyNotFoundException($"Could not find bounds metadata for sprite with ID {SpriteID}!");

        spriteRenderBounds = renderBoundsString.Split(';').Select(ParseRenderBounds).ToList();
    }

    private static Rectangle? ParseRenderBounds(string frame)
    {
        if (frame.Equals("x", StringComparison.OrdinalIgnoreCase))
            return null;

        int[] args = frame.Split(',').Select(int.Parse).ToArray();
        return new Rectangle(args[0], args[1], args[2], args[3]);
    }

    #endregion
}