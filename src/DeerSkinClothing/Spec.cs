namespace DeerSkinClothing;

/// <summary>
/// Раздел Spec — единственный источник правды о трёх вещах: ключи, доноры, цифры, тексты.
/// Никакой логики здесь нет, только данные. Цифры — из таблицы «Purgatory Clothing Stats»
/// (лист ХАРАКТЕРИСТИКИ: жилет — строка 13, шапка — 12, варежки — 11; лист НАМОКАНИЕ — там же).
/// Если цифра нужна в коде — берётся отсюда, а не из головы.
/// </summary>
sealed class Spec
{
    // — кто это
    public string Key;                  // GEAR_… — имя префаба-донора TFTFT
    public string Noun;                 // хвост: иконки, подписи в логе
    public string NameKey, DescKey;     // ключи игры GAMEPLAY_… — их и заполняем

    // — откуда берём
    public string SlotDonor;            // ванильная вещь того же слота: слот, слои, порог износа
    public string[] FpsDonors;          // у кого есть модель рук от первого лица
    public string FpsTex;               // база наших текстур для рук (…_FPS), без доноров руки не нужны
    public string CvrTex;               // база наших текстур значка на вкладке одежды (…_CVR)
    public string ModelTex;             // база наших текстур модели (дроп и осмотр)
    public string Doll;                 // имя куклы в игре, если у донора пусто

    // — характеристики (таблица)
    // Внимание: Sprint — это поле игры `m_SprintBarReductionPercent`, где ПЛЮС означает штраф
    // (у ванильных оленьих штанов там +5, проверено по ассету). В таблице штраф записан со знаком минус.
    public float Warmth, Wind, Water, Toughness, Sprint, WeightKg, MaxHp;

    // — износ и намокание (лист НАМОКАНИЕ + лист ПОРЧА)
    public float DailyDecay, FreezePerHour, DryPerHour, DryNoFirePerHour, DecayInside, DecayOutside, WarmthWhenWet;

    // — ремонт и разборка (таблица)
    public int RepairMinutes, RepairPercent, RepairHide, RepairGut;
    public int HarvestMinutes, HarvestCount;
    public string HarvestGear;          // что выходит с разборки: ключ игры. Шкура — …LeatherHideDried,
                                        // кожа — …LeatherDried (та самая, что дают разобранные кожаные туфли)

    // — крафт: минуты из колонки «время крафта без множителей»; в чертёж пишутся как есть,
    //   свой множитель игра применяет сама
    public double CraftMinutes;
    public int CraftHide, CraftGut;

    // — материалы ремонта и крафта: ключи игры. Образец (`GEAR_DeerSkinPants`) просит ровно эти два
    //   (лог 14.12: `материалы GEAR_LeatherHideDried x1, GEAR_GutDried x1`). Раньше «шкура или кишки»
    //   угадывали вхождением «Hide»/«Gut» в имя ассета, причём в двух файлах сразу (аудит 13.12).
    public const string HideGear = "GEAR_LeatherHideDried";
    public const string GutGear = "GEAR_GutDried";
}

/// <summary>Таблица вещей. Одна на весь мод: и сборка, и чертежи, и значки берут данные отсюда.</summary>
static class Specs
{
    public static readonly Spec[] All =
    {
        // Жилет — строка 13 таблицы: 2.5 тепла, 2.5 ветра, 50% влаги, 10 физзащиты, −5 бег, 2.5 кг,
        // прочность 350, крафт 4 шкуры + 4 кишки (20 ч), ремонт 180 мин / 30%, разборка 90 мин / 1 оленья шкура.
        new Spec
        {
            Key = "GEAR_DeerSkinCoat", Noun = "DeerSkinCoat",
            NameKey = "GAMEPLAY_DeerSkinCoat", DescKey = "GAMEPLAY_DeerSkinCoatDescription",
            SlotDonor = "GEAR_BearSkinCoat",
            FpsDonors = new[] { "GEAR_BearSkinCoat", "GEAR_HeavyParka" },
            FpsTex = "CLTH_TOR_DeerSkinCoat_FPS",
            ModelTex = "CLTH_TOR_DeerSkinCoat",   // база текстур меша рук (в Spec, а не строкой в Hands)
            Doll = "CLTH_TOR_DeerSkinCoat",
            Warmth = 2.5f, Wind = 2.5f, Water = 0.50f, Toughness = 10f, Sprint = 5f, WeightKg = 2.5f, MaxHp = 350f,
            DailyDecay = 0.1f, FreezePerHour = 30f, DryPerHour = 25f, DryNoFirePerHour = 10f,
            DecayInside = 0.25f, DecayOutside = 1f, WarmthWhenWet = 1.5f,
            RepairMinutes = 180, RepairPercent = 30, RepairHide = 1, RepairGut = 1,
            HarvestMinutes = 90, HarvestGear = "GEAR_LeatherHideDried", HarvestCount = 1,
            CraftMinutes = 2400, CraftHide = 4, CraftGut = 4,
        },

        // Шапка — строка 12: 1.5 тепла, 2.5 ветра, 60% влаги, 8 физзащиты, 0 бег, 0.5 кг,
        // крафт 1 шкура + 1 кишка (4 ч), ремонт 90 мин / 50%, разборка 20 мин / 1 кожа.
        new Spec
        {
            Key = "GEAR_DeerSkinHat", Noun = "DeerSkinHat",
            NameKey = "GAMEPLAY_DeerSkinHat", DescKey = "GAMEPLAY_DeerSkinHatDescription",
            SlotDonor = "GEAR_WolfSkinHat",
            FpsDonors = null,
            Doll = "CLTH_HED_DeerSkinHat",
            Warmth = 1.5f, Wind = 2.5f, Water = 0.60f, Toughness = 8f, Sprint = 0f, WeightKg = 0.5f, MaxHp = 350f,
            DailyDecay = 0.1f, FreezePerHour = 30f, DryPerHour = 25f, DryNoFirePerHour = 10f,
            DecayInside = 0.25f, DecayOutside = 1f, WarmthWhenWet = 1.5f,
            RepairMinutes = 90, RepairPercent = 50, RepairHide = 1, RepairGut = 1,
            HarvestMinutes = 20, HarvestGear = "GEAR_LeatherDried", HarvestCount = 1,
            CraftMinutes = 480, CraftHide = 1, CraftGut = 1,
        },

        // Варежки — строка 11: 1.5 тепла, 2.5 ветра, 40% влаги, 7 физзащиты, −5 бег, 1 кг,
        // крафт 1 шкура + 2 кишки (6 ч), ремонт 90 мин / 50%, разборка 20 мин / 2 кожи.
        // Свои текстуры: модель (ровная маска вместо шумной игровой), значок и руки.
        new Spec
        {
            Key = "GEAR_DeerSkinGloves", Noun = "DeerSkinGloves",
            NameKey = "GAMEPLAY_DeerSkinGloves", DescKey = "GAMEPLAY_DeerSkinGlovesDescription",
            SlotDonor = "GEAR_RabbitSkinMittens",
            FpsDonors = new[] { "GEAR_RabbitSkinMittens", "GEAR_ImprovisedMittens", "GEAR_Mittens" },
            FpsTex = "CLTH_GLV_DeerSkinGloves_FPS",
            CvrTex = "CLTH_GLV_CVR_DeerSkinGloves",
            ModelTex = "CLTH_GLV_DeerSkinGloves",
            Doll = "CLTH_GLV_DeerSkinGloves",
            Warmth = 1.5f, Wind = 2.5f, Water = 0.40f, Toughness = 7f, Sprint = 5f, WeightKg = 1f, MaxHp = 350f,
            DailyDecay = 0.1f, FreezePerHour = 30f, DryPerHour = 25f, DryNoFirePerHour = 10f,
            DecayInside = 0.25f, DecayOutside = 1f, WarmthWhenWet = 1.5f,
            RepairMinutes = 90, RepairPercent = 50, RepairHide = 1, RepairGut = 1,
            HarvestMinutes = 20, HarvestGear = "GEAR_LeatherDried", HarvestCount = 2,
            CraftMinutes = 720, CraftHide = 1, CraftGut = 2,
        },
    };

    /// <summary>Вещь по имени экземпляра (`GEAR_…(Clone)` и прочие хвосты).</summary>
    internal static Spec Find(string gearName)
    {
        if (string.IsNullOrEmpty(gearName)) return null;
        foreach (var s in All)
            if (gearName.StartsWith(s.Key, System.StringComparison.Ordinal)) return s;
        return null;
    }

    /// <summary>Материал — оленья шкура (`Spec.HideGear`). Одно место для ремонта и чертежа (аудит 13.12).</summary>
    internal static bool IsHide(string gearName) => IsKey(gearName, Spec.HideGear);

    /// <summary>Материал — сушёные кишки (`Spec.GutGear`).</summary>
    internal static bool IsGut(string gearName) => IsKey(gearName, Spec.GutGear);

    /// <summary>Имя экземпляра у игры может нести хвост `(Clone)` или ` (1)` — сверяем ключ, а не подстроку.</summary>
    static bool IsKey(string gearName, string key)
    {
        if (gearName == null) return false;
        if (gearName == key) return true;
        if (gearName.Length <= key.Length || !gearName.StartsWith(key, System.StringComparison.Ordinal)) return false;
        var next = gearName[key.Length];
        return next == '(' || next == ' ';
    }
}
