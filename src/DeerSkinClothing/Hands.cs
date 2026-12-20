using System;
using System.Text;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace DeerSkinClothing;

/// <summary>
/// Раздел Hands — руки от первого лица. Ссылку на модель рук ставит Assembler (`m_FirstPersonPrefabMale`),
/// а здесь мы разбираемся, что игра реально показывает на руках, и красим именно это.
///
/// Прошлая попытка красила `FirstPersonClothing.m_Renderers` и не сработала: «нет мешей с текстурой
/// одежды». Поэтому первым делом — полное дерево
/// `CHARACTER_FPSPlayer/NEW_FPHand_Rig/GAME_DATA/Clothing/FPH_*`: объекты, рендереры, материалы, шейдеры,
/// их текстурные свойства. Дерево пишется в лог один раз на каждое изменение надетого (по подписи контейнера).
/// </summary>
static class Hands
{
    const string FpsClothingPath = "CHARACTER_FPSPlayer/NEW_FPHand_Rig/GAME_DATA/Clothing";

    static string s_LastHands = string.Empty;

    /// <summary>Контейнер рук ищется один раз на сцену: `GameObject.Find` четыре раза в секунду —
    /// это полный обход иерархии сцены впустую.</summary>
    static Transform s_Root;
    static int s_RootScene;

    /// <summary>Своя вещь по ключу: `Core.LoadGo` — синхронная загрузка ассета, в обходе рук её нельзя.
    /// Ссылка обнуляется при выгрузке ассетов игры — тогда перезагружаем.</summary>
    static readonly System.Collections.Generic.Dictionary<string, ClothingItem> s_Ours = new();

    [HarmonyPatch(typeof(ClothingSpawner), nameof(ClothingSpawner.CreateInstance))]
    static class OnCreate
    {
        static void Postfix(FirstPersonClothing __result)
        {
            try
            {
                Core.Once($"DSC руки: CreateInstance для {__result?.m_GearItem?.name ?? "null"}");
                if (__result != null) PaintHands(__result);
            }
            catch (Exception ex) { Core.Log.Error("DSC руки: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(FirstPersonClothing), nameof(FirstPersonClothing.Initialize))]
    static class OnInit
    {
        static void Postfix(FirstPersonClothing __instance) => TryPaint(__instance, "Initialize");
    }

    [HarmonyPatch(typeof(FirstPersonClothing), nameof(FirstPersonClothing.SetVisible))]
    static class OnVisible
    {
        static void Postfix(FirstPersonClothing __instance, bool __0) { if (__0) TryPaint(__instance, "SetVisible"); }
    }

    static void TryPaint(FirstPersonClothing fpc, string from)
    {
        if (fpc == null) return;
        try
        {
            Core.Once($"DSC руки: {from} для {fpc.m_GearItem?.name ?? "null"}");
            PaintHands(fpc);
        }
        catch (Exception ex) { Core.Log.Error($"DSC руки, {from}: " + ex.Message); }
    }

    /// <summary>Обход контейнера моделей на руках четыре раза в секунду: игра переиспользует экземпляры,
    /// а надетое меняется в любой момент. При изменении подписи — разбор дерева в лог.</summary>
    public static void SweepHands()
    {
        if (Items.Built.Count == 0) return;
        var t = HandsRoot();
        if (t == null) return;

        var signature = Signature(t);
        if (signature != s_LastHands)
        {
            s_LastHands = signature;
            Core.Log.Msg($"DSC руки в контейнере: {signature}");
        }

        for (var i = 0; i < t.childCount; i++)
        {
            var child = t.GetChild(i);
            if (child == null || !child.gameObject.activeInHierarchy) continue;
            var fpc = child.GetComponent<FirstPersonClothing>();
            if (fpc == null) continue;
            try { PaintHands(fpc); }
            catch (Exception ex) { Core.Log.Error("DSC руки, обход: " + ex.Message); }
        }
    }

    /// <summary>Подпись контейнера: какие модели лежат и за какими вещами закреплены. Активность сюда
    /// не входит — она мигает постоянно, и дерево бы писалось без конца.</summary>
    static string Signature(Transform t)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            if (c == null) { sb.Append("?(-) "); continue; }
            var f = c.GetComponent<FirstPersonClothing>();
            // мёртвые объекты Unity: обёртка не null, а get_name() кидает NRE — проверяем оператором ==
            var gear = f == null ? null : f.m_GearItem;
            sb.Append(c.name).Append('(').Append(gear == null ? "-" : gear.name).Append(") ");
        }
        return sb.ToString();
    }

    /// <summary>Контейнер моделей одежды на руках: ищем от игрока (полный путь бывает неактивен).</summary>
    static Transform HandsRoot()
    {
        var sceneId = 0;
        try { sceneId = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle; }
        catch (Exception ex) { Core.Once("DSC руки: номер сцены не прочитан — " + ex.GetType().Name); }
        if (s_Root != null && s_RootScene == sceneId) return s_Root;
        s_Root = null;
        s_RootScene = sceneId;
        var player = GameObject.Find("CHARACTER_FPSPlayer");
        if (player == null) { Core.Once("DSC руки: нет объекта CHARACTER_FPSPlayer"); return null; }
        s_Root = player.transform.Find("NEW_FPHand_Rig/GAME_DATA/Clothing");
        if (s_Root == null) Core.Once($"DSC руки: нет {FpsClothingPath} (игрок есть)");
        return s_Root;
    }

    /// <summary>Наша вещь по ключу из кэша: синхронная загрузка ассета в обходе рук недопустима.</summary>
    static ClothingItem Ours(string key)
    {
        if (s_Ours.TryGetValue(key, out var cached) && cached != null) return cached;
        cached = Core.LoadGo(key)?.GetComponent<ClothingItem>();
        if (cached != null) s_Ours[key] = cached;
        else s_Ours.Remove(key);
        return cached;
    }

    /// <summary>Чья модель рук: нашей вещи или ванильного донора, чью модель мы взяли.</summary>
    static Spec Resolve(FirstPersonClothing fpc)
    {
        var gear = fpc.m_GearItem;
        if (gear == null) return null;

        var direct = Specs.Find(gear.name);
        if (direct != null) return direct;

        foreach (var spec in Items.Built)
        {
            if (spec.FpsDonors == null || spec.FpsTex == null) continue;
            var isDonor = false;
            foreach (var d in spec.FpsDonors) if (gear.name.StartsWith(d)) { isDonor = true; break; }
            if (!isDonor) continue;

            // Игра переиспользует экземпляр той же модели: надета наша вещь, а донор — нет → текстуры наши.
            var ours = Ours(spec.Key);
            var donorCi = gear.GetComponent<ClothingItem>();
            if (ours != null && ours.IsWearing() && (donorCi == null || !donorCi.IsWearing())) return spec;
        }

        return null;
    }

    static void PaintHands(FirstPersonClothing fpc)
    {
        var spec = Resolve(fpc);
        if (spec == null) return;

        // Оленьим рукавицам и жилету ставим свой меш (HND1) с их собственной развёрткой
        // и базовыми текстурами — красить ванильный меш донора больше не нужно.
        if (spec.Key == "GEAR_DeerSkinGloves")
        {
            try { Hnd.Apply(fpc, spec.ModelTex, Hnd.Mittens()); }
            catch (Exception ex) { Core.Log.Error("DSC руки, рукавицы: " + ex); }
            return;
        }
        if (spec.Key == "GEAR_DeerSkinCoat")
        {
            // Базовые текстуры жилета — из Spec (`ModelTex`), как у рукавиц: ключ вещи не повторяем строкой в коде.
            try { Hnd.Apply(fpc, spec.ModelTex, Hnd.Coat()); }
            catch (Exception ex) { Core.Log.Error("DSC руки, жилет: " + ex); }
            return;
        }

        var main = Tex.Get(spec.FpsTex);
        if (main == null) { Core.Log.Warning($"DSC {spec.Key}: нет текстуры рук {spec.FpsTex}"); return; }
        var dmg = Tex.Get(spec.FpsTex + "_dmg");
        var blend = Tex.Get(spec.FpsTex + "_blend");

        var painted = 0;
        var already = 0;
        var renderers = fpc.m_Renderers;
        if (renderers != null)
            for (var i = 0; i < renderers.Length; i++) Tally(Paint(renderers[i], main, dmg, blend), ref painted, ref already);
        if (painted + already == 0)
            foreach (var r in fpc.GetComponentsInChildren<Renderer>(true)) Tally(Paint(r, main, dmg, blend), ref painted, ref already);

        if (painted > 0)
            Core.Log.Msg($"DSC {spec.Key}: текстуры рук наложены на {painted} меш(ей) ({fpc.m_GearItem?.name})");
        else if (already == 0)
            Core.Once($"DSC руки: у модели {fpc.name} нет мешей с текстурой одежды; " + Describe(fpc));
        // already > 0 — наши текстуры уже стоят, это норма при повторной проверке (раз в 0,25 с): молчим.
    }

    static void Tally(int result, ref int painted, ref int already)
    {
        if (result == 1) painted++;
        else if (result == 2) already++;
    }

    /// <summary>Короткая сводка модели рук — для лога, когда покрасить не удалось (полное дерево — в DumpTree).</summary>
    static string Describe(FirstPersonClothing fpc)
    {
        try
        {
            var sb = new StringBuilder();
            var rs = fpc.m_Renderers;
            sb.Append($"m_Renderers={(rs == null ? "null" : rs.Length.ToString())}; ");
            var kids = fpc.GetComponentsInChildren<Renderer>(true);
            sb.Append($"детей-рендереров={kids.Length}: ");
            foreach (var r in kids)
            {
                var m = r.sharedMaterial;
                sb.Append($"[{r.name} mat={(m == null ? "null" : m.name)} shader={(m?.shader == null ? "null" : m.shader.name)}] ");
            }
            return sb.ToString();
        }
        catch (Exception ex) { return "описать не смог: " + ex.Message; }
    }

    /// <summary>Красит один меш. 1 — покрасили, 2 — наши текстуры уже стоят, 0 — не одежда.</summary>
    static int Paint(Renderer r, Texture2D main, Texture2D dmg, Texture2D blend)
    {
        if (r == null) return 0;
        var src = r.sharedMaterial;
        if (src == null || !src.HasProperty("_MainTex")) return 0;      // нет основной текстуры — не одежда
        if (src.GetTexture("_MainTex") == (Texture)main) return 2;       // наши уже стоят

        var mat = new Material(src) { name = src.name + "_DSC_DeerSkin" };
        mat.SetTexture("_MainTex", main);
        if (dmg != null && mat.HasProperty("_dmg_texture")) mat.SetTexture("_dmg_texture", dmg);
        if (blend != null && mat.HasProperty("_blendmap")) mat.SetTexture("_blendmap", blend);
        r.sharedMaterial = mat;
        return 1;
    }
}
