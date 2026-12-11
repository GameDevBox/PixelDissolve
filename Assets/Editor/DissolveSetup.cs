using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.IO;

public static class DissolveSetup
{
    const string Dir = "Assets/Dissolve/";

    static void Pixelize(string path, bool sprite)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        if (sprite) imp.spritePixelsPerUnit = 32;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.sRGBTexture = sprite;
        imp.SaveAndReimport();
    }

    public static void Build()
    {
        AssetDatabase.Refresh();
        Pixelize(Dir + "slime.png", true);
        Pixelize(Dir + "noise32.png", false);
        var mat = new Material(Shader.Find("GameDevBox/PixelDissolve"));
        mat.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "noise32.png"));
        AssetDatabase.CreateAsset(mat, Dir + "Dissolve.mat");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 1.2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.2f);
        camGo.transform.position = new Vector3(0, 0, -10);
        var go = new GameObject("Slime");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "slime.png");
        sr.sharedMaterial = mat;
        go.AddComponent<DissolveOnDeath>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/DissolveDemo.unity");
        AssetDatabase.SaveAssets();
    }

    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/DissolveDemo.unity");
        var cam = Camera.main;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Dissolve.mat");
        var rt = new RenderTexture(512, 512, 24) { filterMode = FilterMode.Point };
        cam.targetTexture = rt;
        string outDir = "../shots"; Directory.CreateDirectory(outDir);
        float[] ts = { 0f, 0.2f, 0.4f, 0.6f, 0.8f };
        foreach (var t in ts)
        {
            mat.SetFloat("_Threshold", t);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply();
            File.WriteAllBytes($"{outDir}/dissolve_{t:0.0}.png", tex.EncodeToPNG());
        }
        mat.SetFloat("_Threshold", 0);
        RenderTexture.active = null;
    }
}
