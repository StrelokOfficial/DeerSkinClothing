using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;

namespace DeerSkinClothing;

/// <summary>
/// Название предмета по состоянию: «Новый жилет из оленьей кожи», «Изодранные рукавицы…».
/// Логика и диапазоны — как у вещей ЧИСТИЛИЩЕ (`NameByCondition.cs`): пять диапазонов состояния;
/// суффикс как у игры (`New / Decent / Worn / Ragged / Ruined`), слова — из `Loc.cs`:
/// русские согласуются с названием по роду и числу, английские — сами суффиксы.
///
/// `DisplayName` не трогаем: его читают панели отладки и служебные списки, иначе там появляется
/// «Изодранная …». Слово состояния добавляют только варианты *WithCondition и название для инвентаря.
/// </summary>
[HarmonyPatch(typeof(GearItemData), nameof(GearItemData.GetDisplayNameWithCondition))]
static class NameByCondition
{
    // Ключи названий наших вещей: описания в этот список не попадают.
    static readonly HashSet<string> Clothes = BuildKeys();

    static readonly HashSet<string> s_Logged = new();

    static HashSet<string> BuildKeys()
    {
        var set = new HashSet<string>();
        foreach (var s in Specs.All)
            if (!string.IsNullOrEmpty(s.NameKey)) set.Add(s.NameKey);
        return set;
    }

    /// <summary>Название с условием: «Поношенный жилет из оленьей кожи» (русский) или
    /// «Worn Deerskin Vest» (английский). Текст названия — на языке игры из `Loc.cs`.</summary>
    static string For(float normalizedCondition, string baseName)
    {
        if (string.IsNullOrEmpty(baseName)) return null;
        var word = LocTable.Cond(Suffix(normalizedCondition), Gender(baseName));
        if (word == null) return null;
        return word + " " + (LocTable.Russian ? LowerFirst(baseName) : baseName);
    }

    /// <summary>Суффикс состояния по нашим пяти диапазонам: 90–100, 70–89, 40–69, 10–39, 0–9.</summary>
    static string Suffix(float normalized)
    {
        float pct = normalized * 100f;
        if (pct >= 90f) return "New";
        if (pct >= 70f) return "Decent";
        if (pct >= 40f) return "Worn";
        if (pct >= 10f) return "Ragged";
        return "Ruined";
    }

    /// <summary>Род и число — по первому слову названия («Шапка …» — женский, «Рукавицы» — множественное).</summary>
    static char Gender(string name)
    {
        var first = name.Split(' ')[0];
        if (first.EndsWith("ая") || first.EndsWith("яя")) return 'f';
        if (first.EndsWith("ые") || first.EndsWith("ие")) return 'p';
        if (first.EndsWith("ый") || first.EndsWith("ий") || first.EndsWith("ой")) return 'm';
        if (first.EndsWith("ое") || first.EndsWith("ее")) return 'n';
        // Существительное — тоже по первому слову: у наших названий «… из оленьей кожи» хвост
        // всегда «ы», и по нему жилет с шапкой становились множественными.
        if (first.EndsWith("а") || first.EndsWith("я")) return 'f';
        if (first.EndsWith("и") || first.EndsWith("ы")) return 'p';
        if (first.EndsWith("о") || first.EndsWith("е")) return 'n';
        return 'm';
    }

    static string LowerFirst(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return char.ToLowerInvariant(text[0]) + text.Substring(1);
    }

    static void Postfix(GearItemData __instance, float __0, string __1, ref string __result)
    {
        try
        {
            var key = __instance?.m_LocalizedName?.m_LocalizationID;
            if (string.IsNullOrEmpty(key) || !Clothes.Contains(key)) return;
            var name = LocTable.Get(key);
            if (name == null) return;
            var text = For(__0, name);
            if (text == null) return;
            __result = text;
            if (s_Logged.Add(key)) Core.Log.Msg($"DSC NAME {key}: {__0:P0} → {text}");
        }
        catch (System.Exception ex)
        {
            Core.Log.Warning("DSC NAME: " + ex.Message);
        }
    }

    /// <summary>Общая правка названия предмета: подставляем слово состояния, если у нас его ещё нет.</summary>
    internal static void PatchItem(GearItem gi, ref string result, string how)
    {
        try
        {
            if (gi == null) return;
            var key = gi.m_GearItemData?.m_LocalizedName?.m_LocalizationID;
            if (string.IsNullOrEmpty(key) || !Clothes.Contains(key)) return;
            var name = LocTable.Get(key);
            if (name == null) return;
            float cond;
            try { cond = gi.GetNormalizedCondition(); } catch { cond = 1f; }
            var text = For(cond, name);
            if (text == null) return;
            // Пишем в лог каждый путь отдельно: видно, каким инвентарь берёт название.
            if (s_Logged.Add(how + ":" + key))
                Core.Log.Msg($"DSC NAME {how} {key}: '{result}' → '{text}'");
            result = text;
        }
        catch (System.Exception ex)
        {
            Core.Log.Warning("DSC NAME (" + how + "): " + ex.Message);
        }
    }

    /// <summary>Таблица состояний: сюда приходят готовые locID, если игра сама собирает название.</summary>
    internal static void PatchTable(string locId, float normalized, ref string result, string how)
    {
        try
        {
            if (string.IsNullOrEmpty(locId) || !Clothes.Contains(locId)) return;
            var name = LocTable.Get(locId);
            if (name == null) return;
            var text = For(normalized, name);
            if (text == null) return;
            if (s_Logged.Add(how + ":" + locId))
                Core.Log.Msg($"DSC NAME {how} {locId}: '{result}' → '{text}'");
            result = text;
        }
        catch (System.Exception ex)
        {
            Core.Log.Warning("DSC NAME (" + how + "): " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(GearItem), nameof(GearItem.GetDisplayNameForInventoryInterfaces))]
static class ItemNameForInventory
{
    static void Postfix(GearItem __instance, ref string __result) => NameByCondition.PatchItem(__instance, ref __result, "inventory");
}

[HarmonyPatch(typeof(ConditionTable), nameof(ConditionTable.GetDisplayNameWithCondition))]
static class TableName
{
    static void Postfix(string __0, float __2, ref string __result) => NameByCondition.PatchTable(__0, __2, ref __result, "table");
}

[HarmonyPatch(typeof(GearItem), "get_DisplayNameWithCondition")]
static class ItemNameWithCondition
{
    static void Postfix(GearItem __instance, ref string __result) => NameByCondition.PatchItem(__instance, ref __result, "withcond");
}
