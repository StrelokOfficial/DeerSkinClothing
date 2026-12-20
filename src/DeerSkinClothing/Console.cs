using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;

namespace DeerSkinClothing;

/// <summary>
/// Свои вещи в консоли игры: `add deerskincoat` и `add gear_deerskincoat`, плюс автодополнение.
/// Словарь консоли собирается игрой позже, поэтому регистрация повторяется в постфиксе StoreAutoCompleteGearNames.
/// </summary>
static class ConsoleGear
{
    static readonly List<string> Names = new();

    public static void Register(string gearName)
    {
        if (!Names.Contains(gearName)) Names.Add(gearName);
        Inject();
    }

    static void Inject()
    {
        var dict = ConsoleManager.m_SearchStringToGearNames;
        if (dict == null) return;
        foreach (var n in Names)
        {
            var low = n.ToLowerInvariant();
            var shortName = low.StartsWith("gear_") ? low.Substring(5) : low;
            dict[shortName] = n;
            dict["gear_" + shortName] = n;
        }
    }

    [HarmonyPatch(typeof(ConsoleManager), nameof(ConsoleManager.StoreAutoCompleteGearNames))]
    static class OnStore
    {
        static void Postfix() => Inject();
    }
}
