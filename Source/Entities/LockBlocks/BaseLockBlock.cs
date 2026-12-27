using Celeste.Mod.DzhakeHelper;
using Celeste.Mod.DzhakeHelper.Entities;
using System.Runtime.CompilerServices;

namespace Celeste.Mod.aonHelper.Entities.LockBlocks;

public abstract class BaseLockBlock : Solid
{
    protected readonly EntityID ID;

    public readonly Sprite Sprite;

    public struct OpeningSettings
    {
        public bool VanillaKeys;

        public bool DzhakeHelperKeysNone;
        public bool DzhakeHelperKeysAll;
        public int? DzhakeHelperKeyGroup;

        public static OpeningSettings From(bool useVanillaKeys, string settings)
        {
            bool groupSpecified = int.TryParse(settings, out int dzhakeHelperKeyGroup);
            return new OpeningSettings {
                VanillaKeys = useVanillaKeys,
                DzhakeHelperKeysNone = settings is null,
                DzhakeHelperKeysAll = settings == "*",
                DzhakeHelperKeyGroup = groupSpecified ? dzhakeHelperKeyGroup : null
            };
        }
    }
    private readonly OpeningSettings openingSettings;

    protected bool Opening;
    protected bool UnlockingRegistered;

    protected readonly bool StepMusicProgress;

    protected readonly string UnlockSfx;

    protected BaseLockBlock(
        EntityID id, Vector2 position,
        string spritePath,
        string unlockSfx, bool stepMusicProgress,
        OpeningSettings openingSettings,
        string defaultSpriteId = "lockBlockLock", string defaultUnlockSfx = SFX.game_03_key_unlock)
        : base(position, 32f, 32f, false)
    {
        DisableLightsInside = false;
        
        ID = id;
        this.openingSettings = openingSettings;
        
        Add(new PlayerCollider(OnPlayer, new Circle(60f, 16f, 16f)));

        Add(Sprite = spritePath is null
            ? aonHelperGFX.SpriteBank.Create(defaultSpriteId)
            : BuildCustomSprite(spritePath));
        Sprite.Play("idle");
        Sprite.Position = new Vector2(Width / 2f, Height / 2f);

        StepMusicProgress = stepMusicProgress;
        UnlockSfx = unlockSfx is null
            ? defaultUnlockSfx
            : SFX.EventnameByHandle(unlockSfx);
    }

    private static Sprite BuildCustomSprite(string spritePath)
    {
        Sprite sprite = new(GFX.Game, spritePath);

        // <Loop id="idle" delay="0.1" frames="0"/>
        sprite.AddLoop("idle", "", 0.1f, 0);
        // <Anim id="open" delay="0.06" frames="0-9"/>
        sprite.Add("open", "", 0.06f, Enumerable.Range(0, 10).ToArray());
        // <Anim id="burst" delay="0.06" frames="10-18"/>
        sprite.Add("burst", "", 0.06f, Enumerable.Range(10, 9).ToArray());

        sprite.JustifyOrigin(0.5f, 0.5f);
        return sprite;
    }

    #region OnPlayer

    private void OnPlayer(Player player)
    {
        if (aonHelperDependencies.DzhakeHelperLoaded is aonHelperDependencies.DependencyState.Loaded)
            OnPlayer_DzhakeHelperLoaded(player);
        else
            OnPlayer_DzhakeHelperUnloaded(player);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected virtual void OnPlayer_DzhakeHelperLoaded(Player player)
    {
        if (Opening)
            return;
        
        foreach (Follower follower in player.Leader.Followers)
        {
            if (follower.Entity is not Key { StartedUsing: false } || !openingSettings.VanillaKeys)
                continue;
            if (follower.Entity is not CustomKey { StartedUsing: false } key2
                || openingSettings.DzhakeHelperKeysNone
                || (!openingSettings.DzhakeHelperKeysAll && !key2.OpenAny && key2.Group != openingSettings.DzhakeHelperKeyGroup))
                continue;

            TryOpen(player, follower);
            break;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected virtual void OnPlayer_DzhakeHelperUnloaded(Player player)
    {
        if (Opening)
            return;

        foreach (Follower follower in player.Leader.Followers)
        {
            if (follower.Entity is not Key { StartedUsing: false } || !openingSettings.VanillaKeys)
                continue;

            TryOpen(player, follower);
            break;
        }
    }

    #endregion
        
    #region TryOpen

    private void TryOpen(Player player, Follower fol)
    {
        if (aonHelperDependencies.DzhakeHelperLoaded is aonHelperDependencies.DependencyState.Loaded)
            TryOpen_DzhakeHelperLoaded(player, fol);
        else
            TryOpen_DzhakeHelperUnloaded(player, fol);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected virtual void TryOpen_DzhakeHelperLoaded(Player player, Follower fol)
    {
        Key key = fol.Entity as Key;
        CustomKey key2 = fol.Entity as CustomKey;
        if (key is null && key2 is null)
            return;

        Collidable = false;
        
        if (!Scene.CollideCheck<Solid>(player.Center, Center))
        {
            Opening = true;
            if (key is not null)
                key.StartedUsing = true;
            else if (key2 is not null)
                key2.StartedUsing = true;
            
            Add(new Coroutine(UnlockRoutine(fol)));
        }
        
        Collidable = true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected virtual void TryOpen_DzhakeHelperUnloaded(Player player, Follower fol)
    {
        Key key = fol.Entity as Key;
        if (key is null)
            return;
        
        Collidable = false;
        
        if (!Scene.CollideCheck<Solid>(player.Center, Center))
        {
            Opening = true;
            key.StartedUsing = true;
            
            Add(new Coroutine(UnlockRoutine(fol)));
        }
        
        Collidable = true;
    }

    #endregion
        
    #region UnlockRoutine

    protected IEnumerator UnlockRoutine(Follower fol)
        => aonHelperDependencies.DzhakeHelperLoaded is aonHelperDependencies.DependencyState.Loaded
            ? UnlockRoutine_DzhakeHelperLoaded(fol)
            : UnlockRoutine_DzhakeHelperUnloaded(fol);

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected virtual IEnumerator UnlockRoutine_DzhakeHelperLoaded(Follower fol)
    {
        Level level = SceneAs<Level>();

        Key key = fol.Entity as Key;
        CustomKey key2 = fol.Entity as CustomKey;
        if (key is null && key2 is null)
            yield break;

        SoundEmitter emitter = SoundEmitter.Play(UnlockSfx, this);
        emitter.Source.DisposeOnTransition = true;
        
        if (key is not null)
            Add(new Coroutine(key.UseRoutine(Center + new Vector2(0f, 2f))));
        else if (key2 is not null)
            Add(new Coroutine(key2.UseRoutine(Center + new Vector2(0f, 2f))));
        yield return 1.2f;

        RegisterUnlocked();
        if (key is not null)
        {
            key.RegisterUsed();

            while (key.Turning)
                yield return null;
        }
        else if (key2 is not null)
        {
            key2.RegisterUsed();
            DzhakeHelperModule.Session.CurrentKeys.RemoveAll(info => info.ID.ID == key2.ID.ID);

            while (key2.Turning)
                yield return null;
        }
        if (StepMusicProgress)
        {
            level.Session.Audio.Music.Progress++;
            level.Session.Audio.Apply();
        }

        Tag |= Tags.TransitionUpdate;
        emitter.Source.DisposeOnTransition = false;
        Open();
        yield return Sprite.PlayRoutine("open");

        level.Shake();
        Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
        yield return Sprite.PlayRoutine("burst");

        RemoveSelf();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected virtual IEnumerator UnlockRoutine_DzhakeHelperUnloaded(Follower fol)
    {
        Level level = SceneAs<Level>();

        Key key = fol.Entity as Key;
        if (key is null)
            yield break;

        SoundEmitter emitter = SoundEmitter.Play(UnlockSfx, this);
        emitter.Source.DisposeOnTransition = true;
        
        Add(new Coroutine(key.UseRoutine(Center + new Vector2(0f, 2f))));
        yield return 1.2f;

        RegisterUnlocked();
        key.RegisterUsed();
        if (StepMusicProgress)
        {
            level.Session.Audio.Music.Progress++;
            level.Session.Audio.Apply();
        }
        while (key.Turning)
            yield return null;

        Tag |= Tags.TransitionUpdate;
        emitter.Source.DisposeOnTransition = false;
        Open();
        yield return Sprite.PlayRoutine("open");

        level.Shake();
        Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
        yield return Sprite.PlayRoutine("burst");

        RemoveSelf();
    }

    protected virtual void RegisterUnlocked()
    {
        UnlockingRegistered = true;
        SceneAs<Level>().Session.DoNotLoad.Add(ID);
    }

    protected virtual void Open()
    {
        Collidable = false;
    }

    #endregion
}