using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;

namespace DeerSkinClothing;

/// <summary>
/// Раздел Texts — названия и описания. У доноров TFTFT данные ссылаются на ключи GAMEPLAY_DeerSkin…,
/// которых в файлах игры нет: в игре на их месте пусто. Подставляем свои строки (таблица — `Loc.cs`)
/// в Localization.Get и подтверждаем существование ключа в Localization.Exists.
/// Первая выдача каждого ключа пишется в лог — по строке «DSC текст …» видно, что раздел сработал.
/// </summary>
static class Texts
{
    /// <summary>Ссылка на текст по ключу: игра сама подтянет строку через патч Localization.Get.</summary>
    internal static LocalizedString Loc(string key) => new LocalizedString { m_LocalizationID = key };

    [HarmonyPatch(typeof(Localization), nameof(Localization.Get))]
    static class Get
    {
        static readonly HashSet<string> s_Served = new();

        static void Postfix(string __0, ref string __result)
        {
            // Через этот патч идёт каждый текст игры: чужой ключ отсекаем сразу (аудит 13.12).
            if (!LocTable.Mine(__0)) return;
            var text = LocTable.Get(__0);
            if (text == null) return;
            __result = text;
            if (s_Served.Add(__0)) Core.Log.Msg($"DSC текст {__0} → «{text}»");
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Exists))]
    static class Exists
    {
        static void Postfix(string __0, ref bool __result)
        {
            if (__result || !LocTable.Mine(__0)) return;
            if (LocTable.Exists(__0)) __result = true;
        }
    }
}
