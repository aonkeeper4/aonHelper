namespace Celeste.Mod.aonHelper.Entities.Controllers;

[GlobalHelper.GlobalEntity("aonHelper/QuantizeColorgradeController", "global", true)]
[Tracked]
public class QuantizeColorgradeController(
    string affectedColorgrades,
    bool quantize, bool normalize) : Controller<QuantizeColorgradeController>
{
    private readonly string[] affectedColorgrades = affectedColorgrades.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private readonly bool affectAll = affectedColorgrades.Contains('*');

    private readonly bool quantize = quantize, normalize = normalize;

    public override bool ControllerActive => base.ControllerActive
        && (affectedColorgrades.Length > 0 || affectAll)
        && (quantize || normalize);
    
    public QuantizeColorgradeController(EntityData data, Vector2 offset)
        : this(
            data.String("affectedColorgrades", "*"),
            data.Bool("quantize", data.Int("mode") is 0 or 2), data.Bool("normalize", data.Int("mode") is 1 or 2))
    { }

    private static (bool, bool)? OptionsFor(MTexture colorgrade)
        => GetControllers(Engine.Scene as Level) is { Length: > 0 } controllers
            ? controllers.FirstOrDefault(c => c.affectAll || c.affectedColorgrades.Contains(colorgrade.AtlasPath)) is { } controller
                ? (controller.quantize, controller.normalize)
                : null
            : null;
    
    #region Hooks

    // its so funny that this just fucking works

    private static MethodInfo m_ColorGrade_get_Effect = typeof(ColorGrade).GetMethod("get_Effect", HookHelper.Bind.PublicStatic)!;
    private static Hook on_ColorGrade_get_Effect;
    
    [OnLoad]
    internal static void Load()
    {
        IL.Celeste.ColorGrade.Set_MTexture_MTexture_float += IL_ColorGrade_Set;

        HookHelper.HookEnsuringNoInlining(ref on_ColorGrade_get_Effect, m_ColorGrade_get_Effect, On_ColorGrade_get_Effect);
    }

    [OnUnload]
    internal static void Unload()
    {
        IL.Celeste.ColorGrade.Set_MTexture_MTexture_float -= IL_ColorGrade_Set;
        
        HookHelper.DisposeAndSetNull(ref on_ColorGrade_get_Effect);
    }

    private static FieldInfo f_ColorGrade_from = typeof(ColorGrade).GetField("from", HookHelper.Bind.NonPublicStatic)!;
    private static FieldInfo f_ColorGrade_to = typeof(ColorGrade).GetField("to", HookHelper.Bind.NonPublicStatic)!;
    private static FieldInfo f_ColorGrade_percent = typeof(ColorGrade).GetField("percent", HookHelper.Bind.NonPublicStatic)!;

    private static void IL_ColorGrade_Set(ILContext il)
    {
        ILCursor cursor = new(il);
        
        GotoNextSetCurrentTechnique();
        cursor.EmitLdsfld(f_ColorGrade_from);
        cursor.EmitLdsfld(f_ColorGrade_from);
        cursor.EmitLdsfld(f_ColorGrade_percent);
        cursor.EmitDelegate(SetCustomParameters);
        
        GotoNextSetCurrentTechnique();
        cursor.EmitLdsfld(f_ColorGrade_to);
        cursor.EmitLdsfld(f_ColorGrade_to);
        cursor.EmitLdsfld(f_ColorGrade_percent);
        cursor.EmitDelegate(SetCustomParameters);
        
        GotoNextSetCurrentTechnique();
        cursor.EmitLdsfld(f_ColorGrade_from);
        cursor.EmitLdsfld(f_ColorGrade_to);
        cursor.EmitLdsfld(f_ColorGrade_percent);
        cursor.EmitDelegate(SetCustomParameters);
        
        return;

        void GotoNextSetCurrentTechnique()
        {
            // IL_0089: callvirt instance void [FNA]Microsoft.Xna.Framework.Graphics.Effect::set_CurrentTechnique(...)
            if (!cursor.TryGotoNext(MoveType.After, instr => instr.MatchCallvirt<Effect>("set_CurrentTechnique")))
                throw new HookHelper.HookException(il, "Unable to find effect technique assignment to insert custom parameter logic after.");
        }
        
        static void SetCustomParameters(MTexture from, MTexture to, float percent)
        {
            Effect effect = ColorGrade.Effect; // not sure how expensive this is but whatever

            (bool quantize, bool normalize)? optionsFrom = OptionsFor(from);
            (bool quantize, bool normalize)? optionsTo = OptionsFor(to);

            float fromQuantization = optionsFrom?.quantize is true ? 1f : 0f, toQuantization = optionsTo?.quantize is true ? 1f : 0f;
            float fromNormalization = optionsFrom?.normalize is true ? 1f : 0f, toNormalization = optionsTo?.normalize is true ? 1f : 0f;
            effect.Parameters["from_quantization"]?.SetValue(fromQuantization);
            effect.Parameters["to_quantization"]?.SetValue(toQuantization);
            effect.Parameters["from_normalization"]?.SetValue(fromNormalization);
            effect.Parameters["to_normalization"]?.SetValue(toNormalization);

            effect.Parameters["percent"].SetValue(percent); // what?????
        }
    }

    private delegate Effect orig_ColorGrade_get_Effect();
    private static Effect On_ColorGrade_get_Effect(orig_ColorGrade_get_Effect orig)
    {
        if (Engine.Scene is not Level level
            || !TryGetController(level, out _)
            || aonHelperGFX.FxQuantizedColorgrade is not { IsDisposed: false })
            return orig();

        return aonHelperGFX.FxQuantizedColorgrade;
    }
    
    #endregion
}