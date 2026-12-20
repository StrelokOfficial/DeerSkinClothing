using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using UnityEngine;
using Il2CppList = Il2CppSystem.Collections.Generic;

namespace DeerSkinClothing;

/// <summary>
/// Раздел Blueprints — крафт. Чертёж-образец берём у штанов из оленьей кожи (там уже правильные
/// «шкура + кишки»), время и количество пересчитываем по таблице Specs, а иконку отдаём свою из dll.
///
/// `BlueprintManager.m_AllBlueprints` на старте пуст: образцов ещё нет. Поэтому чертежи собираются
/// в момент, когда игра сама просит список (патчи ниже), и повторяются из OnUpdate раз в 2 с,
/// пока не будут готовы все три. Защита от рекурсии — флаг s_Ensure.
/// </summary>
static class Blueprints
{
    const string Prototype = "BLUEPRINT_GEAR_DeerSkinPants_A";
    const string Backup = "BLUEPRINT_GEAR_DeerSkinBoots_A";

    static readonly Dictionary<string, BlueprintData> s_Done = new();
    static readonly Dictionary<string, Texture2D> s_CraftIcons = new();
    static readonly HashSet<string> s_NoPrototype = new();
    static bool s_Ensure;

    internal static int Count => s_Done.Count;

    internal static void Ensure(BlueprintManager mgr)
    {
        var all = mgr?.m_AllBlueprints;
        if (all == null) return;

        if (!s_Ensure)
        {
            s_Ensure = true;
            try
            {
                foreach (var spec in Items.Built)
                {
                    if (s_Done.ContainsKey(spec.Key)) continue;
                    var gi = Items.Live(spec.Key) ?? Core.LoadGo(spec.Key)?.GetComponent<GearItem>();
                    if (gi == null) continue;
                    var bp = Create(spec, gi, all);
                    if (bp != null) s_Done[spec.Key] = bp;
                }
            }
            finally { s_Ensure = false; }
        }

        foreach (var bp in s_Done.Values)
            if (bp != null && !all.Contains(bp)) all.Add(bp);

        // Ассеты игры выгружаются при загрузке сохранения: результат чертежа должен указывать на живой компонент.
        foreach (var spec in Items.Built) Repoint(spec.Key, Items.Live(spec.Key));
    }

    internal static void Repoint(string key, GearItem gi)
    {
        if (gi == null || !s_Done.TryGetValue(key, out var bp) || bp == null) return;
        if (bp.m_CraftedResultGear != gi) bp.m_CraftedResultGear = gi;
    }

    /// <summary>Чертёж: копия образца, результат — наш предмет, требования и время — по таблице.</summary>
    static BlueprintData Create(Spec s, GearItem gi, Il2CppList.List<BlueprintData> all)
    {
        BlueprintData src = null;
        if (all != null)
            foreach (var b in all)
                if (b != null && (b.name == Prototype || (src == null && b.name == Backup))) src = b;
        if (src == null)
        {
            // Список чертежей игры на главном меню пуст: пробуем взять образец напрямую из ассетов.
            src = Core.LoadAsset<BlueprintData>(Prototype) ?? Core.LoadAsset<BlueprintData>(Backup);
            if (src != null) Core.Once($"DSC образец чертежа взят напрямую из ассетов ({src.name})");
            else Core.Once("DSC образец чертежа напрямую из ассетов не грузится — ждём список игры");
        }
        if (src == null)
        {
            if (s_NoPrototype.Add(s.Key))
                Core.Log.Warning($"DSC {s.Key}: чертежа-образца в списке игры ещё нет (в списке {all?.Count ?? 0}), ждём");
            return null;
        }

        var bp = UnityEngine.Object.Instantiate(src);
        bp.name = "BLUEPRINT_" + s.Key;
        bp.m_CraftedResultGear = gi;
        bp.m_CraftedResultCount = 1;
        bp.m_XPModesToDisable = new Il2CppList.List<ExperienceModeType>();
        bp.m_Locked = false;
        bp.m_IgnoreLockInSurvival = true;

        var old = bp.m_RequiredGear;
        if (old != null && old.Length > 0)
        {
            var req = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<BlueprintData.RequiredGearItem>(old.Length);
            var parts = new List<string>();
            for (var i = 0; i < old.Length; i++)
            {
                var item = old[i]?.m_Item;
                var name = item?.name;
                var n = Specs.IsHide(name) ? s.CraftHide : Specs.IsGut(name) ? s.CraftGut : -1;
                req[i] = new BlueprintData.RequiredGearItem { m_Item = item, m_Count = n >= 0 ? n : (old[i]?.m_Count ?? 1) };
                parts.Add($"{name ?? "?"} x{req[i].m_Count}");
            }
            bp.m_RequiredGear = req;
            Core.Log.Msg($"DSC {s.Key}: в чертёж {string.Join(", ", parts)}");
        }

        bp.m_DurationMinutes = CraftMinutes(bp, s.CraftMinutes);
        UnityEngine.Object.DontDestroyOnLoad(bp);
        CraftIconFor(bp.name);   // заранее: в логе видно, какая картинка пойдёт в список крафта
        Core.Log.Msg($"DSC {s.Key}: чертёж {bp.name} готов, {bp.m_DurationMinutes} мин в данных");
        return bp;
    }

    /// <summary>Время из таблицы (колонка «время крафта без множителей») пишется в чертёж как есть:
    /// свой множитель игра применяет сама (на проверенной сложности показывает вдвое меньше —
    /// поэтому в игре 2400 мин данных и есть 20 ч). Делить на него в моде не надо: получится двойное время.</summary>
    static int CraftMinutes(BlueprintData bp, double tableMinutes)
    {
        var stored = (int)Math.Round(tableMinutes);
        if (stored < 1) stored = 1;
        Core.Log.Msg($"DSC время крафта: в чертёж {stored} мин (таблица «без множителей»), " +
                     $"игра покажет около {tableMinutes / 2 / 60:0.##} ч");
        return stored;
    }

    /// <summary>Иконка крафта: своя картинка из dll (белый силуэт — так и выглядят штампы в меню крафта
    /// The Long Dark), запасной вариант — игровая иконка вещи `ico_GearItem__…`.</summary>
    internal static Texture2D CraftIconFor(string blueprintName)
    {
        if (string.IsNullOrEmpty(blueprintName)) return null;
        foreach (var s in Specs.All)
        {
            if (blueprintName != "BLUEPRINT_" + s.Key) continue;
            if (s_CraftIcons.TryGetValue(s.Key, out var tex) && tex != null) return tex;
            // Текстура могла быть выгружена игрой при загрузке забега — берём заново.
            tex = Tex.Get("ico_CraftItem__" + s.Noun) ?? Core.LoadTex("ico_GearItem__" + s.Noun);
            if (tex == null)
            {
                Core.Log.Warning($"DSC {s.Key}: иконка крафта не загрузилась");
                return null;
            }
            s_CraftIcons[s.Key] = tex;
            Core.Log.Msg($"DSC {s.Key}: иконка крафта ← {tex.name}");
            return tex;
        }
        return null;
    }

    // Чертежи нужны в списке игры: добавляем недостающие перед любым запросом списка.
    [HarmonyPatch(typeof(BlueprintManager), nameof(BlueprintManager.GetAllBlueprints))]
    static class OnGetAll { static void Prefix(BlueprintManager __instance) => Ensure(__instance); }

    [HarmonyPatch(typeof(BlueprintManager), nameof(BlueprintManager.GetFilteredBlueprints))]
    static class OnGetFiltered { static void Prefix(BlueprintManager __instance) => Ensure(__instance); }

    [HarmonyPatch(typeof(BlueprintManager), nameof(BlueprintManager.FindBlueprintsForGear))]
    static class OnFindForGear { static void Prefix(BlueprintManager __instance) => Ensure(__instance); }

    /// <summary>Строка списка крафта — **единственное место установки иконки**. Меню не спрашивает
    /// `BlueprintData.GetCraftingIcon()`: оно строит `BlueprintDisplayItem.Setup(чертёж, …)` и кладёт картинку
    /// в `m_Icon`; после сборки строки ставим свою по имени чертежа (одинаково на любой сложности — строки
    /// строятся заново при открытии меню).
    /// Аудит 13.12: рядом жил глобальный хук `UITexture.set_mainTexture` со страховкой «меню поставит иконку
    /// мимо `Setup`», и ради своего же `mainTexture = tex` в нём держался реэнтрант-флаг `s_Busy`. Хук снят:
    /// он трогал каждую текстуру любого `UITexture` в игре, а строки всё равно собираются через `Setup`.</summary>
    [HarmonyPatch(typeof(BlueprintDisplayItem), nameof(BlueprintDisplayItem.Setup))]
    static class OnDisplayItem
    {
        static readonly HashSet<string> s_Shown = new();

        static void Postfix(BlueprintDisplayItem __instance)
        {
            try
            {
                var bp = __instance?.m_BlueprintData;
                var tex = bp == null ? null : CraftIconFor(bp.name);
                if (tex == null) return;
                var ui = __instance.m_Icon;
                if (ui == null) return;
                if (ui.mainTexture != (Texture)tex) ui.mainTexture = tex;   // своя картинка вместо штанов
                if (s_Shown.Add(bp.name))
                    Core.Log.Msg($"DSC меню крафта: {bp.name} → иконка {tex.name}");
            }
            catch (Exception ex) { Core.Log.Error("DSC строка крафта: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(BlueprintData), nameof(BlueprintData.GetCraftingIcon))]
    static class OnCraftingIcon
    {
        static readonly HashSet<string> s_Asked = new();

        static void Postfix(BlueprintData __instance, ref Texture2D __result)
        {
            try
            {
                var tex = __instance == null ? null : CraftIconFor(__instance.name);
                if (tex == null) return;
                __result = tex;
                // Подтверждение подстановки: меню крафта спрашивает иконку — и получает нашу.
                if (s_Asked.Add(__instance.name))
                    Core.Log.Msg($"DSC меню крафта: {__instance.name} → иконка {tex.name}");
            }
            catch (Exception ex) { Core.Log.Error("DSC иконка крафта: " + ex.Message); }
        }
    }
}
