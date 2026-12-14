namespace Celeste.Mod.aonHelper.Entities.Controllers;

[GlobalHelper.GlobalEntity("aonHelper/QuantizeColorgradeController", "global", true)]
[Tracked]
public class QuantizeColorgradeController(
    string affectedColorgrades,
    QuantizeColorgradeController.Options options) : Controller<QuantizeColorgradeController>
{
    private readonly string[] affectedColorgrades = affectedColorgrades.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private readonly bool affectAll = affectedColorgrades.Contains('*');

    public record struct Options(bool Quantize, bool Normalize)
    {
        public static Options From(EntityData data)
        {
            int mode = data.Int("mode"); // legacy
            return new Options(data.Bool("quantize", mode is 0 or 2), data.Bool("normalize", mode is 1 or 2));
        }
    }
    private readonly Options options = options;

    public override bool ControllerActive => base.ControllerActive
        && (affectedColorgrades.Length > 0 || affectAll)
        && (options.Quantize || options.Normalize);
    
    public QuantizeColorgradeController(EntityData data, Vector2 offset)
        : this(data.String("affectedColorgrades", "*"), Options.From(data))
    { }

    private static Options? OptionsFor(MTexture colorgrade)
        => GetControllers(Engine.Scene as Level) is { Length: > 0 } controllers
            ? controllers.FirstOrDefault(c => c.affectAll || c.affectedColorgrades.Contains(colorgrade.AtlasPath))?.options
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

        // todo: we probably don't need to replace this whole thing
        /*
         * IL_0043: ldarg.2
         * IL_0044: ldc.r4 0.0
         * IL_0049: ldc.r4 1.0
         * IL_004e: call float32 Monocle.Calc::Clamp(float32, float32, float32)
         * IL_0053: stsfld float32 Celeste.ColorGrade::percent
         */
        if (!cursor.TryGotoNextBestFit(MoveType.After,
            instr => instr.MatchLdarg2(),
            instr => instr.MatchLdcR4(0f),
            instr => instr.MatchLdcR4(1f),
            instr => instr.MatchCall(typeof(Calc), "Clamp"),
            instr => instr.MatchStsfld(f_ColorGrade_percent)))
            throw new HookHelper.HookException(il, "Unable to find effect percent assignment to insert custom parameter logic after.");

        ILLabel afterNormalBehavior = cursor.DefineLabel();

        cursor.EmitLdsfld(f_ColorGrade_from);
        cursor.EmitLdsfld(f_ColorGrade_to);
        cursor.EmitLdsfld(f_ColorGrade_percent);
        cursor.EmitDelegate(SetCustomParameters);
        cursor.EmitBrtrue(afterNormalBehavior);

        // IL_0186: ret
        cursor.Index = -1;
        if (!cursor.TryGotoPrev(MoveType.Before, instr => instr.MatchRet()))
            throw new HookHelper.HookException(il, "Unable to find return to insert branch before.");

        cursor.MarkLabel(afterNormalBehavior);
        
        return;
        
        static bool SetCustomParameters(MTexture from, MTexture to, float percent)
        {
            if (!ShouldUseCustomEffect())
                return false;
            
            Options? optionsFrom = OptionsFor(from);
            Options? optionsTo = OptionsFor(to);
            float fromQuantization = optionsFrom?.Quantize is true ? 1f : 0f, toQuantization = optionsTo?.Quantize is true ? 1f : 0f;
            float fromNormalization = optionsFrom?.Normalize is true ? 1f : 0f, toNormalization = optionsTo?.Normalize is true ? 1f : 0f;
            
            // shoutouts using statements
            using EffectHelper.ResetGraphicsDeviceOnDispose resetGraphicsDevice = new(Engine.Graphics.GraphicsDevice);
            
            // i heard these were expensive to construct?
            Effect effect = aonHelperGFX.FxQuantizedColorgrade;
            EffectParameterCollection parameters = effect.Parameters;
            EffectTechniqueCollection techniques = effect.Techniques;

            // essentially copy vanilla logic so mhh colorgrade triggers aren't broken
            if (from == to || percent <= 0f)
            {
                Engine.Graphics.GraphicsDevice.SamplerStates[1] = SamplerState.LinearClamp;
                Engine.Graphics.GraphicsDevice.Textures[1] = from.Texture.Texture_Safe;
                resetGraphicsDevice.TrackSlot(1);

                effect.CurrentTechnique = techniques["color_grade_single"];

                parameters["from_quantization"].SetValue(fromQuantization);
                parameters["from_normalization"].SetValue(fromNormalization);
            }
            else if (percent >= 1f)
            {
                Engine.Graphics.GraphicsDevice.SamplerStates[1] = SamplerState.LinearClamp;
                Engine.Graphics.GraphicsDevice.Textures[1] = to.Texture.Texture_Safe;
                resetGraphicsDevice.TrackSlot(1);

                effect.CurrentTechnique = techniques["color_grade_single"];

                parameters["from_quantization"].SetValue(toQuantization);
                parameters["from_normalization"].SetValue(toNormalization);
            }
            else
            {
                Engine.Graphics.GraphicsDevice.SamplerStates[1] = SamplerState.LinearClamp;
                Engine.Graphics.GraphicsDevice.Textures[1] = from.Texture.Texture_Safe;
                Engine.Graphics.GraphicsDevice.SamplerStates[2] = SamplerState.LinearClamp;
                Engine.Graphics.GraphicsDevice.Textures[2] = to.Texture.Texture_Safe;
                resetGraphicsDevice.TrackSlots(1, 2);

                effect.CurrentTechnique = techniques["color_grade_fade"];

                parameters["from_quantization"].SetValue(fromQuantization);
                parameters["from_normalization"].SetValue(fromNormalization);
                parameters["to_quantization"].SetValue(toQuantization);
                parameters["to_normalization"].SetValue(toNormalization);

                parameters["percent"].SetValue(percent);
            }

            return true;
        }
    }

    private delegate Effect orig_ColorGrade_get_Effect();
    private static Effect On_ColorGrade_get_Effect(orig_ColorGrade_get_Effect orig)
        => ShouldUseCustomEffect() ? aonHelperGFX.FxQuantizedColorgrade : orig();

    private static bool ShouldUseCustomEffect()
        => Engine.Scene is Level level
            && TryGetController(level, out _)
            && aonHelperGFX.FxQuantizedColorgrade is { IsDisposed: false };

#endregion
}