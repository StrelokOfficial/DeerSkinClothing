using System;
using System.IO;

namespace DeerSkinClothing;

/// <summary>Папка собственных файлов мода — только переводы (`lang\&lt;код&gt;.txt`).
/// Держим её ВНЕ папки игры: `%LOCALAPPDATA%\Hinterland\TheLongDark\DeerSkinClothing`, рядом с сохранениями
/// игры. При сносе MelonLoader и модов и при переустановке игры файлы в папке игры пропадают,
/// а папка сохранений остаётся. Как в ЧИСТИЛИЩЕ (STRELOK, 06.12).</summary>
static class Store
{
    const string Folder = "DeerSkinClothing";
    static string s_Dir;

    public static string Dir => s_Dir ??= Prepare();

    public static string PathOf(string name) => Path.Combine(Dir, name);

    static string Prepare()
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Hinterland", "TheLongDark", Folder);
        try
        {
            Directory.CreateDirectory(dir);
            return dir;
        }
        catch (Exception ex)
        {
            // Папка недоступна — переводы не читаем, вшитые тексты работают: мод не должен из-за этого падать.
            Core.Log?.Warning($"DSC хранилище: {dir} недоступна ({ex.Message}), файлы языков не читаю");
            return Path.Combine(Path.GetTempPath(), Folder);
        }
    }
}
