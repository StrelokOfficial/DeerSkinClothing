using System;
using System.Collections.Generic;
using System.Reflection;
using Il2CppInterop.Runtime;
using MelonLoader;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace DeerSkinClothing;

/// <summary>
/// Общие мелочи для всех разделов: лог, загрузка ассетов, копирование компонентов, «сказать один раз».
/// Здесь нет логики предметов — только то, что нужно каждому разделу.
/// </summary>
static class Core
{
    internal static MelonLogger.Instance Log => Mod.Log;

    static readonly HashSet<string> s_Once = new();

    /// <summary>Сообщение в лог ровно один раз за запуск (для вещей, которые проверяются постоянно).</summary>
    internal static void Once(string msg)
    {
        if (s_Once.Add(msg)) Log.Msg(msg);
    }

    /// <summary>Ассет игры по имени. Первые полсекунды после старта каталог TFTFT ещё грузится — вернёт null,
    /// поэтому вызывающий обязан повторять попытку, а не падать.</summary>
    internal static GameObject LoadGo(string key) =>
        Addressables.LoadAssetAsync<GameObject>((Il2CppSystem.Object)(Il2CppSystem.String)key).WaitForCompletion();

    internal static T LoadAsset<T>(string key) where T : UnityEngine.Object =>
        Addressables.LoadAssetAsync<T>((Il2CppSystem.Object)(Il2CppSystem.String)key).WaitForCompletion();

    internal static Texture2D LoadTex(string key) =>
        Addressables.LoadAssetAsync<Texture2D>((Il2CppSystem.Object)(Il2CppSystem.String)key).WaitForCompletion();

    /// <summary>Копия всех полей `m_*` (свойства Il2CppInterop), кроме ссылок внутрь чужого префаба:
    /// так компонент ванильной вещи становится компонентом нашей, не затягивая её меши и материалы.</summary>
    internal static void Copy(Il2CppSystem.Object from, Il2CppSystem.Object to)
    {
        if (from == null || to == null) return;
        var srcRoot = from.TryCast<Component>()?.transform.root;
        for (var type = from.GetType(); type != null && type.Namespace?.StartsWith("Il2Cpp") == true; type = type.BaseType)
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (!p.Name.StartsWith("m_") || p.Name == "m_InstanceID" || p.Name.EndsWith("Handle") ||
                    !p.CanWrite || !p.CanRead || p.GetIndexParameters().Length > 0) continue;
                object v;
                try { v = p.GetValue(from); } catch { continue; }
                if (srcRoot != null && (v is Component c && c != null && c.transform.root == srcRoot ||
                                        v is GameObject g && g != null && g.transform.root == srcRoot)) continue;
                try { p.SetValue(to, v); }
                catch (Exception ex) { Log.Msg($"DSC поле {type.Name}.{p.Name} не скопировано: {ex.Message}"); }
            }
    }
}
