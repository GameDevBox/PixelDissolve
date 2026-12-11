using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DissolveClips
{
    const string Dir = "Assets/Dissolve/";
    static readonly Color Bg = new Color32(0x16, 0x12, 0x1F, 255);

    static Material MakeMat(string shaderName, float edgeWidth, string noise)
    {
        var m = new Material(Shader.Find(shaderName));
        m.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + noise));
        m.SetFloat("_EdgeWidth", edgeWidth);
        return m;
    }

    static Camera MakeCam(float ortho)
    {
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = ortho;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Bg;
        camGo.transform.position = new Vector3(0, 0, -10);
        return cam;
    }

    static SpriteRenderer MakeSlime(Material mat, Vector3 pos)
    {
        var go = new GameObject("Slime");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "slime.png");
        sr.sharedMaterial = mat;
        go.transform.position = pos;
        return sr;
    }

    static void Shot(Camera cam, RenderTexture rt, string folder, int i)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes($"{folder}/f{i:0000}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static string Out(string name)
    {
        string d = Path.GetFullPath("../clips_src/" + name);
        if (Directory.Exists(d)) Directory.Delete(d, true);
        Directory.CreateDirectory(d);
        return d;
    }

    // threshold 0 for `hold` frames, then up to 1.02 over `sweep` frames, then `tail` frames empty.
    static void Sweep(string name, string shader, float edge, string noise, int hold, int sweep, int tail)
    {
        var dir = Out(name);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = MakeCam(1.0416667f);
        var mat = MakeMat(shader, edge, noise);
        MakeSlime(mat, Vector3.zero);
        var rt = new RenderTexture(800, 800, 24) { filterMode = FilterMode.Point };
        int n = hold + sweep + tail;
        for (int i = 0; i < n; i++)
        {
            float t = i < hold ? 0f : Mathf.Min(1.02f, 1.02f * (i - hold) / (float)(sweep - 1));
            mat.SetFloat("_Threshold", t);
            Shot(cam, rt, dir, i);
        }
    }

    static void Game(string name, bool shared)
    {
        var dir = Out(name);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = MakeCam(1.125f);
        var baseMat = MakeMat("GameDevBox/PixelDissolve", 0.06f, "noise128.png");
        // ground
        var white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
        white.filterMode = FilterMode.Point;
        var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
        ground.sprite = Sprite.Create(white, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        ground.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
        ground.color = new Color32(0x2B, 0x25, 0x40, 255);
        ground.transform.position = new Vector3(0, -1.125f, 0);
        ground.transform.localScale = new Vector3(8, 1.3f, 1);
        float baseY = -0.125f - 0.5f + 0.5f; // slime rests on the ground top (y = -0.475)
        float[] xs = { -1.2f, 0f, 1.2f };
        var srs = new SpriteRenderer[3]; var mats = new Material[3];
        for (int k = 0; k < 3; k++)
        {
            srs[k] = MakeSlime(baseMat, new Vector3(xs[k], -0.475f + 0.5f - 0.5f, 0));
            if (!shared || k != 1) { }
        }
        // per-object copies unless demonstrating the shared-material bug
        for (int k = 0; k < 3; k++) { if (!shared) { srs[k].sharedMaterial = new Material(baseMat); mats[k] = srs[k].sharedMaterial; } else mats[k] = baseMat; }

        var rt = new RenderTexture(1280, 720, 24) { filterMode = FilterMode.Point };
        int hold = 24, sweep = 18, tail = 30; // 0.6 s dissolve at 30 fps
        for (int i = 0; i < hold + sweep + tail; i++)
        {
            for (int k = 0; k < 3; k++)
            {
                float bob = Mathf.Round(2f * Mathf.Sin(i / 30f * 2f * Mathf.PI * 1.1f + k * 1.7f)) / 32f;
                srs[k].transform.position = new Vector3(xs[k], -0.46875f + bob + 0.0f, 0);
            }
            float t = i < hold ? 0f : Mathf.Min(1.02f, 1.02f * (i - hold) / (float)(sweep - 1));
            mats[1].SetFloat("_Threshold", t);
            Shot(cam, rt, dir, i);
        }
    }

    public static void All()
    {
        AssetDatabase.Refresh();
        var imp = (TextureImporter)AssetImporter.GetAtPath(Dir + "noise128.png");
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false; imp.sRGBTexture = false;
        imp.SaveAndReimport();
        Sweep("hook", "GameDevBox/PixelDissolve", 0.06f, "noise128.png", 54, 36, 12);
        Sweep("soft", "GameDevBox/PixelDissolveSoft", 0f, "noise128.png", 6, 90, 6);
        Sweep("snap", "GameDevBox/PixelDissolve", 0f, "noise128.png", 6, 90, 6);
        Sweep("edge", "GameDevBox/PixelDissolve", 0.06f, "noise128.png", 6, 90, 6);
        Game("game_ok", false);
        Game("game_bug", true);
    }
}
