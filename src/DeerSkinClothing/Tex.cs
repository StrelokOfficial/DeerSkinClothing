using System;
using System.IO;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeerSkinClothing;

/// <summary>
/// Текстуры мода — внутри dll (встроенные ресурсы), поэтому рядом с dll ничего не нужно класть.
/// Основная и повреждённая — обычные цветные текстуры, маска — данные, поэтому грузится в линейном пространстве.
/// </summary>
static class Tex
{
    static MelonLogger.Instance Log => Mod.Log;
    static readonly System.Collections.Generic.Dictionary<string, Texture2D> s_Cache = new();

    public static Texture2D Get(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        // Кэш может держать уже выгруженную игрушкой текстуру (Unity-«null»): тогда грузим заново,
        // иначе картинка молча пропадает после загрузки сохранения.
        if (s_Cache.TryGetValue(name, out var t) && t != null) return t;
        t = Load(name);
        s_Cache[name] = t;
        return t;
    }

    static Texture2D Load(string name)
    {
        try
        {
            var asm = typeof(Tex).Assembly;
            using var stream = asm.GetManifestResourceStream($"DeerSkinClothing.Textures.{name}.png");
            if (stream == null) { Log.Warning($"DSC текстура {name}: нет встроенного ресурса"); return null; }
            var bytes = new byte[stream.Length];
            var read = 0;
            while (read < bytes.Length)
            {
                var n = stream.Read(bytes, read, bytes.Length - read);
                if (n <= 0) break;
                read += n;
            }
            var linear = name.EndsWith("_blend", StringComparison.Ordinal);
            // Иконки интерфейса (иконка крафта, значок вкладки одежды) — как у игры: без mip-уровней.
            var isUi = name.StartsWith("ico_", StringComparison.Ordinal) || name.Contains("_CVR_", StringComparison.Ordinal);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, !isUi, linear) { name = name };
            if (!ImageConversion.LoadImage(tex, new Il2CppStructArray<byte>(bytes), false))
            {
                Log.Warning($"DSC текстура {name}: LoadImage не смог разобрать PNG");
                Object.Destroy(tex);
                return null;
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = isUi ? FilterMode.Bilinear : FilterMode.Trilinear;
            tex.anisoLevel = isUi ? 1 : 4;
            tex.Apply(true, false);
            Object.DontDestroyOnLoad(tex);
            Log.Msg($"DSC текстура {name}: {tex.width}x{tex.height}");
            return tex;
        }
        catch (Exception ex)
        {
            Log.Error($"DSC текстура {name}: {ex}");
            return null;
        }
    }
}
