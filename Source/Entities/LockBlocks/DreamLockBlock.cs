using System.Runtime.CompilerServices;

namespace Celeste.Mod.aonHelper.Entities.LockBlocks;

[CustomEntity("aonHelper/DreamLockBlock")]
[CustomEntity("MoreLockBlocks/DreamLockBlock")]
[Tracked]
public class DreamLockBlock : BaseLockBlock
{
    [TrackedAs(typeof(DreamBlock))]
    internal class DreamBlockDummy(Vector2 position, DreamLockBlock parent, bool below, bool ignoreInventory)
        : DreamBlock(position, 32, 32, null, false, false, below)
    {
        private const float ChargeUpTime = 0.6f, UnlockTime = 0.25f, ChargeDownTime = 0.1f;

        private bool CanDashThrough
        {
            get
            {
                if (aonHelperModule.Session.DreamBlockDummyStates.TryGetValue(parent.ID, out bool value))
                    return value;
                
                aonHelperModule.Session.DreamBlockDummyStates[parent.ID] = false;
                return false;
            }

            set => aonHelperModule.Session.DreamBlockDummyStates[parent.ID] = value;
        }

        private bool Unlocked => aonHelperModule.Session.UnlockedDreamLockBlocks.Contains(parent.ID); // whether we can change state

        private readonly bool ignoreInventory = ignoreInventory;

        public IEnumerator DummyUnlockRoutine()
        {
            Level level = SceneAs<Level>();
            Input.Rumble(RumbleStrength.Light, RumbleLength.Long);
            Add(shaker = new Shaker(true, s => shake = s));
            shaker.Interval = 0.02f;

            for (float p = 0f; p < 1f; p += Engine.DeltaTime / ChargeUpTime)
            {
                whiteFill = Ease.CubeIn(p);
                yield return null;
            }
            ActivateNoRoutine(); // we can do this because the block is already registered as unlocked

            whiteHeight = 1f;
            whiteFill = 1f;
            for (float p = 1f; p > 0f; p -= Engine.DeltaTime / UnlockTime)
            {
                whiteHeight = p;
                Glitch.Value = p * 0.2f;

                if (level.OnInterval(0.1f))
                {
                    level.Shake();
                    
                    for (int i = 0; i < Width; i += 4)
                        level.ParticlesFG.Emit(Strawberry.P_WingsBurst, new Vector2(X + i, Y + Height * whiteHeight + 1f));
                }
                
                Input.Rumble(RumbleStrength.Strong, RumbleLength.Short);
                yield return null;
            }
            whiteHeight = Glitch.Value = 0f;

            while (whiteFill > 0f)
            {
                whiteFill -= Engine.DeltaTime / ChargeDownTime;
                yield return null;
            }
        }

        #region DreamBlockDummy Hooks

        // some of these don't have noinlining enableddd
        private static readonly Type t_DreamBlock = typeof(DreamBlock);
        private static readonly MethodInfo
            m_DreamBlock_Activate = t_DreamBlock.GetMethod("Activate", HookHelper.Bind.PublicInstance)!,
            m_DreamBlock_FastActivate = t_DreamBlock.GetMethod("FastActivate", HookHelper.Bind.PublicInstance)!,
            m_DreamBlock_ActivateNoRoutine = t_DreamBlock.GetMethod("ActivateNoRoutine", HookHelper.Bind.PublicInstance)!,
            m_DreamBlock_Deactivate = t_DreamBlock.GetMethod("Deactivate", HookHelper.Bind.PublicInstance)!,
            m_DreamBlock_FastDeactivate = t_DreamBlock.GetMethod("FastDeactivate", HookHelper.Bind.PublicInstance)!,
            m_DreamBlock_DeactivateNoRoutine = t_DreamBlock.GetMethod("DeactivateNoRoutine", HookHelper.Bind.PublicInstance)!;
        private static Hook
            on_DreamBlock_Activate,
            on_DreamBlock_FastActivate,
            on_DreamBlock_ActivateNoRoutine,
            on_DreamBlock_Deactivate,
            on_DreamBlock_FastDeactivate,
            on_DreamBlock_DeactivateNoRoutine;
        
        private static ILHook il_Player_DashCoroutine;

        [OnLoad]
        public static void Load()
        {
            HookHelper.HookEnsuringNoInlining(ref on_DreamBlock_Activate, m_DreamBlock_Activate, DoNothingIfDummyActivateCoroutine);
            HookHelper.HookEnsuringNoInlining(ref on_DreamBlock_FastActivate, m_DreamBlock_FastActivate, DoNothingIfDummyActivateCoroutine);
            HookHelper.HookEnsuringNoInlining(ref on_DreamBlock_ActivateNoRoutine, m_DreamBlock_ActivateNoRoutine, DoNothingIfDummyActivate);
            HookHelper.HookEnsuringNoInlining(ref on_DreamBlock_Deactivate, m_DreamBlock_Deactivate, DoNothingIfDummyDeactivateCoroutine);
            HookHelper.HookEnsuringNoInlining(ref on_DreamBlock_FastDeactivate, m_DreamBlock_FastDeactivate, DoNothingIfDummyDeactivateCoroutine);
            HookHelper.HookEnsuringNoInlining(ref on_DreamBlock_DeactivateNoRoutine, m_DreamBlock_DeactivateNoRoutine, DoNothingIfDummyDeactivate);
            
            IL.Celeste.DreamBlock.Added += IL_DreamBlock_Added;

            IL.Celeste.Player.DreamDashCheck += IL_Player_DreamDashCheck;
            il_Player_DashCoroutine = new ILHook(typeof(Player).GetMethod("DashCoroutine", HookHelper.Bind.NonPublicInstance)!.GetStateMachineTarget()!, IL_Player_DashCoroutine);
        }

        [OnUnload]
        public static void Unload()
        {
            HookHelper.DisposeAndSetNull(ref on_DreamBlock_Activate);
            HookHelper.DisposeAndSetNull(ref on_DreamBlock_FastActivate);
            HookHelper.DisposeAndSetNull(ref on_DreamBlock_ActivateNoRoutine);
            HookHelper.DisposeAndSetNull(ref on_DreamBlock_Deactivate);
            HookHelper.DisposeAndSetNull(ref on_DreamBlock_FastDeactivate);
            HookHelper.DisposeAndSetNull(ref on_DreamBlock_DeactivateNoRoutine);
            
            IL.Celeste.DreamBlock.Added -= IL_DreamBlock_Added;

            IL.Celeste.Player.DreamDashCheck -= IL_Player_DreamDashCheck;
            HookHelper.DisposeAndSetNull(ref il_Player_DashCoroutine);
        }

        private static void DoNothingIfDummyActivate(Action<DreamBlock> orig, DreamBlock self) => DoNothingIfDummy(orig, self, true);
        private static IEnumerator DoNothingIfDummyActivateCoroutine(Func<DreamBlock, IEnumerator> orig, DreamBlock self) => DoNothingIfDummy(orig, self, true);
        private static void DoNothingIfDummyDeactivate(Action<DreamBlock> orig, DreamBlock self) => DoNothingIfDummy(orig, self, false);
        private static IEnumerator DoNothingIfDummyDeactivateCoroutine(Func<DreamBlock, IEnumerator> orig, DreamBlock self) => DoNothingIfDummy(orig, self, false);

        private static void DoNothingIfDummy(Action<DreamBlock> orig, DreamBlock self, bool canDashThrough)
        {
            if (self is DreamBlockDummy dummy)
            {
                if (!dummy.Unlocked)
                    return;
                
                dummy.CanDashThrough = canDashThrough;
            }
            
            orig(self);
        }
        private static IEnumerator DoNothingIfDummy(Func<DreamBlock, IEnumerator> orig, DreamBlock self, bool canDashThrough)
        {
            if (self is DreamBlockDummy dummy)
            {
                if (!dummy.Unlocked)
                    yield break;
                
                dummy.CanDashThrough = canDashThrough;
            }
            
            yield return new SwapImmediately(orig(self));
        }

        private static void IL_DreamBlock_Added(ILContext il)
        {
            ILCursor cursor = new(il);

            // IL_001d: stfld bool Celeste.DreamBlock::playerHasDreamDash
            if (!cursor.TryGotoNext(MoveType.AfterLabel, instr => instr.MatchStfld(typeof(DreamBlock), "playerHasDreamDash")))
                throw new HookHelper.HookException(il, "Unable to find assignment to `DreamBlock.playerHasDreamDash` to modify.");
                
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate(DetermineDreamBlockActive);
            
            return;

            static bool DetermineDreamBlockActive(bool orig, DreamBlock self)
                => self is not DreamBlockDummy dummy ? orig : dummy.CanDashThrough;
        }

        private static void IL_Player_DreamDashCheck(ILContext il)
        {
            ILCursor cursor = new(il);

            /*
             * IL_0000: ldarg.0
             * IL_0001: callvirt instance valuetype Celeste.PlayerInventory Celeste.Player::get_Inventory()
             * IL_0006: ldfld bool Celeste.PlayerInventory::DreamDash
             */
            if (!cursor.TryGotoNextBestFit(MoveType.After,
                instr => instr.MatchLdarg0(),
                instr => instr.MatchCallvirt<Player>("get_Inventory"),
                instr => instr.MatchLdfld<PlayerInventory>("DreamDash")))
                throw new HookHelper.HookException(il, "Unable to find check for `Player.Inventory.DreamDash` to modify.");
            
            cursor.EmitLdarg0();
            cursor.EmitLdarg1();
            cursor.EmitDelegate(DetermineInventoryCheckOverride);
            cursor.EmitOr();
        }

        private static void IL_Player_DashCoroutine(ILContext il)
        {
            ILCursor cursor = new(il);
            
            /*
             * IL_021c: ldloc.1
             * IL_021d: callvirt instance valuetype Celeste.PlayerInventory Celeste.Player::get_Inventory()
             * IL_0222: ldfld bool Celeste.PlayerInventory::DreamDash
             */
            if (!cursor.TryGotoNextBestFit(MoveType.After,
                instr => instr.MatchLdloc1(),
                instr => instr.MatchCallvirt<Player>("get_Inventory"),
                instr => instr.MatchLdfld<PlayerInventory>("DreamDash")))
                throw new HookHelper.HookException(il, "Unable to find check for `Player.Inventory.DreamDash` to modify.");
            
            cursor.EmitLdloc1();
            cursor.EmitCall(typeof(Vector2).GetProperty("UnitY", HookHelper.Bind.PublicStatic)!.GetGetMethod()!);
            cursor.EmitDelegate(DetermineInventoryCheckOverride);
            cursor.EmitOr();
        }

        private static bool DetermineInventoryCheckOverride(Player player, Vector2 dir)
            => player.CollideFirst<DreamBlock>(player.Position + dir) is DreamBlockDummy { CanDashThrough: true, ignoreInventory: true };

        #endregion
    }

    private DreamBlockDummy dummy;
    private readonly bool dummyBelow;
    private readonly bool dummyIgnoreInventory;

    public DreamLockBlock(
        EntityID id, Vector2 position,
        string spritePath,
        string unlockSfx, bool stepMusicProgress,
        OpeningSettings openingSettings,
        bool dummyBelow, bool dummyIgnoreInventory)
        : base(id, position, spritePath, unlockSfx, stepMusicProgress, openingSettings, defaultUnlockSfx: aonHelperSFX.game_lockblocks_dreamlockblock_key_unlock)
    {
        SurfaceSoundIndex = SurfaceIndex.DreamBlockInactive;

        this.dummyBelow = dummyBelow;
        this.dummyIgnoreInventory = dummyIgnoreInventory;
    }

    public DreamLockBlock(EntityData data, Vector2 offset, EntityID id)
        : this(id, data.Position + offset,
            data.String("spritePath"),
            data.String("unlockSfx"), data.Bool("stepMusicProgress"),
            OpeningSettings.From(data.Bool("useVanillaKeys", true), data.String("dzhakeHelperKeySettings")),
            data.Bool("dummyBelow"), data.Bool("dummyIgnoreInventory", true))
    { }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        Scene.Add(dummy = new DreamBlockDummy(Position, this, dummyBelow, dummyIgnoreInventory));
        Depth = dummy.Depth - 1;

        if (aonHelperModule.Session.UnlockedDreamLockBlocks.Contains(ID))
            RemoveSelf();
    }

    #region TryOpen

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected override void TryOpen_DzhakeHelperLoaded(Player player, Follower fol)
    {
        dummy.Collidable = false;

        base.TryOpen_DzhakeHelperLoaded(player, fol);

        dummy.Collidable = true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    protected override void TryOpen_DzhakeHelperUnloaded(Player player, Follower fol)
    {
        dummy.Collidable = false;

        base.TryOpen_DzhakeHelperUnloaded(player, fol);

        dummy.Collidable = true;
    }

    #endregion
    
    #region UnlockRoutine

    protected override void RegisterUnlocked()
    {
        UnlockingRegistered = true;
        aonHelperModule.Session.UnlockedDreamLockBlocks.Add(ID);
    }

    protected override void Open()
    {
        base.Open();

        dummy.Add(new Coroutine(dummy.DummyUnlockRoutine()));
        SurfaceSoundIndex = SurfaceIndex.DreamBlockActive;
    }

    #endregion
}