using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace DropCounter;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "rkmax.dropcounter";
    public const string Name = "DropCounter";
    public const string Version = "1.0.0";

    internal static ManualLogSource Log;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<bool> ShowInventoryButton;
    internal static ConfigEntry<bool> ShowOwnerTag;
    internal static ConfigEntry<bool> ShowNotYoursMessage;

    private Harmony _harmony;

    private void Awake()
    {
        Log = Logger;
        ToggleKey = Config.Bind("General", "ToggleKey", KeyCode.F10, "Shows or hides the drop counter list.");
        ShowInventoryButton = Config.Bind("General", "ShowInventoryButton", true,
            "Draw a 'Drop counter' button in the top-left corner while the inventory is open.");
        ShowOwnerTag = Config.Bind("Ownership", "ShowOwnerTag", true,
            "Append [owner] to the health-bar name of creatures with a rare drop: only kills your game owns advance your counters.");
        ShowNotYoursMessage = Config.Bind("Ownership", "ShowNotYoursMessage", true,
            "Show a center message when a creature with a rare drop dies on another player's game.");
        _harmony = new Harmony(Guid);
        _harmony.PatchAll(typeof(Plugin).Assembly);
    }

    private void Update() => Window.Update();

    private void OnGUI() => Window.OnGUI();

    private void OnDestroy()
    {
        Window.Close();
        _harmony?.UnpatchSelf();
    }
}
