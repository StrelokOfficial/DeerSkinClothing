using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Il2Cpp;

namespace DeerSkinClothing;

/// <summary>Тексты мода по языкам. Русский — дословно от STRELOK, английский — черновик Напарника, принят
/// STRELOK 06.12 без правок; оба вшиты в dll. Язык берём у игры (`Localization.Language`): русский → RU,
/// любой другой → EN.
/// Другие языки добавляются файлом без пересборки: `%LOCALAPPDATA%\Hinterland\TheLongDark\DeerSkinClothing\lang\&lt;язык&gt;.txt`
/// (например `french.txt` или `fr.txt`), строки `ключ&lt;TAB&gt;текст`, кодировка UTF-8, перевод строки внутри
/// текста — `\n`. Файл перекрывает вшитые значения: положил `english.txt` — правишь английский без сборки.</summary>
static class LocTable
{
    /// <summary>Слова состояния одежды. Суффиксы — как у игры (у одежды в игре `New`), пороги — наши пять
    /// (90 / 70 / 40 / 10 / 0). Русские слова согласуются с родом названия (м/ж/с/мн),
    /// английские — те же суффиксы, что игра подставляет у своих вещей.</summary>
    static readonly Dictionary<string, string[]> s_CondRu = new(StringComparer.Ordinal)
    {
        ["New"] = new[] { "Новый", "Новая", "Новое", "Новые" },
        ["Decent"] = new[] { "Приличный", "Приличная", "Приличное", "Приличные" },
        ["Worn"] = new[] { "Поношенный", "Поношенная", "Поношенное", "Поношенные" },
        ["Ragged"] = new[] { "Потрёпанный", "Потрёпанная", "Потрёпанное", "Потрёпанные" },
        ["Ruined"] = new[] { "Изодранный", "Изодранная", "Изодранное", "Изодранные" },
    };

    static readonly Dictionary<string, string> s_CondEn = new(StringComparer.Ordinal)
    {
        ["New"] = "New", ["Decent"] = "Decent", ["Worn"] = "Worn", ["Ragged"] = "Ragged", ["Ruined"] = "Ruined",
    };

    /// <summary>Язык игры русский — от него зависит и слово состояния (русское с родом, иначе английское).</summary>
    public static bool Russian
    {
        get
        {
            _ = Table; // собрать таблицу, если ещё не собирали: оттуда же код языка
            return s_CodeUsed == "ru";
        }
    }

    /// <summary>Слово состояния по суффиксу игры и роду названия: `m`, `f`, `n`, `p`. Неизвестный суффикс — null.</summary>
    public static string Cond(string suffix, char gender)
    {
        if (string.IsNullOrEmpty(suffix)) return null;
        _ = Table;
        if (Russian)
        {
            if (!s_CondRu.TryGetValue(suffix, out var w)) return null;
            return w[gender == 'f' ? 1 : gender == 'n' ? 2 : gender == 'p' ? 3 : 0];
        }
        return s_CondEn.TryGetValue(suffix, out var en) ? en : null;
    }

    /// <summary>Ключ → [русский, английский]. Первый текст — оригинал STRELOK, второй — перевод (принят 06.12).</summary>
    static readonly Dictionary<string, string[]> s_Base = new(StringComparer.Ordinal)
    {
        ["GAMEPLAY_DeerSkinCoat"] = new[] { "Жилет из оленьей кожи", "Deerskin Vest" },
        ["GAMEPLAY_DeerSkinCoatDescription"] = new[]
        {
            "Прекрасный жилет ручной работы из оленьих шкур. Не такой громоздкий и тёплый, как шуба, но очень прочный.",
            "A fine hand-made vest of deerskins. Not as bulky and warm as a fur coat, but very durable."
        },
        ["GAMEPLAY_DeerSkinHat"] = new[] { "Шапка из оленьей кожи", "Deerskin Hat" },
        ["GAMEPLAY_DeerSkinHatDescription"] = new[]
        {
            "Грубая шапка из оленьей кожи. Хорошо защитит от ветра и влаги.",
            "A rough deerskin hat. It will protect well from wind and moisture."
        },
        ["GAMEPLAY_DeerSkinGloves"] = new[] { "Рукавицы из оленьей кожи", "Deerskin Mittens" },
        ["GAMEPLAY_DeerSkinGlovesDescription"] = new[]
        {
            "Довольно грубые и жёсткие рукавицы из кожи оленя. Не самые удобные, но очень прочные и влагостойкие.",
            "Rather rough and stiff deerskin mittens. Not the most comfortable, but very durable and water-resistant."
        },
    };

    /// <summary>Названия языков игры → код для файла перевода (и для лога).</summary>
    static readonly Dictionary<string, string> s_Code = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Russian"] = "ru", ["English"] = "en", ["French"] = "fr", ["German"] = "de", ["Spanish"] = "es",
        ["Italian"] = "it", ["Polish"] = "pl", ["Portuguese"] = "pt", ["Turkish"] = "tr", ["Ukrainian"] = "uk",
        ["Japanese"] = "ja", ["Korean"] = "ko", ["Chinese"] = "zh", ["Dutch"] = "nl", ["Czech"] = "cs",
    };

    static Dictionary<string, string> s_Table;
    static string s_BuiltFor, s_Lang, s_CodeUsed, s_File;

    /// <summary>Ключ → текст на языке игры. Пересобирается при смене языка: игра умеет менять его без перезапуска
    /// (`Localization.SetLanguage`), и кэш «собрал один раз» оставлял бы русский текст в английском меню.</summary>
    public static Dictionary<string, string> Table
    {
        get
        {
            var lang = GameLanguage();
            if (s_Table == null || lang != s_BuiltFor)
            {
                s_BuiltFor = lang;
                s_Table = Build(lang);
            }
            return s_Table;
        }
    }

    public static string Get(string key) => key != null && Table.TryGetValue(key, out var v) ? v : null;

    public static bool Exists(string key) => key != null && Table.ContainsKey(key);

    /// <summary>Префикс всех наших ключей: `GAMEPLAY_DeerSkinCoat`, `…CoatDescription`, `…Hat`, `…Gloves`.
    /// Других ключей мод у игры не спрашивает (аудит 13.12: глобальный патч `Localization.Get` перехватывал
    /// каждый текст игры — теперь чужой ключ отсекается одним сравнением, без заглядывания в таблицу).</summary>
    const string OurPrefix = "GAMEPLAY_DeerSkin";

    /// <summary>Наш ли ключ. Файл перевода перекрывает значения наших ключей; заводить в нём чужие ключи
    /// бесполезно — игра их спрашивает не у нас.</summary>
    public static bool Mine(string key) => key != null && key.StartsWith(OurPrefix, StringComparison.Ordinal);

    static string GameLanguage()
    {
        try
        {
            var l = Localization.Language;
            if (!string.IsNullOrEmpty(l)) return l;
        }
        catch (Exception ex) { Core.Once("DSC LOC: язык игры не прочитан — " + ex.GetType().Name); }
        return "English";
    }

    static Dictionary<string, string> Build(string lang)
    {
        s_Lang = lang;
        bool ru = lang.StartsWith("Rus", StringComparison.OrdinalIgnoreCase) || lang == "ru";
        s_CodeUsed = ru ? "ru" : "en";
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var kv in s_Base) table[kv.Key] = ru ? kv.Value[0] : kv.Value[1];

        // Внешний файл языка: сначала код («fr.txt»), потом полное имя («french.txt»); файл перекрывает вшитое.
        s_File = null;
        string code = s_Code.TryGetValue(lang, out var c) ? c : lang.ToLowerInvariant();
        foreach (var name in new[] { code + ".txt", lang.ToLowerInvariant() + ".txt" })
        {
            try
            {
                var path = Store.PathOf(Path.Combine("lang", name));
                if (!File.Exists(path)) continue;
                int n = Overlay(table, path);
                s_File = $"{name} ({n} строк)";
                s_CodeUsed = code;
                break;
            }
            catch (Exception ex) { Core.Log?.Warning("DSC LOC файл " + name + ": " + ex.Message); }
        }
        // Строка-образец: по ней видно, что язык (и файл перевода) действительно применился, а не только прочитан.
        var sample = table.TryGetValue("GAMEPLAY_DeerSkinCoat", out var v) ? v : "?";
        Core.Log?.Msg($"DSC LOC язык «{s_Lang}» → {s_CodeUsed}, ключей {table.Count}" +
            (s_File == null ? ", вшитые тексты" : $", файл {s_File}") + $", пример «{sample}»");
        return table;
    }

    static int Overlay(Dictionary<string, string> table, string path)
    {
        int n = 0;
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
        {
            int tab = line.IndexOf('\t');
            if (tab <= 0 || tab >= line.Length - 1) continue;
            var key = line.Substring(0, tab).Trim();
            var text = line.Substring(tab + 1).Replace("\\n", "\n");
            if (key.Length == 0) continue;
            table[key] = text;
            n++;
        }
        return n;
    }
}
