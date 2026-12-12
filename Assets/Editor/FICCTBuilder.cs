using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>Construye por código todo el escenario de la FICCT (menú FICCT).</summary>
public static partial class FICCTBuilder
{
    const float WH = 3.7f;
    const string ScenePath = "Assets/Scenes/FICCT.unity";
    static Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
    static Font font;
    static List<Light> normalLights = new List<Light>(), emergLights = new List<Light>();
    static List<Renderer> panels = new List<Renderer>();
    static Material panelOn, panelOff, signMat;
    static Dictionary<string, Door> doors = new Dictionary<string, Door>();
    static List<Transform>[] floorPts = new List<Transform>[5];
    static Transform fx; // raíz de ignición
    static float[] RoomZ = { 20f, 28f, 36f, 44f };
    static FICCTTextures.Set T;

    // ---------------------------------------------------------------- materiales
    static Material Mat(string n, Color c, float smooth = 0.15f, bool emissive = false)
    {
        Material m;
        if (mats.TryGetValue(n, out m)) return m;
        string path = "Assets/Materiales/Gen/" + n + ".mat";
        AssetDatabase.DeleteAsset(path);
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", Mathf.Min(smooth, 0.25f)); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 1.6f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        AssetDatabase.CreateAsset(m, path);
        mats[n] = m; return m;
    }

    /// <summary>Material URP/Lit con textura (y normal map opcional). tile = metros que cubre una repetición de la textura.</summary>
    static Material TexMat(string n, Texture2D alb, Texture2D nrm, float tile, Color tint, float smooth, bool spec = false)
    {
        Material m;
        if (mats.TryGetValue(n, out m)) return m;
        string path = "Assets/Materiales/Gen/" + n + ".mat";
        AssetDatabase.DeleteAsset(path);
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (alb != null) { m.SetTexture("_BaseMap", alb); m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile)); }
        m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        if (!spec) { m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
        if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
        AssetDatabase.CreateAsset(m, path);
        mats[n] = m; return m;
    }

    static Material Trans(string n, Color c, string folder = "Assets/Materiales/Gen/", bool additive = false, Texture tex = null)
    {
        Material m;
        string key = folder + n;
        if (mats.TryGetValue(key, out m)) return m;
        string path = folder + n + ".mat";
        AssetDatabase.DeleteAsset(path);
        m = new Material(Shader.Find("FICCT/Transparent"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", additive ? 1f : 10f);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        AssetDatabase.CreateAsset(m, path);
        mats[key] = m; return m;
    }

    static Material wallM, extM, slabM, floorM, ceilM, stairM, deskM, chairM, woodM, glassM, metalM, blackM, screenM, boardM, redM, greenM, yellowM, grassM, paveM, curtainM, whiteM, darkM, sofaM, tvM, lampM, concreteM, doorGlassM, fanM, edgeM;
    static readonly Color[] ShirtCols = { new Color(0.8f, 0.2f, 0.2f), new Color(0.2f, 0.4f, 0.8f), new Color(0.2f, 0.6f, 0.3f), new Color(0.9f, 0.7f, 0.1f), new Color(0.5f, 0.2f, 0.6f), new Color(0.9f, 0.5f, 0.1f), new Color(0.15f, 0.15f, 0.2f), new Color(0.85f, 0.85f, 0.85f) };

    static void MakeMaterials()
    {
        Directory.CreateDirectory("Assets/Materiales/Gen"); Directory.CreateDirectory("Assets/Resources/FICCT");
        T = FICCTTextures.Generate();
        wallM = TexMat("Pared_Int", T.paint, T.paintN, 2f, Color.white, 0.08f);
        extM = TexMat("Pared_Ext", T.paintExt, T.paintN, 3f, Color.white, 0.06f);
        slabM = TexMat("Losa", T.concrete, T.concreteN, 2f, new Color(0.88f, 0.88f, 0.88f), 0.1f);
        floorM = TexMat("Piso_Ceramica", T.ceramic, T.ceramicN, 1.2f, Color.white, 0.45f, true);
        ceilM = TexMat("Cielo_Raso", T.ceiling, T.ceilingN, 1.2f, Color.white, 0.05f);
        stairM = TexMat("Escalera", T.concrete, T.concreteN, 1.5f, new Color(0.95f, 0.95f, 0.93f), 0.12f);
        deskM = TexMat("Mesa_Blanca", T.laminate, null, 0.5f, Color.white, 0.4f, true);
        chairM = TexMat("Silla_Azul", null, null, 1f, new Color(0.08f, 0.28f, 0.8f), 0.55f, true);
        edgeM = TexMat("Borde_Azul", null, null, 1f, new Color(0.1f, 0.25f, 0.75f), 0.4f, true);
        woodM = TexMat("Madera", T.wood, T.woodN, 1f, Color.white, 0.28f, true);
        glassM = Trans("Vidrio", new Color(0.6f, 0.8f, 0.95f, 0.25f));
        doorGlassM = Trans("Vidrio_Puerta", new Color(0.65f, 0.85f, 0.95f, 0.35f));
        metalM = TexMat("Metal", T.metal, T.metalN, 1f, Color.white, 0.4f, true);
        blackM = Mat("Negro", new Color(0.05f, 0.05f, 0.06f), 0.4f);
        screenM = Mat("Pantalla", new Color(0.2f, 0.45f, 0.9f), 0.5f, true);
        boardM = Mat("Pizarra", new Color(0.97f, 0.97f, 0.97f), 0.7f);
        redM = TexMat("Rojo", null, null, 1f, new Color(0.8f, 0.08f, 0.06f), 0.5f, true);
        greenM = Mat("Verde_Pintura", new Color(0.1f, 0.6f, 0.2f), 0.1f);
        yellowM = Mat("Amarillo", new Color(0.95f, 0.8f, 0.1f), 0.2f);
        grassM = TexMat("Pasto", T.grass, T.grassN, 3f, Color.white, 0.02f);
        paveM = TexMat("Pavimento", T.paver, T.paverN, 2f, Color.white, 0.08f);
        curtainM = TexMat("Cortina", T.curtain, T.curtainN, 1.2f, Color.white, 0.05f);
        whiteM = Mat("Blanco", Color.white, 0.2f);
        darkM = Mat("Gris_Oscuro", new Color(0.25f, 0.25f, 0.28f), 0.3f);
        sofaM = TexMat("Sofa", T.fabric, T.fabricN, 0.4f, new Color(0.42f, 0.2f, 0.15f), 0.1f);
        tvM = Mat("TV", new Color(0.1f, 0.12f, 0.2f), 0.6f, true);
        lampM = Mat("Lampara_Emerg", new Color(1f, 0.15f, 0.1f), 0.2f, true);
        concreteM = TexMat("Concreto", T.concrete, T.concreteN, 2f, Color.white, 0.08f);
        fanM = TexMat("Ventilador", null, null, 1f, new Color(0.86f, 0.8f, 0.6f), 0.3f);
        panelOn = Mat("Panel_Encendido", new Color(1f, 1f, 0.95f), 0.1f, true);
        panelOff = Mat("Panel_Apagado", new Color(0.55f, 0.55f, 0.55f), 0.1f);
        TexMat("Hojas", T.leaves, null, 1f, Color.white, 0.05f);
        TexMat("Pantalon", T.fabric, null, 0.25f, new Color(0.12f, 0.14f, 0.25f), 0.1f);
        for (int i = 0; i < ShirtCols.Length; i++) TexMat("Ropa" + i, T.fabric, null, 0.25f, ShirtCols[i], 0.1f);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        MakeRealMaterials();

        // texturas y materiales de partículas (Resources)
        Texture2D soft = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                soft.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        soft.Apply();
        string tp = "Assets/Resources/FICCT/soft.png";
        File.WriteAllBytes(tp, soft.EncodeToPNG()); AssetDatabase.ImportAsset(tp);
        Texture2D st = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        string rf = "Assets/Resources/FICCT/";
        Trans("Mat_Fuego", new Color(1, 1, 1, 1f), rf, true, st);
        Trans("Mat_HumoPart", new Color(1, 1, 1, 1f), rf, false, st);
        Trans("Mat_HumoVol", new Color(0.16f, 0.16f, 0.17f, 0.4f), rf, false, null);

        Material txt = new Material(Shader.Find("FICCT/Texto")); AssetDatabase.DeleteAsset(rf + "Mat_Texto.mat"); AssetDatabase.CreateAsset(txt, rf + "Mat_Texto.mat");
        Shader sg = Shader.Find("Shader Graphs/FICCT_Senal");
        signMat = new Material(sg != null ? sg : Shader.Find("Universal Render Pipeline/Unlit"));
        if (sg == null) Debug.LogError("No se encontró el Shader Graph FICCT_Senal");
        AssetDatabase.DeleteAsset("Assets/Materiales/Gen/Mat_Senal.mat");
        AssetDatabase.CreateAsset(signMat, "Assets/Materiales/Gen/Mat_Senal.mat");
    }

    // ---------------------------------------------------------------- geometría con UV en metros
    // Orden de caras: +x, -x, +y, -y, +z, -z
    static readonly Vector3[] FaceN = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

    static Mesh BoxMesh(float sx, float sy, float sz, int[] map, int subs)
    {
        string key = sx.ToString("0.###", CultureInfo.InvariantCulture) + "," + sy.ToString("0.###", CultureInfo.InvariantCulture) + "," + sz.ToString("0.###", CultureInfo.InvariantCulture) + "|" + string.Join("", map);
        Mesh m;
        if (meshCache.TryGetValue(key, out m) && m != null) return m;
        m = new Mesh(); m.name = "Caja_" + key;
        float hx = sx / 2f, hy = sy / 2f, hz = sz / 2f;
        List<Vector3> vs = new List<Vector3>(), ns = new List<Vector3>(); List<Vector2> uvs = new List<Vector2>();
        List<int>[] tris = new List<int>[subs]; for (int i = 0; i < subs; i++) tris[i] = new List<int>();
        for (int f = 0; f < 6; f++)
        {
            Vector3 o, du, dv;
            switch (f)
            {
                case 0: o = new Vector3(hx, -hy, -hz); du = new Vector3(0, 0, sz); dv = new Vector3(0, sy, 0); break;
                case 1: o = new Vector3(-hx, -hy, -hz); du = new Vector3(0, 0, sz); dv = new Vector3(0, sy, 0); break;
                case 2: o = new Vector3(-hx, hy, -hz); du = new Vector3(sx, 0, 0); dv = new Vector3(0, 0, sz); break;
                case 3: o = new Vector3(-hx, -hy, -hz); du = new Vector3(sx, 0, 0); dv = new Vector3(0, 0, sz); break;
                case 4: o = new Vector3(-hx, -hy, hz); du = new Vector3(sx, 0, 0); dv = new Vector3(0, sy, 0); break;
                default: o = new Vector3(-hx, -hy, -hz); du = new Vector3(sx, 0, 0); dv = new Vector3(0, sy, 0); break;
            }
            float la = du.magnitude, lb = dv.magnitude; int b = vs.Count;
            vs.Add(o); vs.Add(o + du); vs.Add(o + du + dv); vs.Add(o + dv);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(la, 0)); uvs.Add(new Vector2(la, lb)); uvs.Add(new Vector2(0, lb));
            for (int k = 0; k < 4; k++) ns.Add(FaceN[f]);
            List<int> t = tris[map[f]];
            if (Vector3.Dot(Vector3.Cross(du, dv), FaceN[f]) >= 0f) { t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3); }
            else { t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2); }
        }
        m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, uvs); m.subMeshCount = subs;
        for (int i = 0; i < subs; i++) m.SetTriangles(tris[i], i);
        // tangentes para los normal maps (u = +tangente)
        Vector4[] tg = new Vector4[vs.Count];
        for (int f = 0; f < 6; f++)
        {
            Vector3 du = (vs[f * 4 + 1] - vs[f * 4]).normalized; float w = Vector3.Dot(Vector3.Cross(FaceN[f], du), (vs[f * 4 + 3] - vs[f * 4]).normalized) >= 0f ? 1f : -1f;
            for (int k = 0; k < 4; k++) tg[f * 4 + k] = new Vector4(du.x, du.y, du.z, w);
        }
        m.SetTangents(tg);
        m.RecalculateBounds();
        meshCache[key] = m; return m;
    }

    /// <summary>Caja con un material por cara (orden +x,-x,+y,-y,+z,-z). Las UV están en metros.</summary>
    static GameObject MeshBox(Transform p, string n, float x0, float y0, float z0, float x1, float y1, float z1, Material[] faceMats, bool col = true, bool stat = true)
    {
        float sx = Mathf.Max(0.001f, Mathf.Abs(x1 - x0)), sy = Mathf.Max(0.001f, Mathf.Abs(y1 - y0)), sz = Mathf.Max(0.001f, Mathf.Abs(z1 - z0));
        List<Material> distinct = new List<Material>(); int[] map = new int[6];
        for (int f = 0; f < 6; f++)
        {
            int idx = distinct.IndexOf(faceMats[f]);
            if (idx < 0) { distinct.Add(faceMats[f]); idx = distinct.Count - 1; }
            map[f] = idx;
        }
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
        g.AddComponent<MeshFilter>().sharedMesh = BoxMesh(sx, sy, sz, map, distinct.Count);
        g.AddComponent<MeshRenderer>().sharedMaterials = distinct.ToArray();
        if (col) g.AddComponent<BoxCollider>().size = new Vector3(sx, sy, sz);
        g.isStatic = stat;
        return g;
    }

    static GameObject MeshBox(Transform p, string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true, bool stat = true)
    {
        return MeshBox(p, n, x0, y0, z0, x1, y1, z1, new[] { m, m, m, m, m, m }, col, stat);
    }

    // ---------------------------------------------------------------- primitivas
    static GameObject Box(Transform p, string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true, bool stat = true)
    {
        return MeshBox(p, n, x0, y0, z0, x1, y1, z1, m, col, stat);
    }

    /// <summary>Losa: cantos de concreto, tapa de piso y cara inferior de cielo raso.</summary>
    static GameObject SlabBox(Transform p, string n, float x0, float y0, float z0, float x1, float y1, float z1, Material top)
    {
        return MeshBox(p, n, x0, y0, z0, x1, y1, z1, new[] { slabM, slabM, top, ceilM, slabM, slabM });
    }

    /// <summary>Barra inclinada entre dos puntos (pasamanos).</summary>
    static GameObject Bar(Transform p, string n, Vector3 a, Vector3 b, float th, Material m)
    {
        Vector3 d = b - a;
        GameObject g = MeshBox(p, n, 0, 0, 0, d.magnitude, th, th, m, false, true);
        g.transform.position = (a + b) / 2f; g.transform.rotation = Quaternion.FromToRotation(Vector3.right, d);
        return g;
    }

    static GameObject Cyl(Transform p, string n, Vector3 pos, float r, float h, Material m, bool col = true)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = n; g.transform.SetParent(p, false);
        g.transform.position = pos + Vector3.up * h / 2f; g.transform.localScale = new Vector3(r * 2f, h / 2f, r * 2f);
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.isStatic = true; return g;
    }

    static Transform Group(string n, Transform parent = null)
    {
        GameObject g = new GameObject(n); if (parent != null) g.transform.SetParent(parent, false); return g.transform;
    }

    static TextMesh Label(Transform p, string text, Vector3 pos, float yaw, float size, Color c)
    {
        GameObject g = new GameObject("Txt_" + text);
        g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        TextMesh t = g.AddComponent<TextMesh>();
        t.text = text; t.font = font; t.fontSize = 64; t.characterSize = size; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = c;
        g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return t;
    }

    static Light PLight(Transform p, Vector3 pos, float range, float inten, Color c, bool emerg)
    {
        GameObject g = new GameObject(emerg ? "LuzEmergencia" : "Luz");
        g.transform.SetParent(p, false); g.transform.position = pos;
        Light l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = range; l.intensity = inten; l.color = c; l.shadows = LightShadows.None;
        (emerg ? emergLights : normalLights).Add(l);
        return l;
    }

    static void Panel(Transform p, float x, float y, float z, bool alongZ = false)
    {
        GameObject g = alongZ ? Box(p, "PanelLuz", x - 0.3f, y - 0.03f, z - 0.6f, x + 0.3f, y, z + 0.6f, panelOn, false) : Box(p, "PanelLuz", x - 0.6f, y - 0.03f, z - 0.3f, x + 0.6f, y, z + 0.3f, panelOn, false);
        panels.Add(g.GetComponent<Renderer>());
    }

    /// <summary>Ventilador de techo (como en las aulas de la facultad).</summary>
    static void Fan(Transform p, float x, float yCeil, float z)
    {
        Transform f = Group("Ventilador", p);
        Box(f, "Varilla", x - 0.015f, yCeil - 0.3f, z - 0.015f, x + 0.015f, yCeil, z + 0.015f, fanM, false);
        Box(f, "Motor", x - 0.13f, yCeil - 0.42f, z - 0.13f, x + 0.13f, yCeil - 0.28f, z + 0.13f, fanM, false);
        for (int k = 0; k < 3; k++)
        {
            Transform bl = Group("Aspa", f); bl.position = new Vector3(x, yCeil - 0.34f, z);
            Box(bl, "AspaPala", x + 0.13f, yCeil - 0.355f, z - 0.065f, x + 0.72f, yCeil - 0.335f, z + 0.065f, fanM, false);
            bl.rotation = Quaternion.Euler(0, 120f * k, 0);
        }
    }

    // paredes con huecos
    struct Gap { public float a, b, y0, y1; public bool glass; public Gap(float a, float b, float y0, float y1, bool glass) { this.a = a; this.b = b; this.y0 = y0; this.y1 = y1; this.glass = glass; } }

    /// <summary>Material por cara de un muro: la cara interior lleva m y la exterior (si hay) lleva outer.</summary>
    static Material[] WallFaces(Material m, Material outer, int axis, int innerSign)
    {
        Material[] f = { m, m, m, m, m, m };
        if (outer != null && innerSign != 0) f[axis == 0 ? (innerSign > 0 ? 1 : 0) : (innerSign > 0 ? 5 : 4)] = outer;
        return f;
    }

    // muro a lo largo de Z (plano x = xc). innerSign: lado (+1/-1 en x) donde está el interior del edificio.
    static void WallZ(Transform p, string n, float xc, float t, float z0, float z1, float yb, float h, Material m, List<Gap> gaps, Material outer = null, int innerSign = 0)
    {
        float x0 = xc - t / 2f, x1 = xc + t / 2f; float cur = z0;
        Material[] fm = WallFaces(m, outer, 0, innerSign);
        if (gaps == null) gaps = new List<Gap>();
        gaps.Sort((g1, g2) => g1.a.CompareTo(g2.a));
        foreach (Gap g in gaps)
        {
            if (g.a > cur) MeshBox(p, n, x0, yb, cur, x1, yb + h, g.a, fm);
            if (g.y0 > 0f) MeshBox(p, n + "_bajo", x0, yb, g.a, x1, yb + g.y0, g.b, fm);
            if (g.y1 < h) MeshBox(p, n + "_alto", x0, yb + g.y1, g.a, x1, yb + h, g.b, fm);
            if (g.glass) Box(p, n + "_vidrio", xc - 0.02f, yb + g.y0, g.a, xc + 0.02f, yb + g.y1, g.b, glassM);
            cur = g.b;
        }
        if (cur < z1) MeshBox(p, n, x0, yb, cur, x1, yb + h, z1, fm);
    }

    // muro a lo largo de X (plano z = zc)
    static void WallX(Transform p, string n, float zc, float t, float x0, float x1, float yb, float h, Material m, List<Gap> gaps, Material outer = null, int innerSign = 0)
    {
        float z0 = zc - t / 2f, z1 = zc + t / 2f; float cur = x0;
        Material[] fm = WallFaces(m, outer, 2, innerSign);
        if (gaps == null) gaps = new List<Gap>();
        gaps.Sort((g1, g2) => g1.a.CompareTo(g2.a));
        foreach (Gap g in gaps)
        {
            if (g.a > cur) MeshBox(p, n, cur, yb, z0, g.a, yb + h, z1, fm);
            if (g.y0 > 0f) MeshBox(p, n + "_bajo", g.a, yb, z0, g.b, yb + g.y0, z1, fm);
            if (g.y1 < h) MeshBox(p, n + "_alto", g.a, yb + g.y1, z0, g.b, yb + h, z1, fm);
            if (g.glass) Box(p, n + "_vidrio", g.a, yb + g.y0, zc - 0.02f, g.b, yb + g.y1, zc + 0.02f, glassM);
            cur = g.b;
        }
        if (cur < x1) MeshBox(p, n, cur, yb, z0, x1, yb + h, z1, fm);
    }

    // hoja + pivote de una puerta cuyo origen (root) ya está colocado; el ancho va en el eje x local del root
    static Door FinishDoor(GameObject root, string name, float w, Material leafM, bool fire)
    {
        GameObject pivot = new GameObject("Pivote"); pivot.transform.SetParent(root.transform, false);
        GameObject leaf = MeshBox(pivot.transform, "Hoja", 0, 0, 0, w - 0.04f, 2.1f, 0.05f, leafM, true, false);
        leaf.transform.localPosition = new Vector3(w / 2f, 1.05f, 0f); leaf.transform.localRotation = Quaternion.identity;
        if (leafM == woodM)
        {
            // las dos ranuras de vidrio de las puertas de aula
            foreach (float dx in new[] { -0.17f, 0.17f })
            {
                GameObject gl = MeshBox(leaf.transform, "Visor", 0, 0, 0, 0.12f, 1.1f, 0.056f, doorGlassM, false, false);
                gl.transform.localPosition = new Vector3(dx * Mathf.Min(1f, w / 1.2f), 0.2f, 0f); gl.transform.localRotation = Quaternion.identity;
            }
        }
        leaf.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        BoxCollider tz = root.AddComponent<BoxCollider>(); tz.isTrigger = true; tz.center = new Vector3(w / 2f, 1f, 0f); tz.size = new Vector3(w + 0.8f, 2f, 2.2f);
        Door d = root.AddComponent<Door>(); d.leaf = pivot.transform; d.fireDoor = fire; d.roomName = name; d.startOpen = true;
        doors[name] = d;
        return d;
    }

    // puerta en un muro a lo largo de Z (abre hacia +x si swingEast)
    static Door MakeDoor(Transform p, string name, float xWall, float zMin, float zMax, float yb, bool swingEast, Material leafM, bool fire)
    {
        GameObject root = new GameObject("Puerta_" + name);
        root.transform.SetParent(p, false);
        root.transform.position = new Vector3(xWall, yb, swingEast ? zMin : zMax);
        root.transform.rotation = Quaternion.Euler(0, swingEast ? -90f : 90f, 0);
        return FinishDoor(root, name, zMax - zMin, leafM, fire);
    }

    // puerta en un muro a lo largo de X (abre hacia +z si swingNorth)
    static Door MakeDoorX(Transform p, string name, float zWall, float xMin, float xMax, float yb, bool swingNorth, Material leafM, bool fire)
    {
        GameObject root = new GameObject("Puerta_" + name);
        root.transform.SetParent(p, false);
        root.transform.position = new Vector3(swingNorth ? xMax : xMin, yb, zWall);
        root.transform.rotation = Quaternion.Euler(0, swingNorth ? 180f : 0f, 0);
        return FinishDoor(root, name, xMax - xMin, leafM, fire);
    }

    static void SetNotWalkable(Transform t)
    {
        NavMeshModifier m = t.gameObject.AddComponent<NavMeshModifier>(); m.overrideArea = true; m.area = 1;
    }
}
