using System;
using System.Text;
using HarmonyLib;
using Il2Cpp;
using Il2CppArray = Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DeerSkinClothing;

/// <summary>
/// Кукла в меню одежды: наш жилет закрывает варежки.
///
/// Механика игры (прочитана по коду 2026-12-07, `ClothingSlot.CheckForChangeLayer`,
/// панель `Panel_Clothing`): глубина слоя куклы берётся из префаба панели. Торс — четыре слота
/// Base 21 / Mid 22 / Top 26 / Top2 27, кисти — 25. Для «толстых» рукавиц игра поднимает кисти
/// до `m_HandsRaisedLayer` = 35, если имя надетой вещи есть в `m_HandItemsToRaiseLayer`
/// (SkiGloves, RabbitSkinMittens, WorkGloves, Gauntlets, DeerSkinGloves). Тонкие перчатки остаются
/// на 25 и уходят под верхний слой торса — так и задумано в ванили.
///
/// Правило мода (схема STRELOK, 2026-12-07): пока наш жилет — самый верхний занятый слой торса,
/// кисти должны быть поверх жилета в любом случае. Поэтому ровно в этом состоянии ставим кистям
/// ванильное «поднятое» значение; иначе возвращаем игре её же число (25 или 35 по её списку).
/// Слои самого жилета, других вещей и слотов торса не меняются.
/// </summary>
static class DollHands
{
    const int HandsRegion = 3;
    const int TorsoRegion = 4;
    const string OurDoll = "DeerSkinCoat";

    static string s_Key;    // последнее состояние: пишем строку только при смене
    static string s_Dump;   // последний снимок слотов

    [HarmonyPatch(typeof(Panel_Clothing), "RefreshVisuals")]
    static class RefreshVisualsPatch
    {
        static void Postfix(Panel_Clothing __instance) => Apply(__instance);
    }

    internal static void Apply(Panel_Clothing panel)
    {
        if (panel == null) return;
        Il2CppArray.Il2CppArrayBase<ClothingSlot> slots;
        try { slots = panel.GetComponentsInChildren<ClothingSlot>(true); }
        catch { return; }
        if (slots == null || slots.Length == 0) return;

        ClothingSlot hands = null;
        var ourTop = int.MinValue;
        var otherTop = int.MinValue;
        var dump = new StringBuilder();

        for (var i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;
            var region = (int)slot.GetClothingRegion();
            if (region != HandsRegion && region != TorsoRegion) continue;

            var gear = slot.m_GearItem;
            var name = gear == null ? null : GearName(gear);
            var depth = SlotDepth(slot);

            if (region == HandsRegion) { hands = slot; dump.Append($" кисти={name ?? "пусто"}/d{depth}"); continue; }
            dump.Append($" торс{depth}={name ?? "пусто"}");
            if (name == null) continue;
            if (IsOurs(gear)) { if (depth > ourTop) ourTop = depth; }
            else if (depth > otherTop) otherTop = depth;
        }

        if (dump.Length > 0 && s_Dump != dump.ToString())
            Core.Log.Msg("DSC кукла слои:" + (s_Dump = dump.ToString()));

        if (hands == null) return;
        var vestOnTop = ourTop != int.MinValue && ourTop >= otherTop;
        var want = vestOnTop ? RaisedLayer(panel) : GameLayer(panel, hands.m_GearItem);
        var now = SlotDepth(hands);
        if (want <= 0 || now == want) return;

        try
        {
            hands.UpdatePaperDollTextureLayer(want);
            var key = $"DSC кукла: жилет {(vestOnTop ? "сверху" : "не сверху")}, слой кистей {now} -> {want}";
            if (s_Key != key) Core.Log.Msg(s_Key = key);
        }
        catch (Exception ex)
        {
            Core.Once("DSC кукла: слой кистей не выставлен — " + ex.Message);
        }
    }

    /// <summary>Число, которое игра сама ставит кистям: 35 для вещей из списка «поднять», иначе 25.</summary>
    static int GameLayer(Panel_Clothing panel, GearItem gear)
    {
        var normal = panel.m_HandsNormalLayer;
        var raised = RaisedLayer(panel);
        var name = gear == null ? null : GearName(gear);
        var list = panel.m_HandItemsToRaiseLayer;
        if (name != null && list != null)
            for (var i = 0; i < list.Count; i++)
                if (list[i] == name) return raised;
        return normal;
    }

    static int RaisedLayer(Panel_Clothing panel)
    {
        var raised = panel.m_HandsRaisedLayer;   // 35 в префабе
        return raised > 0 ? raised : panel.m_HandsNormalLayer;
    }

    static int SlotDepth(ClothingSlot slot)
    {
        try { return slot.GetPaperDollTextureLayer(); }
        catch { return 0; }
    }

    static bool IsOurs(GearItem gear)
    {
        if (Specs.Find(GearName(gear))?.Key == "GEAR_DeerSkinCoat") return true;
        var ci = gear.m_ClothingItem;
        var doll = ci == null ? null : ci.m_PaperDollTextureName;
        return doll != null && doll.IndexOf(OurDoll, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static string GearName(GearItem gear)
    {
        try { return gear.name; }
        catch { return null; }
    }
}
