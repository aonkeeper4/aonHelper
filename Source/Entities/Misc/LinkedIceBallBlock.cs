namespace Celeste.Mod.aonHelper.Entities.Misc;

[CustomEntity("aonHelper/LinkedIceBallBlock")]
public class LinkedIceBallBlock : Solid
{
    [AssociatedWithSid("aonHelper/LinkedIceBallBlock/LinkedIceBall")]
    private class LinkedIceBall : Entity
    {
        private readonly LinkedIceBallBlock parent;

        private readonly Sprite sprite;

        private readonly Wiggler hitWiggler;
        private Vector2 hitDir;

        public bool Broken { get; private set; }

        private float KillPlane => Y + 4f;
        private float BouncePlane => Y - 2f;

        public LinkedIceBall(LinkedIceBallBlock parent, Vector2 position) : base(position)
        {
            Depth = -1;
            Collider = new Circle(6f);

            this.parent = parent;

            Add(sprite = BuildSprite(parent.spriteDir + "/iceBall"));

            Add(new PlayerCollider(OnPlayer));
            Add(new PlayerCollider(OnBounce, new Hitbox(16f, 6f, -8f, -3f)));

            Add(hitWiggler = Wiggler.Create(1.2f, 2f));
            hitWiggler.StartZero = true;
        }

        private static Sprite BuildSprite(string path)
        {
            Sprite sprite = new(GFX.Game, path);

            sprite.AddLoop("idle", "", 0.08f, Enumerable.Repeat(0, 10).Concat(Enumerable.Range(0, 10)).ToArray());
            sprite.Add("shatter", "", 0.08f, Enumerable.Range(10, 6).ToArray());

            sprite.CenterOrigin();
            sprite.Play("idle");
            return sprite;
        }

        public override void Render()
        {
            sprite.Position = hitDir * hitWiggler.Value * 8f;
            if (parent.iceBallOutline && !Broken)
                sprite.DrawSimpleOutline();

            base.Render();
        }

        public override void DebugRender(Camera camera)
        {
            base.DebugRender(camera);

            // whatever
            Draw.Line(Left, KillPlane, Right, KillPlane, Color.Red);
            Draw.Line(Left, BouncePlane, Right, BouncePlane, Color.Pink);
        }

        private void OnPlayer(Player player)
        {
            if (Broken || player.Bottom <= KillPlane)
                return;

            Vector2 direction = (player.Center - Center).SafeNormalize();
            if (player.Die(direction) is null)
                return;

            hitDir = direction;
            hitWiggler.Start();
        }

        private void OnBounce(Player player)
        {
            if (Broken || player.Bottom > KillPlane || player.Speed.Y < 0f)
                return;

            Collidable = false;
            Broken = true;

            Audio.Play(parent.sfxPath + "_iceball_break", Position);
            sprite.Play("shatter");
            SceneAs<Level>().Particles.Emit(parent.P_IceBallBreak, 12, Center, Vector2.One * 6f);

            player.Bounce(BouncePlane);
            parent.Add(new Coroutine(parent.Crack(this)));
        }
    }

    private class Cracks : Component
    {
        public Color Color;

        private int tilesX, tilesY;
        private readonly MTexture[,] ninePatchTiles;
        private MTexture[,] bakedTiles;

        public Cracks(MTexture source, int tilesX, int tilesY) : base(false, true)
        {
            this.tilesX = tilesX;
            this.tilesY = tilesY;

            ninePatchTiles = BuildNinePatch(source);
            Regenerate();
        }

        private static MTexture[,] BuildNinePatch(MTexture source)
        {
            MTexture[,] ninePatch = new MTexture[4, 4];

            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
                ninePatch[i, j] = source.GetSubtexture(i * 8, j * 8, 8, 8);

            return ninePatch;
        }

        public override void Render()
        {
            base.Render();

            for (int i = 0; i < tilesX; i++)
            for (int j = 0; j < tilesY; j++)
            {
                MTexture tile = bakedTiles[i, j];
                Vector2 tilePosition = Entity.Position + new Vector2(i * 8f, j * 8f);
                tile.Draw(tilePosition, Vector2.Zero, Color);
            }
        }

        public void Regenerate(int? seed = null)
        {
            bakedTiles = new MTexture[tilesX, tilesY];

            bool seeded = false;
            if (seed is { } seedValue)
            {
                seeded = true;
                Calc.PushRandom(seedValue);
            }

            for (int i = 0; i < tilesX; i++)
            for (int j = 0; j < tilesY; j++)
            {
                int sourceTileX = i == 0 ? 0 : (i == tilesX - 1 ? 3 : Calc.Random.Choose(1, 2));
                int sourceTileY = j == 0 ? 0 : (j == tilesY - 1 ? 3 : Calc.Random.Choose(1, 2));
                bakedTiles[i, j] = ninePatchTiles[sourceTileX, sourceTileY];
            }

            if (seeded)
                Calc.PopRandom();
        }
    }

    private const float FlashTime = 0.15f;

    private readonly char tileType;
    private readonly string spriteDir, sfxPath;
    private readonly bool iceBallOutline;
    private readonly Color crackParticleColor, breakParticleColor;

    private readonly Cracks cracks;
    private readonly Sprite centerSprite;
    private readonly MTexture flash;

    private readonly ParticleType P_Crack, P_Break, P_IceBallBreak;

    private readonly LinkedIceBall[] iceBalls;

    private readonly string flagOnBreak;

    public LinkedIceBallBlock(
        Vector2 position, int width, int height, Vector2[] nodes,
        int depth, char tileType,
        string spriteDir, string sfxPath, bool iceBallOutline,
        Color crackParticleColor, Color breakParticleColor,
        string flagOnBreak
    )
        : base(position, width, height, false)
    {
        Depth = depth;
        SurfaceSoundIndex = SurfaceIndex.TileToIndex.GetValueOrDefault(tileType, SurfaceIndex.Snow);

        this.tileType = tileType;
        this.spriteDir = spriteDir;
        this.sfxPath = sfxPath;
        this.iceBallOutline = iceBallOutline;
        this.crackParticleColor = crackParticleColor;
        this.breakParticleColor = breakParticleColor;

        this.flagOnBreak = flagOnBreak;

        int tilesX = (int) (Width / 8f), tilesY = (int) (Height / 8f);
        Autotiler.Generated generated = GFX.FGAutotiler.GenerateBox(tileType, tilesX, tilesY);
        Add(generated.TileGrid);
        Add(generated.SpriteOverlay);

        flash = GFX.Game[this.spriteDir + "/flash"];
        Add(cracks = new Cracks(GFX.Game[this.spriteDir + "/cracks"], tilesX, tilesY));
        Add(centerSprite = BuildCenterSprite(this.spriteDir + "/center"));
        centerSprite.Position = new Vector2(Width / 2f, Height / 2f);

        P_Crack = new ParticleType(FireBall.P_IceBreak) {
            Color = this.crackParticleColor,
            Color2 = Color.Lerp(this.crackParticleColor, Color.White, 0.4f),
            DirectionRange = 10f * Calc.DegToRad
        };
        P_Break = new ParticleType(Refill.P_Shatter) {
            Color = this.breakParticleColor,
            Color2 = Color.Lerp(this.breakParticleColor, Color.White, 0.4f),
            SpeedMin = 30f,
            SpeedMax = 60f,
            LifeMin = 0.4f,
            LifeMax = 0.6f
        };
        P_IceBallBreak = new ParticleType(FireBall.P_IceBreak) {
            Color = this.crackParticleColor,
            Color2 = Color.Lerp(this.crackParticleColor, Color.White, 0.6f)
        };

        iceBalls = nodes.Select(n => new LinkedIceBall(this, n)).ToArray();

        Add(new LightOcclude());
        Add(new BloomPoint(centerSprite.Position, 1f, 6f));
    }

    public LinkedIceBallBlock(EntityData data, Vector2 offset)
        : this(
            data.Position + offset, data.Width, data.Height, data.NodesOffset(offset),
            data.Int("depth", Depths.Solids),
            data.Char("tileType", '3'), data.String("spriteDir", "objects/aonHelper/linkedIceBallBlock"), data.String("sfxPath", aonHelperSFX.game_misc_linkediceballblock), data.Bool("iceBallOutline", true),
            data.HexColor("crackParticleColor", Calc.HexToColor("629bf8")), data.HexColor("breakParticleColor", Calc.HexToColor("a3ecff")),
            data.String("flagOnBreak")
        )
    { }

    private static Sprite BuildCenterSprite(string path)
    {
        Sprite sprite = new(GFX.Game, path);

        sprite.AddLoop("idle", "", 0.08f, 0);
        sprite.Add("flash", "", 0.08f, "idle", Enumerable.Range(1, 8).ToArray());

        sprite.CenterOrigin();
        sprite.Play("idle");
        return sprite;
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        Level level = SceneAs<Level>();
        foreach (LinkedIceBall iceBall in iceBalls)
            level.Add(iceBall);

        if (flagOnBreak is not null && level.Session.GetFlag(flagOnBreak))
            level.Session.SetFlag(flagOnBreak, false);
    }

    public override void Render()
    {
        Vector2 position = Position;
        Position += Shake;

        base.Render();

        Position = position;
    }

    private IEnumerator Crack(LinkedIceBall from)
    {
        Level level = SceneAs<Level>();

        int iceBallsBroken = iceBalls.Count(i => i.Broken);
        bool breaking = iceBallsBroken == iceBalls.Length;

        Entity flashEntity = new(from.Center) { Depth = Depths.BGDecals - 1 };
        level.Add(flashEntity);

        Image flashImage = new(flash) {
            Rotation = (Center - from.Center).Angle(),
            Color = breaking ? breakParticleColor : crackParticleColor
        };
        flashImage.CenterOrigin();
        flashEntity.Add(flashImage);

        for (float p = 0f; p <= 1f; p += Engine.DeltaTime / FlashTime)
        {
            float squashFactor = Calc.LerpClamp(1f, 3f, Ease.QuadOut(p));
            flashImage.Scale = new Vector2(squashFactor, 1f / squashFactor);

            flashEntity.Position = Vector2.Lerp(from.Center, Center, Ease.Linear(p));
            yield return null;
        }

        flashEntity.RemoveSelf();

        if (breaking)
        {
            Celeste.Freeze(0.05f);
            level.Shake();

            EmitParticles(level.ParticlesFG, P_Break);
            Audio.Play(sfxPath + "_break", Center);
            for (int i = 0; i < Width / 8f; i++)
            for (int j = 0; j < Height / 8f; j++)
                level.Add(Engine.Pooler.Create<Debris>().Init(Position + new Vector2(i * 8f + 4f, j * 8f + 4f), tileType, true).BlastFrom(Center));

            DestroyStaticMovers();
            RemoveSelf();

            if (flagOnBreak is not null)
                level.Session.SetFlag(flagOnBreak);
        }
        else
        {
            StartShaking(0.2f);

            float cracksAlpha = (float) iceBallsBroken / (iceBalls.Length - 1);
            cracks.Color = Color.White * cracksAlpha;
            cracks.Regenerate();

            EmitParticles(level.Particles, P_Crack);
            Audio.Play(sfxPath + "_crack", Center);

            centerSprite.Play("flash", true);
        }

        from.RemoveSelf();
    }

    private void EmitParticles(ParticleSystem particleSystem, ParticleType particleType)
    {
        for (float x = 4; x <= Width; x += 8)
        {
            particleSystem.Emit(particleType, 1, new Vector2(X + x, Top), Vector2.One * 8f, -MathF.PI / 2f);
            particleSystem.Emit(particleType, 1, new Vector2(X + x, Bottom), Vector2.One * 8f, MathF.PI / 2f);
        }

        for (float y = 4; y <= Height; y += 8)
        {
            particleSystem.Emit(particleType, 1, new Vector2(Left, Y + y), Vector2.One * 8f, MathF.PI);
            particleSystem.Emit(particleType, 1, new Vector2(Right, Y + y), Vector2.One * 8f, 0f);
        }
    }
}
