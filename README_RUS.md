# DeerSkinClothing

**Русский** | [English](README_EN.md)

> **Автообновление:** этот мод умеет сам обновляться через плагин [STRELOKmodsAutoUpdater](https://github.com/StrelokOfficial/STRELOKmodsAutoUpdater). Плагин один раз кладут в папку `Plugins` (не `Mods`): при каждом запуске игры он проверяет свежие GitHub-релизы модов STRELOK и заменяет установленную dll новой, сохраняя старую версию в бэкап. Установка и подробности — в README плагина.

Мод для **The Long Dark** (MelonLoader, IL2CPP): достраивает три недоделанных предмета из оленьей кожи из дополнения Tales from the Far Territory (TFTFT) — жилет, шапку и рукавицы. Автор — STRELOK.

## Что умеет

- **Три предмета из оленьей кожи:** жилет, шапка и рукавицы. У них появляются названия и описания, характеристики, крафт, ремонт и разборка на материалы.
- **Руки от первого лица:** жилет и рукавицы видны на руках. В меню одежды, пока жилет надет верхним слоем, рукавицы остаются поверх него на кукле.
- **Иконки:** значки предметов в рюкзаке и предпросмотре, а также свои значки у чертежей.
- **Любая сложность:** предметы доступны на всех сложностях.
- **Один файл:** всё встроено в `DeerSkinClothing.dll`; другие моды и файлы рядом с ним не нужны.
- **Консоль [DebugPanels](https://github.com/StrelokOfficial/DebugPanels):** с этим модом предметы можно выдать в его консоли (F1) командами `add deerskincoat`, `add deerskinhat`, `add deerskingloves`.
- **Языки:** русский и английский уже встроены, язык берётся из игры. Для остальных языков по умолчанию английский; перевод можно задать файлом `%LOCALAPPDATA%\Hinterland\TheLongDark\DeerSkinClothing\lang\<код>.txt` (папку `lang` создай сам; UTF-8, строки `ключ<TAB>текст`, ключи — в `src/DeerSkinClothing/Loc.cs`).

## Установка

1. Нужны The Long Dark с дополнением Tales from the Far Territory (TFTFT) и установленный [MelonLoader](https://melonwiki.xyz/) (IL2CPP). Проверено на версии **0.7.5**.
2. Скачай готовый `DeerSkinClothing.dll` из раздела [Releases](https://github.com/StrelokOfficial/DeerSkinClothing/releases/latest) — файл прикреплён к релизу.
3. Положи файл в папку `Mods` внутри папки игры (игра при этом должна быть закрыта).
4. Запусти игру. В `MelonLoader/Latest.log` должна появиться строка `DSC: DeerSkinClothing загружен`.

## Сборка из исходников (для разработчиков)

Раздел нужен, только если ты сам правишь код. Для игры просто скачай готовый `DeerSkinClothing.dll` из [Releases](https://github.com/StrelokOfficial/DeerSkinClothing/releases/latest).

Понадобятся .NET 6 SDK и установленная The Long Dark с MelonLoader (IL2CPP; проверено на 0.7.5). В папке проекта выполни в PowerShell:

```powershell
dotnet build src/DeerSkinClothing -c Release -p:TLDDir="C:\путь\к\TheLongDark\"
```

В `TLDDir` укажи свою папку с игрой; обратный слеш в конце нужен. Собранный `DeerSkinClothing.dll` появится в `src/DeerSkinClothing/bin/Release/net6.0/` — его кладут в `Mods` игры, как и готовый.

## Что в репозитории

- `src/DeerSkinClothing` — исходный код мода и встроенные ресурсы: текстуры и меши.
- `README_RUS.md` — это описание на русском.
- `README_EN.md` — то же описание на английском.

Готовая `DeerSkinClothing.dll` лежит не в репозитории, а в разделе [Releases](https://github.com/StrelokOfficial/DeerSkinClothing/releases/latest). В публичном репозитории только исходники и README: ни DLL, ни логов, ни заметок разработки, ни служебных скриптов.
