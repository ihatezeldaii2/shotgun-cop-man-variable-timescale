using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using com.ihatezeldaii2.variabletimescale;
using HarmonyLib;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace AccessibilityTimeScale200;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    internal static ConfigEntry<int> MaxTimescaleConfig;

    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

        MaxTimescaleConfig = Config.Bind(
            "General",
            "maxTimescale",
            200,
            "Maximum accessibility timescale's slider");

        if (MaxTimescaleConfig.Value <= 0)
        {
            Logger.LogWarning($"MaxTimescale is less zero... change to default 200");
            MaxTimescaleConfig.Value = 200;
        }


        Harmony.CreateAndPatchAll(typeof(Patcher));
    }
}

public class Patcher
{
    private static readonly FieldInfo CurValueField =
        AccessTools.Field(typeof(GameOption), "curValue");
    private static readonly FieldInfo SaveStringField =
        AccessTools.Field(typeof(GameOption), "saveString");
    private static readonly MethodInfo FinishedChangingValueMethod =
        AccessTools.Method(typeof(GameOption), "FinishedChangingValue");
    private static readonly FieldInfo SliderInside =
        AccessTools.Field(typeof(GameOption), "sliderInside");
    private static readonly FieldInfo SliderInsideMeasurePoint =
        AccessTools.Field(typeof(GameOption), "sliderInsideMeasurePoint");

    private static readonly FieldInfo DisplayOption =
        AccessTools.Field(typeof(GameOption), "displayOption");

    [HarmonyPatch(typeof(GameOption), "OnArrowKey")]
    [HarmonyPrefix]
    private static bool OnArrowKeyPrefix(GameOption __instance, int rightMultiplier)
    {
        var saveString = SaveStringField?.GetValue(__instance) as string;
        if (saveString != "AccessibilityTimescale")
            return true;

        var max = Plugin.MaxTimescaleConfig?.Value ?? 200;

        var current = (int)CurValueField?.GetValue(__instance);
        current = Mathf.Clamp(current + rightMultiplier, 0, max);
        CurValueField?.SetValue(__instance, current);

        FinishedChangingValueMethod?.Invoke(__instance, null);

        return false;
    }

    [HarmonyPatch(typeof(GameOption), "OnClick")]
    [HarmonyPrefix]
    private static bool OnClickPrefix(GameOption __instance)
    {
        var saveString = SaveStringField?.GetValue(__instance) as string;
        if (saveString != "AccessibilityTimescale")
            return true;

        var max = Plugin.MaxTimescaleConfig?.Value ?? 200;

        var current = (int)CurValueField?.GetValue(__instance);
        if (RootScript.lastInputWasKeyboardNotMouse)
        {
            if (current >= max)
                current = 0;
            else
                current = Mathf.RoundToInt(Mathf.Repeat((float)(current + 10), (float)max + 1f) / 10f) * 10;
        }
        else
        {
            if (SliderInside?.GetValue(__instance) is Transform sliderInside &&
                SliderInsideMeasurePoint?.GetValue(__instance) is Transform sliderInsideMeasurePoint)
                current = Mathf.RoundToInt(Mathf.Clamp((Input.mousePosition.x - sliderInside.position.x) / (sliderInsideMeasurePoint.position.x - sliderInside.position.x) * (float)max, 0f, (float)max));
        }

        CurValueField?.SetValue(__instance, current);

        FinishedChangingValueMethod?.Invoke(__instance, null);

        return false;
    }

    [HarmonyPatch(typeof(GameOption), "RefreshVisuals")]
    [HarmonyPrefix]
    private static bool RefreshVisualsPrefix(GameOption __instance)
    {
        var saveString = SaveStringField?.GetValue(__instance) as string;
        if (saveString != "AccessibilityTimescale")
            return true;

        var max = Plugin.MaxTimescaleConfig?.Value ?? 200;

        var current = (int)CurValueField?.GetValue(__instance);
        if (DisplayOption?.GetValue(__instance) is TextMeshProUGUI displayOption)
            displayOption.text = current.ToString() + "%";
        if (SliderInside?.GetValue(__instance) is Transform sliderInside)
            sliderInside.localScale = new Vector3((float)current / (float)max, 1f, 1f);

        return false;
    }
}
