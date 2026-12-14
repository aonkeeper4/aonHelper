namespace Celeste.Mod.aonHelper;

public static class aonHelperCommands
{
    private const string CommandPrefix = "aonHelper";

    [Command($"{CommandPrefix}.edit_curve_wipe", help: "Opens the curve wipe editor for this map or the map with the given SID, if specified.")]
    public static void TestCurveWipe(string sid = null)
    {
        // todo
        Engine.Commands.Log("Work in progress!");
    }
}
