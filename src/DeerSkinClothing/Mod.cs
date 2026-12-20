using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(DeerSkinClothing.Mod), "DeerSkinClothing", "1.0.0", "STRELOK")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace DeerSkinClothing;

/// <summary>
/// DeerSkinClothing — отдельный мод: три предмета из оленьей кожи, которые разработчики игры оставили
/// недоделанными (жилет, шапка, варежки). Свои модели не нужны: у игры уже есть модель, дроп-модель,
/// модель осмотра, текстуры, куклы, маски и иконки. Мод берёт префабы-доноры TFTFT и достраивает им
/// названия, характеристики из таблицы, крафт, ремонт, разборку и отображение на руках от первого лица.
///
/// Работает сам по себе: ни одного своего файла рядом с dll, ни одной зависимости от других модов,
/// предметы доступны на любой сложности. Устройство — по разделам: Spec (данные), Assembler (сборка
/// предмета), Texts, Blueprints, Icons, Hands.
/// </summary>
public sealed class Mod : MelonMod
{
    internal static MelonLogger.Instance Log;
    float nextBuild, nextHands;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        Log.Msg("DSC: DeerSkinClothing загружен");
    }

    public override void OnUpdate()
    {
        // Предметы: доноры TFTFT могут загрузиться позже старта мода, поэтому повторяем до победы.
        if (Time.unscaledTime >= nextBuild) { nextBuild = Time.unscaledTime + 2f; Items.EnsureBuilt(); }

        // Руки от первого лица: игра переиспользует экземпляры моделей, проверяем постоянно.
        if (Time.unscaledTime >= nextHands) { nextHands = Time.unscaledTime + 0.25f; Hands.SweepHands(); }
    }

    /// <summary>Новая сцена: следующий кадр — сразу сборка и обход рук, а не через 2 с и 0,25 с после загрузки.</summary>
    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        nextBuild = 0f;
        nextHands = 0f;
    }
}
