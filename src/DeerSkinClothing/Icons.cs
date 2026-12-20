using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using UnityEngine;

namespace DeerSkinClothing;

/// <summary>
/// Раздел Icons — значок вещи и предпросмотр (`GearItemCoverflow`). Куклу персонажа
/// (`ClothingSlot.m_PaperDollSlots`, материал `PaperDollDamageBlendMat`) не трогаем: подмена ломала куклу.
///
/// Главный урок прошлой попытки: **материал не подменять**. Игра раздаёт один и тот же материал разным
/// ячейкам (в логе видно одно и то же имя в ячейках #-69688 и #-276374), поэтому любой наш клон, оставленный
/// в ячейке, всплывает у чужой вещи — в рюкзаке получалась «полная мешанина». Теперь ставим только текстуры
/// на тот материал, который игра уже использует, и ничего не держим в кэше.
///
/// У доноров TFTFT в материале пустой `_MainTex` — шейдер рисует белое там, где маска чистая
/// (те самые белые пятна); игра его ещё и обнуляет при показе, поэтому чистую текстуру ставим заново.
/// `_blend_amt` не пишем: его считает игра.
/// </summary>
static class Icons
{
    static readonly HashSet<string> s_Fixes = new();

    [HarmonyPatch(typeof(GearItemCoverflow), nameof(GearItemCoverflow.SetDamageTextures))]
    static class OnDamageTextures
    {
        static void Postfix(GearItemCoverflow __instance) => Paint(__instance);
    }

    [HarmonyPatch(typeof(GearItemCoverflow), nameof(GearItemCoverflow.SetGearItem))]
    static class OnSetGear
    {
        static void Postfix(GearItemCoverflow __instance) => Paint(__instance);
    }

    static void Paint(GearItemCoverflow cf)
    {
        try
        {
            if (cf == null) return;
            var spec = Specs.Find(cf.m_GearItem?.name);
            if (spec == null) return;   // чужую вещь не трогаем вообще

            var mat = cf.m_TextureWithDamageMaterial;
            if (mat == null) return;

            // Чистая текстура: своя (варежки) или игровая из значка (жилет и шапка — своих нет).
            var main = spec.CvrTex != null
                ? Tex.Get(spec.CvrTex)
                : AsTex(cf.m_TextureWithDamage?.mainTexture ?? cf.m_Texture?.mainTexture);
            if (main == null) { Core.Once($"DSC предпросмотр {spec.Key}: нет чистой текстуры"); return; }
            Put(mat, "_MainTex", main, spec, "_main");

            // Своя маска и текстура повреждений — только там, где они у нас есть (варежки).
            if (spec.CvrTex != null)
            {
                Put(mat, DamageName(mat), Tex.Get(spec.CvrTex + "_dmg"), spec, "_dmg");
                if (mat.HasProperty("_blendmap")) Put(mat, "_blendmap", Tex.Get(spec.CvrTex + "_blend"), spec, "_blend");
            }
        }
        catch (Exception ex) { Core.Log.Error("DSC значок вещи: " + ex); }
    }

    /// <summary>Поставить текстуру в материал, если её там ещё нет; строку в лог — один раз на ключ.
    /// Сам материал не копируем и не подменяем: игра делит его между ячейками (урок 16.11).</summary>
    static void Put(Material mat, string prop, Texture2D tex, Spec spec, string tag)
    {
        if (prop == null || tex == null || mat.GetTexture(prop) == (Texture)tex) return;
        mat.SetTexture(prop, tex);
        if (s_Fixes.Add(spec.Key + tag))
            Core.Log.Msg($"DSC предпросмотр {spec.Key}: {prop} ← {tex.name} (материал #{mat.GetInstanceID()})");
    }

    /// <summary>
    /// Иконка в рюкзаке. У иконок TFTFT `ico_GearItem__DeerSkin*` тень не нарисована (замер: 0% тёмных
    /// полупрозрачных пикселей против 6–7% у ванильной одежды), поэтому в данные иконки вещи кладём свою
    /// картинку — та же вещь с мягкой тенью вниз-вправо.
    ///
    /// Патчить `GetInventoryIcon` нельзя: метод виртуальный, Harmony на общей ячейке базового класса
    /// уводит игру в переполнение стека (`0xc00000fd` сразу после загрузки мода, 16.11). Правим данные.
    /// </summary>
    internal static void SetGridIcon(Spec s, GearItemData data)
    {
        try
        {
            var iconData = data?.IconData?.TryCast<GearItemInventoryIconSimpleData>();
            if (iconData == null)
            {
                Core.Once($"DSC иконка рюкзака {s.Key}: данные иконки другого вида — своя тень не поставлена");
                return;
            }
            var own = Tex.Get("ico_GearItem__" + s.Noun);
            if (own == null) return;
            if (iconData.m_Icon == own) return;
            iconData.m_Icon = own;
            if (s_Fixes.Add(s.Key + "_grid"))
                Core.Log.Msg($"DSC иконка рюкзака {s.Key}: своя с тенью ({own.name})");
        }
        catch (Exception ex) { Core.Log.Error("DSC иконка рюкзака: " + ex); }
    }

    /// <summary>Имя свойства «повреждённой» текстуры: в UI-шейдере `_DamageTex`, в шейдере модели `_dmg_texture`.</summary>
    static string DamageName(Material m) =>
        m.HasProperty("_DamageTex") ? "_DamageTex" : m.HasProperty("_dmg_texture") ? "_dmg_texture" : null;

    static Texture2D AsTex(Texture t) => t == null ? null : t.TryCast<Texture2D>();
}
