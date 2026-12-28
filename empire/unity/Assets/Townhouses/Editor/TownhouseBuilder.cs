using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Import settings plus one menu command that creates the materials and ready-to-place prefabs.</summary>
public sealed class TownhouseImport : AssetPostprocessor
{
    bool Ours { get { return assetPath.StartsWith(TownhouseBuilder.Root); } }

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.CalculateMikk;
        m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.importCameras = false;
        m.importLights = false;
        m.isReadable = false;
    }

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        t.wrapMode = TextureWrapMode.Repeat;
        t.anisoLevel = 8;
        if (assetPath.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap;
    }
}

public static class TownhouseBuilder
{
    public const string Root = "Assets/Townhouses/";

    [MenuItem("Tools/Townhouses/Build Prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "Materials");
        Directory.CreateDirectory(Root + "Prefabs");
        AssetDatabase.Refresh();
        var materials = new Dictionary<string, Material>();
        int built = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Models" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) continue;
            var house = Object.Instantiate(source);
            house.name = Path.GetFileNameWithoutExtension(path);
            Prepare(house, materials);
            PrefabUtility.SaveAsPrefabAsset(house, Root + "Prefabs/" + house.name + ".prefab");
            Object.DestroyImmediate(house);
            built++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Townhouses: " + built + " prefabs saved in " + Root + "Prefabs");
    }

    static void Prepare(GameObject house, Dictionary<string, Material> materials)
    {
        var levels = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        foreach (var filter in house.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (filter.name.EndsWith("_Collision"))
            {
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
                continue;
            }
            var used = renderer.sharedMaterials;
            for (int i = 0; i < used.Length; i++) used[i] = Find(used[i] == null ? "Plain" : used[i].name, materials);
            renderer.sharedMaterials = used;
            for (int i = 0; i < levels.Length; i++) if (filter.name.Contains("_LOD" + i)) levels[i].Add(renderer);
        }

        var group = house.AddComponent<LODGroup>();
        group.SetLODs(new[]
        {
            new LOD(0.45f, levels[0].ToArray()),
            new LOD(0.12f, levels[1].ToArray()),
            new LOD(0.01f, levels[2].ToArray())
        });
        group.RecalculateBounds();

        // Works with a baked NavMesh and when the house is placed while the game runs.
        var bounds = new Bounds(house.transform.position, Vector3.zero);
        foreach (var r in levels[2]) bounds.Encapsulate(r.bounds);
        var obstacle = house.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = bounds.center - house.transform.position;
        obstacle.size = bounds.size;
        obstacle.carving = true;
    }

    static Material Find(string name, Dictionary<string, Material> cache)
    {
        int dot = name.IndexOf('.');
        if (dot > 0) name = name.Substring(0, dot);
        Material m;
        if (cache.TryGetValue(name, out m)) return m;
        string path = Root + "Materials/" + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Townhouses/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + name + "_Albedo.png");
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + name + "_Normal.png"));
        m.SetFloat("_Glossiness", name == "Glass" ? 0.94f : name == "Metal" ? 0.55f : name == "Plain" ? 0.4f : name == "Tiles" ? 0.26f : name == "Wood" ? 0.3f : 0.12f);
        m.SetFloat("_Metallic", name == "Metal" ? 0.75f : 0f);
        m.SetFloat("_BumpScale", name == "Glass" ? 0.1f : 1f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        cache[name] = m;
        return m;
    }
}
