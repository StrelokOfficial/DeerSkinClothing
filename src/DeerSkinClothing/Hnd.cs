using System;
using System.IO;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeerSkinClothing;

/// <summary>
/// Свой меш рук от первого лица в формате HND1 (как в тестовом HandsTest):
/// позиции, нормали, UV, индексы костей и веса по 4 на вершину, треугольники.
/// Кости и bindpose остаются игровые — они снимаются с ванильного меша при подмене.
/// </summary>
static class Hnd
{
    const string MittensRes = "DeerSkinClothing.Meshes.mittens.bin";
    const string CoatRes = "DeerSkinClothing.Meshes.coat_sleeves.bin";

    static Mesh s_Mittens;
    static Mesh s_Coat;

    public static Mesh Mittens()
    {
        // Игра выгружает неиспользуемые ассеты при загрузке сцен — проверяем и собираем заново.
        if (s_Mittens != null) return s_Mittens;
        s_Mittens = Load(MittensRes);
        return s_Mittens;
    }

    public static Mesh Coat()
    {
        if (s_Coat != null) return s_Coat;
        s_Coat = Load(CoatRes);
        return s_Coat;
    }

    static Mesh Load(string logicalName)
    {
        var asm = typeof(Hnd).Assembly;
        using var s = asm.GetManifestResourceStream(logicalName);
        if (s == null) throw new InvalidOperationException("нет ресурса " + logicalName);
        using var br = new BinaryReader(s);
        var magic = br.ReadBytes(4);
        if (magic[0] != (byte)'H' || magic[1] != (byte)'N' || magic[2] != (byte)'D')
            throw new InvalidOperationException("не тот формат меша: " + logicalName);
        var nv = br.ReadInt32();
        var nt = br.ReadInt32();
        var nb = br.ReadInt32();
        var nbp = br.ReadInt32();

        var verts = new Vector3[nv];
        for (var i = 0; i < nv; i++) verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        var normals = new Vector3[nv];
        for (var i = 0; i < nv; i++) normals[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        var uvs = new Vector2[nv];
        for (var i = 0; i < nv; i++) uvs[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
        var bones = new int[nv * 4];
        for (var i = 0; i < bones.Length; i++) bones[i] = br.ReadInt32();
        var weights = new float[nv * 4];
        for (var i = 0; i < weights.Length; i++) weights[i] = br.ReadSingle();
        var tris = new int[nt * 3];
        for (var i = 0; i < tris.Length; i++) tris[i] = br.ReadInt32();

        // HND2: после треугольников идут дельты блендшейпа поджатия (tuck) — по вершине на тройку float
        Vector3[] deltaVerts = null;
        if (magic[3] == (byte)'2')
        {
            deltaVerts = new Vector3[nv];
            for (var i = 0; i < nv; i++) deltaVerts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        }

        var mesh = Build(logicalName, nv, verts, normals, uvs, tris, bones, weights, deltaVerts);
        Object.DontDestroyOnLoad(mesh);
        Core.Log.Msg($"DSC меш {logicalName}: вершин {nv}, полиг {nt}, костей {nb}, bindpose {nbp}");
        return mesh;
    }

    static Mesh Build(string logicalName, int nv, Vector3[] verts, Vector3[] normals, Vector2[] uvs,
        int[] tris, int[] bones, float[] weights, Vector3[] deltaVerts)
    {
        var bw = new BoneWeight[nv];
        for (var i = 0; i < nv; i++)
            bw[i] = new BoneWeight
            {
                boneIndex0 = bones[i * 4], weight0 = weights[i * 4],
                boneIndex1 = bones[i * 4 + 1], weight1 = weights[i * 4 + 1],
                boneIndex2 = bones[i * 4 + 2], weight2 = weights[i * 4 + 2],
                boneIndex3 = bones[i * 4 + 3], weight3 = weights[i * 4 + 3],
            };

        var vArr = new Il2CppStructArray<Vector3>(nv);
        for (var i = 0; i < nv; i++) vArr[i] = verts[i];
        var nArr = new Il2CppStructArray<Vector3>(nv);
        for (var i = 0; i < nv; i++) nArr[i] = normals[i];
        var uvArr = new Il2CppStructArray<Vector2>(nv);
        for (var i = 0; i < nv; i++) uvArr[i] = uvs[i];
        var tArr = new Il2CppStructArray<int>(tris.Length);
        for (var i = 0; i < tris.Length; i++) tArr[i] = tris[i];
        var bArr = new Il2CppStructArray<BoneWeight>(nv);
        for (var i = 0; i < nv; i++) bArr[i] = bw[i];

        var mesh = new Mesh();
        mesh.vertices = vArr;
        mesh.normals = nArr;
        mesh.uv = uvArr;
        mesh.triangles = tArr;
        mesh.boneWeights = bArr;
        // Канал поджатия: игра ставит ему вес, когда сверху часть с большим m_LayerPriority
        // (как у ванильного WoolSweater с каналом Tucked.WoolSweaterTucked).
        if (deltaVerts != null)
        {
            var dArr = new Il2CppStructArray<Vector3>(nv);
            var zArr = new Il2CppStructArray<Vector3>(nv);
            for (var i = 0; i < nv; i++) { dArr[i] = deltaVerts[i]; zArr[i] = Vector3.zero; }
            mesh.AddBlendShapeFrame("Tucked.CoatSleeves", 100f, dArr, zArr, zArr);
            Core.Log.Msg($"DSC меш {logicalName}: канал поджатия добавлен, вершин {nv}");
        }
        return mesh;
    }

    /// <summary>Подменяет меш на руках и ставит базовые текстуры вещи
    /// (они лежат с той же развёрткой, что и меш).</summary>
    public static void Apply(FirstPersonClothing fpc, string texBase, Mesh mesh)
    {
        if (fpc == null || mesh == null) return;
        if (string.IsNullOrEmpty(texBase)) Core.Log.Warning("DSC меш: пустое имя текстуры рук");
        var smr = fpc.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (smr == null) { Core.Once("DSC руки: нет SkinnedMeshRenderer"); return; }
        if (smr.sharedMesh == mesh) return;                        // уже подменили

        var orig = smr.sharedMesh;
        if (orig != null) mesh.bindposes = orig.bindposes;          // кости и поза — игровые
        smr.sharedMesh = mesh;

        var main = Tex.Get(texBase);
        var dmg = Tex.Get(texBase + "_dmg");
        var blend = Tex.Get(texBase + "_blend");
        if (main != null && smr.sharedMaterial != null)
        {
            var mat = new Material(smr.sharedMaterial) { name = smr.sharedMaterial.name + "_DSC_Mesh" };
            var props = "";
            try
            {
                foreach (var p in mat.GetTexturePropertyNames())
                {
                    var t = mat.GetTexture(p);
                    props += p + "=" + (t != null ? t.name : "null") + "; ";
                }
            }
            catch (Exception e) { Core.Once("DSC меш: карты материала не прочитаны — " + e.GetType().Name); }
            mat.SetTexture("_MainTex", main);
            if (dmg != null && mat.HasProperty("_dmg_texture")) mat.SetTexture("_dmg_texture", dmg);
            if (blend != null && mat.HasProperty("_blendmap")) mat.SetTexture("_blendmap", blend);
            mat.mainTextureScale = Vector2.one;
            mat.mainTextureOffset = Vector2.zero;
            // У донора (медвежья куртка) остаются свои normal/detail-карты — на оленьей
            // развёртке они дают чужие блики и рисунок. Убираем всё лишнее.
            foreach (var p in new[] { "_BumpMap", "_DetailNormalMap", "_DetailOverlay" })
                if (mat.HasProperty(p)) mat.SetTexture(p, null);
            foreach (var p in new[] { "_BumpScale", "_DetailNormalMapScale", "_DetailStrength" })
                if (mat.HasProperty(p)) mat.SetFloat(p, 0f);
            smr.sharedMaterial = mat;
            Core.Log.Msg($"DSC меш {fpc.m_GearItem?.name ?? fpc.name}: материал '{mat.name}', " +
                         $"_MainTex '{(main != null ? main.name : "null")}', было: {props}");
        }

        Core.Log.Msg($"DSC руки: {fpc.m_GearItem?.name ?? fpc.name} -> наш меш {mesh.vertexCount} вершин, " +
                     $"bindpose {mesh.bindposes.Length}");
    }
}
