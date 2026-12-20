using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using UnityEngine;
using Il2CppArray = Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DeerSkinClothing;

/// <summary>
/// Раздел Assembler — превращает префаб-донор TFTFT в готовый предмет: статы из таблицы Specs,
/// материал модели, порог износа, ремонт, разборка, доступность на любой сложности и ссылка на руки.
/// Тексты, чертежи, значки и покраска рук живут в своих разделах: здесь только предмет.
///
/// Доноры грузятся асинхронно: первые попытки после старта возвращают null, поэтому EnsureBuilt
/// вызывается из OnUpdate повторно. Признак «сделано» — Spec в списке Built и строка «DSC …: готов» в логе.
/// </summary>
static class Items
{
    /// <summary>Образец ремонта и разборки: у штанов из оленьей кожи уже правильные «шкура + кишки»,
    /// так не надо угадывать, как игра называет оленью шкуру.</summary>
    const string MaterialPrototype = "GEAR_DeerSkinPants";

    internal static readonly List<Spec> Built = new();
    static readonly Dictionary<string, GearItem> s_Live = new();
    static int s_Tries;

    internal static bool IsBuilt(string key) => Built.Exists(b => b.Key == key);

    /// <summary>Живой компонент вещи: после выгрузки ассетов игры он обнуляется — тогда сборка повторяется.</summary>
    internal static GearItem Live(string key) => s_Live.TryGetValue(key, out var gi) && gi != null ? gi : null;

    public static void EnsureBuilt()
    {
        s_Tries++;
        foreach (var s in Specs.All)
        {
            if (Live(s.Key) != null) continue;
            try { Build(s); }
            catch (Exception ex) { Core.Log.Error($"DSC {s.Key}: сборка упала: {ex}"); }
        }

        // Чертежи собираются, когда у игры уже есть свои образцы: повторяем, пока не готовы все.
        if (Built.Count > 0 && Blueprints.Count < Built.Count) Blueprints.Ensure(BlueprintManager.Instance);
    }

    static void Build(Spec s)
    {
        var rebuild = IsBuilt(s.Key); // уже собирали: ассеты игры выгрузились — применяем заново
        var go = Core.LoadGo(s.Key);
        if (go == null)
        {
            if (s_Tries == 1 || s_Tries % 30 == 0)
                Core.Log.Warning($"DSC {s.Key}: префаб донора ещё не загружен (нужен TFTFT), ждём");
            return;
        }

        var gi = go.GetComponent<GearItem>();
        if (gi == null || gi.m_GearItemData == null)
        {
            gi = AssembleFromVanilla(s, go);
            if (gi == null) return;
        }
        else Apply(s, gi); // после выгрузки ассетов цифры и компоненты сбрасываются к ванильным — применяем снова

        s_Live[s.Key] = gi;
        if (!IsBuilt(s.Key)) Built.Add(s);
        Blueprints.Repoint(s.Key, gi); // чертёж держит ссылку на компонент ассета — направляем на живой
        Core.Log.Msg($"DSC {s.Key}: готов ({gi.DisplayName}); тепло {s.Warmth:0.##}, ветер {s.Wind:0.##}, " +
                     $"влага {s.Water * 100:0}%, прочность {s.MaxHp:0}, вес {s.WeightKg:0.##} кг, " +
                     $"ремонт {s.RepairMinutes} мин (+{s.RepairPercent}%), разборка {s.HarvestMinutes} мин" +
                     (rebuild ? " — достроил после выгрузки ассетов" : ""));
    }

    /// <summary>Цифры таблицы на уже собранный предмет донора.</summary>
    static void Apply(Spec s, GearItem gi)
    {
        var data = gi.m_GearItemData;
        FillData(s, data);
        Icons.SetGridIcon(s, data);

        var ci = gi.GetComponent<ClothingItem>();
        if (ci == null)
        {
            Core.Log.Warning($"DSC {s.Key}: у донора нет ClothingItem — слота и характеристик не будет");
            return;
        }

        Pipeline(s, gi, ci);
    }

    /// <summary>Конвейер сборки: девять шагов, одинаковых у готового донора и у запасного пути.
    /// Аудит 13.12: `Apply` и `AssembleFromVanilla` держали копию этих шагов, и правка одного пути
    /// не доходила до второго. Шаги друг от друга не зависят — нужны только живой `gi` и его `ClothingItem`.</summary>
    static void Pipeline(Spec s, GearItem gi, ClothingItem ci)
    {
        AllowEverywhere(gi.gameObject, s);
        SetModelTextures(gi, s);
        FitDropCollider(gi, s);
        SyncSlot(ci, s);
        SetClothing(ci, s);
        SetRepair(gi, s);
        SetHarvest(gi, s);
        SetFps(ci, s);
        ConsoleGear.Register(s.Key);
    }

    /// <summary>Цифры таблицы в данные предмета — общий путь для готового донора и запасного.</summary>
    static void FillData(Spec s, GearItemData data)
    {
        data.m_BaseWeight = ItemWeight.FromKilograms(s.WeightKg);
        data.m_MaxHP = s.MaxHp;
        data.m_DailyHPDecay = s.DailyDecay;
        var blendStart = DamageStart(s);
        data.m_DamageBlendStartPercent = blendStart;
        Core.Log.Msg($"DSC {s.Key}: порог износа модели {blendStart:0.##}");
        data.m_LocalizedName = Texts.Loc(s.NameKey);
        data.m_LocalizedDescription = Texts.Loc(s.DescKey);
    }

    /// <summary>Донор оказался только моделями (без GearItemData): компоненты — копией ванильной вещи
    /// того же слота. На практике у TFTFT данные есть, это запасной путь.</summary>
    static GearItem AssembleFromVanilla(Spec s, GameObject go)
    {
        var donor = Core.LoadGo(s.SlotDonor);
        var dGi = donor?.GetComponent<GearItem>();
        var dCi = donor?.GetComponent<ClothingItem>();
        var dIns = donor?.GetComponent<Inspect>();
        if (dGi == null || dCi == null)
        {
            Core.Log.Warning($"DSC {s.Key}: нет ванильного донора слота {s.SlotDonor}");
            return null;
        }

        var data = UnityEngine.Object.Instantiate(dGi.m_GearItemData);
        data.name = "GearItemData_" + s.Noun;
        FillData(s, data);
        Icons.SetGridIcon(s, data);
        UnityEngine.Object.DontDestroyOnLoad(data);

        var gi = go.AddComponent<GearItem>();
        Core.Copy(dGi, gi);
        gi.m_GearItemData = data;
        gi.m_MeshRenderers = new Il2CppArray.Il2CppReferenceArray<MeshRenderer>(go.GetComponentsInChildren<MeshRenderer>(true));
        gi.m_SkinnedMeshRenderers = new Il2CppArray.Il2CppReferenceArray<SkinnedMeshRenderer>(0);

        var ci = go.AddComponent<ClothingItem>();
        Core.Copy(dCi, ci);
        ci.m_GearItem = gi;
        gi.m_ClothingItem = ci;

        // `Inspect` — часть создания компонентов: у донора-модели его нет вовсе. Порядок к шагам конвейера
        // не важен: `Inspect` только получает ссылки на узлы префаба.
        if (dIns != null)
        {
            var ins = go.AddComponent<Inspect>();
            Core.Copy(dIns, ins);
            ins.m_NormalMesh = go.transform.Find("Mesh")?.gameObject;
            ins.m_InspectModeMesh = go.transform.Find("MeshInspectMode")?.gameObject;
            gi.m_Inspect = ins;
        }

        Pipeline(s, gi, ci);
        Core.Log.Warning($"DSC {s.Key}: донор без данных, собран копией {s.SlotDonor} (сохранение может не найти вещь)");
        return gi;
    }

    /// <summary>Предметы доступны на любой сложности: если на префабе висит выключатель `DisableObjectForXPMode`,
    /// снимаем его запреты (иначе вещи нет в «Зимнем» режиме и т. п.).</summary>
    static void AllowEverywhere(GameObject go, Spec s)
    {
        foreach (var off in go.GetComponentsInChildren<DisableObjectForXPMode>(true))
        {
            var n = off.m_XPModesToDisable == null ? 0 : off.m_XPModesToDisable.Count;
            off.m_XPModesToDisable = new Il2CppSystem.Collections.Generic.List<ExperienceModeType>();
            off.m_HandleStoryModesSeparately = false;
            if (n > 0) Core.Log.Msg($"DSC {s.Key}: снят запрет по сложности ({n} режим(ов))");
        }
    }

    /// <summary>Модель на земле и в осмотре. Свои текстуры ставим только там, где они есть (варежки):
    /// материал клонируется, чтобы не менять общий материал игры. `_blend_amt` не пишем — его
    /// выставляет игра по состоянию вещи (уже случалось: целый жилет показывал износ 0.85).</summary>
    static void SetModelTextures(GearItem gi, Spec s)
    {
        if (s.ModelTex == null) return;
        var main = Tex.Get(s.ModelTex);
        if (main == null)
        {
            Core.Log.Warning($"DSC {s.Key}: нет встроенной текстуры модели {s.ModelTex}");
            return;
        }

        var dmg = Tex.Get(s.ModelTex + "_dmg");
        var blend = Tex.Get(s.ModelTex + "_blend");
        var n = 0;
        foreach (var r in gi.GetComponentsInChildren<Renderer>(true))
        {
            var src = r.sharedMaterial;
            if (src == null) continue;
            var m = new Material(src) { name = src.name + "_DSC_Model" };
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", main);
            if (dmg != null && m.HasProperty("_dmg_texture")) m.SetTexture("_dmg_texture", dmg);
            if (blend != null && m.HasProperty("_blendmap")) m.SetTexture("_blendmap", blend);
            r.sharedMaterial = m;
            n++;
        }
        Core.Log.Msg($"DSC {s.Key}: текстуры модели {s.ModelTex} поставлены на {n} меш(ей)");
    }

    /// <summary>Коллайдер модели на земле. У недоделанных доноров TFTFT он по высоте больше модели (0,3)
    /// и центрирован по корню — значит его низ ниже меша. Перенос вещи в режиме обустройства ставит
    /// низ коллайдера на землю, и модель висит в воздухе. Подгоняем коллайдер под меш: низ коллайдера
    /// совпадает с низом модели.</summary>
    static void FitDropCollider(GearItem gi, Spec s)
    {
        foreach (var r in gi.GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject.name != "Mesh") continue;
            var bc = r.GetComponent<BoxCollider>();
            if (bc == null)
            {
                foreach (var c in r.GetComponents<Component>())
                    if (c != null && c.GetType().Name.Contains("Collider"))
                        Core.Log.Msg($"DSC {s.Key}: коллайдер модели {c.GetType().FullName} — не BoxCollider, не трогаю");
                continue;
            }

            var lb = r.localBounds;
            var oldCenter = bc.center;
            var oldSize = bc.size;
            bc.center = lb.center;
            bc.size = lb.size;
            Core.Log.Msg($"DSC {s.Key}: коллайдер модели center " +
                         $"({oldCenter.x:0.###}, {oldCenter.y:0.###}, {oldCenter.z:0.###}) → " +
                         $"({lb.center.x:0.###}, {lb.center.y:0.###}, {lb.center.z:0.###}), size " +
                         $"({oldSize.x:0.###}, {oldSize.y:0.###}, {oldSize.z:0.###}) → " +
                         $"({lb.size.x:0.###}, {lb.size.y:0.###}, {lb.size.z:0.###})");
        }
    }

    /// <summary>Порог, с которого на модели проявляется износ (`m_DamageBlendStartPercent`). У ванили 0.8,    /// у недоделанных доноров TFTFT остался 1 — поэтому повреждения были видны на целой вещи.
    /// Берём у ванильной вещи того же слота.</summary>
    static float DamageStart(Spec s)
    {
        var donor = Core.LoadGo(s.SlotDonor)?.GetComponent<GearItem>()?.m_GearItemData;
        var p = donor == null ? 0f : donor.m_DamageBlendStartPercent;
        if (p <= 0f || p >= 1f) p = 0.8f;
        return p;
    }

    /// <summary>Слот, слои, кукла: у недоделанного донора часть этих полей может быть пустой.</summary>
    static void SyncSlot(ClothingItem ci, Spec s)
    {
        var dci = Core.LoadGo(s.SlotDonor)?.GetComponent<ClothingItem>();
        if (dci != null)
        {
            ci.m_Region = dci.m_Region;
            ci.m_MinLayer = dci.m_MinLayer;
            ci.m_MaxLayer = dci.m_MaxLayer;
        }
        if (string.IsNullOrEmpty(ci.m_PaperDollTextureName)) ci.m_PaperDollTextureName = s.Doll;
        if (string.IsNullOrEmpty(ci.m_PaperDollBlendmapName)) ci.m_PaperDollBlendmapName = s.Doll + "_blend";
    }

    static void SetClothing(ClothingItem ci, Spec s)
    {
        ci.m_Warmth = s.Warmth;
        ci.m_Windproof = s.Wind;
        ci.m_Waterproofness = s.Water;
        ci.m_Toughness = s.Toughness;
        ci.m_SprintBarReductionPercent = s.Sprint;
        ci.m_WarmthWhenWet = s.WarmthWhenWet;
        ci.m_FreezePercentPerHour = s.FreezePerHour;
        ci.m_DryPercentPerHour = s.DryPerHour;
        ci.m_DryPercentPerHourNoFire = s.DryNoFirePerHour;
        ci.m_DailyHPDecayWhenWornInside = s.DecayInside;
        ci.m_DailyHPDecayWhenWornOutside = s.DecayOutside;
        Core.Log.Msg($"DSC {s.Key}: штраф бега в поле {ci.m_SprintBarReductionPercent:0.##} (плюс = штраф)");
    }

    /// <summary>Компонент на вещи и его образец: своего компонента нет — он создаётся и заполняется копией с
    /// образца `GEAR_DeerSkinPants` (у него уже правильные «шкура + кишки» и нужные поля). Аудит 13.12: `SetRepair`
    /// и `SetHarvest` держали эти шаги дважды — правка одного не доходила до второго.
    /// Образец отдаём наружу всегда: `Core.Copy` нарочно **не** копирует ссылки внутрь чужого префаба, поэтому
    /// списки вещей (`m_RequiredGear`) живого компонента неполные — их берут у образца.
    /// `link` привязывает созданный компонент к вещи (`gi.m_Repairable` / `gi.m_Harvest`).</summary>
    static T WithPrototype<T>(GearItem gi, Spec s, string what, Action<T> link, out T proto) where T : Component
    {
        proto = Core.LoadGo(MaterialPrototype)?.GetComponent<T>();
        if (proto == null)
        {
            Core.Once($"DSC {s.Key}: нет образца {what} ({MaterialPrototype})");
            return null;
        }
        var have = gi.GetComponent<T>();
        if (have != null) return have;
        var made = gi.gameObject.AddComponent<T>();
        Core.Copy(proto, made);
        link(made);
        return made;
    }

    /// <summary>Ремонт: время, процент и материалы — из таблицы, сами материалы — с образца
    /// (там `GEAR_LeatherHideDried` и `GEAR_GutDried`), количество шкур/кишок подменяем своим.</summary>
    static void SetRepair(GearItem gi, Spec s)
    {
        var rp = WithPrototype<Repairable>(gi, s, "ремонта", x => { x.m_GearItem = gi; gi.m_Repairable = x; },
            out var proto);
        if (rp == null) return;

        rp.m_DurationMinutes = s.RepairMinutes;
        rp.m_ConditionIncrease = s.RepairPercent;
        if (proto.m_RequiredGear != null)
        {
            rp.m_RequiredGear = SameGear(proto.m_RequiredGear);
            rp.m_RequiredGearUnits = Units(proto.m_RequiredGear, proto.m_RequiredGearUnits,
                name => Specs.IsHide(name) ? s.RepairHide : Specs.IsGut(name) ? s.RepairGut : -1);
        }
        Core.Log.Msg($"DSC {s.Key}: ремонт {s.RepairMinutes} мин, +{s.RepairPercent}%, " +
                     $"материалы {UnitsText(rp.m_RequiredGear, rp.m_RequiredGearUnits)}");
    }

    /// <summary>Разборка: время из таблицы, выход — свой предмет на каждую вещь (с жилета оленья шкура,
    /// с шапки и рукавиц кожа — та же, что дают разобранные кожаные туфли). Образцом остаётся `Harvest`
    /// оленьих штанов: оттуда берутся поля компонента, выход подменяем своим. Кишок в разборке нет.</summary>
    static void SetHarvest(GearItem gi, Spec s)
    {
        var hv = WithPrototype<Harvest>(gi, s, "разборки", x => gi.m_Harvest = x, out _);
        if (hv == null) return;

        hv.m_DurationMinutes = s.HarvestMinutes;

        var yieldGi = Core.LoadGo(s.HarvestGear)?.GetComponent<GearItem>();
        if (yieldGi != null)
        {
            hv.m_YieldGear = new Il2CppArray.Il2CppReferenceArray<GearItem>(new[] { yieldGi });
            hv.m_YieldGearUnits = new Il2CppArray.Il2CppStructArray<int>(new[] { s.HarvestCount });
        }
        else
        {
            Core.Once($"DSC {s.Key}: предмет разборки {s.HarvestGear} не загрузился — остаётся образец " +
                      UnitsText(hv.m_YieldGear, hv.m_YieldGearUnits));
        }
        Core.Log.Msg($"DSC {s.Key}: разборка {s.HarvestMinutes} мин, выход {UnitsText(hv.m_YieldGear, hv.m_YieldGearUnits)}");
    }

    static Il2CppArray.Il2CppReferenceArray<GearItem> SameGear(Il2CppArray.Il2CppReferenceArray<GearItem> src)
    {
        if (src == null) return null;
        var arr = new Il2CppArray.Il2CppReferenceArray<GearItem>(src.Length);
        for (var i = 0; i < src.Length; i++) arr[i] = src[i];
        return arr;
    }

    /// <summary>Пересчёт количеств по именам вещей образца: шкура и кишки считаем по таблице,
    /// остальное (если у образца вдруг есть) оставляем как у образца (-1).</summary>
    static Il2CppArray.Il2CppStructArray<int> Units(Il2CppArray.Il2CppReferenceArray<GearItem> gears,
        Il2CppArray.Il2CppStructArray<int> proto, Func<string, int> count)
    {
        if (gears == null) return null;
        var units = new int[gears.Length];
        for (var i = 0; i < gears.Length; i++)
        {
            var name = gears[i]?.name;
            var n = name == null ? -1 : count(name);
            units[i] = n >= 0 ? n : (proto != null && i < proto.Length ? proto[i] : 1);
        }
        return new Il2CppArray.Il2CppStructArray<int>(units);
    }

    static string UnitsText(Il2CppArray.Il2CppReferenceArray<GearItem> gears, Il2CppArray.Il2CppStructArray<int> units)
    {
        if (gears == null || gears.Length == 0) return "нет";
        var parts = new List<string>();
        for (var i = 0; i < gears.Length; i++)
            parts.Add($"{gears[i]?.name ?? "?"} x{(units != null && i < units.Length ? units[i] : -1)}");
        return string.Join(", ", parts);
    }

    /// <summary>Руки от первого лица: ссылку на модель берём у ванильного донора (`AssetReference` без GUID
    /// не собрать), а красит их раздел Hands своими текстурами.</summary>
    static void SetFps(ClothingItem ci, Spec s)
    {
        if (s.FpsDonors == null || s.FpsTex == null) return;
        foreach (var key in s.FpsDonors)
        {
            var dci = Core.LoadGo(key)?.GetComponent<ClothingItem>();
            var male = dci?.m_FirstPersonPrefabMale;
            if (male == null || string.IsNullOrEmpty(male.AssetGUID)) continue;
            ci.m_FirstPersonPrefabMale = male;
            var female = dci.m_FirstPersonPrefabFemale;
            if (female != null && !string.IsNullOrEmpty(female.AssetGUID)) ci.m_FirstPersonPrefabFemale = female;
            Core.Log.Msg($"DSC {s.Key}: руки от {key} (GUID {male.AssetGUID}), текстуры {s.FpsTex}");
            return;
        }
        Core.Log.Warning($"DSC {s.Key}: ни у одного донора рук нет ссылки на модель ({string.Join(", ", s.FpsDonors)})");
    }
}
