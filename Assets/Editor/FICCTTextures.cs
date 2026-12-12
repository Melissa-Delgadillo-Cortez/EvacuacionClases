using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Texturas procedurales (sin imágenes externas): se generan por código, se guardan como PNG en
/// Assets/Texturas/Gen y se importan con los ajustes correctos (sRGB, normal map, mipmaps, anisotropía).
/// Todas son repetibles (tileables) y se usan con UV en metros, así que el tamaño real lo da el tiling del material.
/// </summary>
public static class FICCTTextures
{
    const string Dir = "Assets/Texturas/Gen/";

    // ------------------------------------------------------------ ruido repetible
    static int Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
    static float Rnd(int x, int y, int seed) { return (Hash(x, y, seed) & 0xFFFFFF) / 16777215f; }

    /// <summary>Ruido de valor repetible: u,v en [0,1), px/py = celdas en cada eje.</summary>
    static float VNoise(float u, float v, int px, int py, int seed)
    {
        float x = u * px, y = v * py;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int x0 = ((xi % px) + px) % px, x1 = (x0 + 1) % px, y0 = ((yi % py) + py) % py, y1 = (y0 + 1) % py;
        float a = Mathf.Lerp(Rnd(x0, y0, seed), Rnd(x1, y0, seed), fx);
        float b = Mathf.Lerp(Rnd(x0, y1, seed), Rnd(x1, y1, seed), fx);
        return Mathf.Lerp(a, b, fy);
    }

    static float Fbm(float u, float v, int px, int py, int octaves, int seed)
    {
        float amp = 0.5f, sum = 0f, norm = 0f; int ax = px, ay = py;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * VNoise(u, v, ax, ay, seed + 17 * i); norm += amp; amp *= 0.5f; ax *= 2; ay *= 2;
        }
        return sum / norm;
    }

    static float Frac(float x) { return x - Mathf.Floor(x); }
    static float Sm(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    static Color Gray(float g, float tint = 0f) { return new Color(g + tint, g + tint * 0.6f, g, 1f); }

    // ------------------------------------------------------------ escritura
    static Texture2D Bake(string name, int size, Func<float, float, Color> f, bool normal, Func<float, float, float> height, float strength)
    {
        Directory.CreateDirectory(Dir);
        Color32[] px = new Color32[size * size];
        if (!normal)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = f((x + 0.5f) / size, (y + 0.5f) / size);
        }
        else
        {
            float[] h = new float[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) h[y * size + x] = height((x + 0.5f) / size, (y + 0.5f) / size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float hl = h[y * size + (x + size - 1) % size], hr = h[y * size + (x + 1) % size];
                    float hd = h[((y + size - 1) % size) * size + x], hu = h[((y + 1) % size) * size + x];
                    Vector3 n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
        }
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        string path = Dir + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D Color2(string n, int size, Func<float, float, Color> f) { return Bake(n, size, f, false, null, 0f); }
    static Texture2D Norm(string n, int size, Func<float, float, float> h, float strength) { return Bake(n + "_N", size, null, true, h, strength); }

    // ------------------------------------------------------------ catálogo
    public class Set { public Texture2D woodN, metalN, ceilingN, fabricN, skin, skinN, denim, denimN, ceramic, ceramicN, ceiling, paint, paintN, paintExt, concrete, concreteN, wood, grass, grassN, paver, paverN, metal, curtain, curtainN, fabric, leaves, laminate, granite, pilar, greenTile, brick; }

    public static Set Generate()
    {
        Set s = new Set();
        const int N = 1024;

        // Cerámica porcelanato gris claro 60x60 cm con juntas (la textura cubre 2x2 piezas = 1.2 m)
        Func<float, float, float> ceramicH = (u, v) =>
        {
            float tu = Frac(u * 2f), tv = Frac(v * 2f);
            float d = Mathf.Min(Mathf.Min(tu, 1f - tu), Mathf.Min(tv, 1f - tv));
            return Sm(0.004f, 0.026f, d) * 0.9f + Fbm(u, v, 64, 64, 2, 3) * 0.06f;
        };
        s.ceramic = Color2("Ceramica", N, (u, v) =>
        {
            float tu = u * 2f, tv = v * 2f; float fu = Frac(tu), fv = Frac(tv);
            int ix = Mathf.FloorToInt(tu), iy = Mathf.FloorToInt(tv);
            float d = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            float tile = 0.93f + 0.07f * Rnd(ix, iy, 5);
            float cloud = (Fbm(u, v, 4, 4, 4, 11) - 0.5f) * 0.07f;
            float fine = (Rnd((int)(u * N), (int)(v * N), 21) - 0.5f) * 0.035f;
            float vein = Mathf.Pow(Mathf.Abs(Mathf.Sin((u * 3f + v * 1.7f + Fbm(u, v, 3, 3, 3, 31) * 2.5f) * Mathf.PI * 2f)), 14f) * 0.03f;
            float g = 0.735f * tile + cloud + fine - vein;
            float bevel = Sm(0.026f, 0.05f, d); g *= Mathf.Lerp(0.93f, 1f, bevel);
            float grout = 1f - Sm(0.004f, 0.016f, d);
            Color c = Gray(g, 0.004f);
            return Color.Lerp(c, new Color(0.46f, 0.46f, 0.47f), grout);
        });
        s.ceramicN = Norm("Ceramica", N, ceramicH, 6f);

        // Cielo raso: placas 60x60 blancas con juntas finas y micro-perforado
        s.ceiling = Color2("CieloRaso", N, (u, v) =>
        {
            float fu = Frac(u * 2f), fv = Frac(v * 2f); float d = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            float g = 0.955f + (Rnd((int)(u * N), (int)(v * N), 41) - 0.5f) * 0.04f + (Fbm(u, v, 6, 6, 3, 43) - 0.5f) * 0.03f;
            float hole = (Rnd((int)(u * N / 3f), (int)(v * N / 3f), 47) > 0.86f) ? 0.045f : 0f;
            float line = 1f - Sm(0.002f, 0.01f, d);
            return Gray(Mathf.Lerp(g - hole, 0.78f, line * 0.8f));
        });

        // Pintura blanca de interior (yeso con leve manchado)
        s.paint = Color2("PinturaBlanca", N, (u, v) =>
        {
            float g = 0.935f + (Fbm(u, v, 3, 3, 4, 51) - 0.5f) * 0.022f + (Rnd((int)(u * N), (int)(v * N), 53) - 0.5f) * 0.008f
                      - Mathf.Pow(Fbm(u, v, 2, 6, 3, 57), 3f) * 0.012f;
            return new Color(g, g, g * 0.985f, 1f);
        });
        s.paintN = Norm("PinturaBlanca", N, (u, v) => Fbm(u, v, 48, 48, 3, 59), 0.25f);

        // Pared exterior: pintura crema con chorreados de suciedad y poros
        s.paintExt = Color2("PinturaExterior", N, (u, v) =>
        {
            float streak = Mathf.Pow(Fbm(u, v, 14, 2, 4, 61), 2.2f) * 0.16f;
            float g = 0.90f + (Fbm(u, v, 3, 3, 4, 63) - 0.5f) * 0.08f - streak + (Rnd((int)(u * N), (int)(v * N), 65) - 0.5f) * 0.03f;
            return new Color(g * 0.98f, g * 0.94f, g * 0.80f, 1f);
        });

        // Concreto visto
        Func<float, float, float> concH = (u, v) => Fbm(u, v, 24, 24, 5, 71) * 0.8f + (Rnd((int)(u * N), (int)(v * N), 73) * 0.2f);
        s.concrete = Color2("Concreto", N, (u, v) =>
        {
            float g = 0.60f + (Fbm(u, v, 4, 4, 5, 75) - 0.5f) * 0.14f + (Rnd((int)(u * N), (int)(v * N), 77) - 0.5f) * 0.07f;
            float pore = Sm(0.80f, 0.93f, Fbm(u, v, 60, 60, 2, 79)); g -= pore * 0.22f;
            return Gray(g);
        });
        s.concreteN = Norm("Concreto", N, concH, 2.2f);

        // Madera (veta vertical, tono nogal)
        s.wood = Color2("Madera", N, (u, v) =>
        {
            float warp = Fbm(u, v, 3, 2, 4, 81);
            float ring = 0.5f + 0.5f * Mathf.Sin((u * 11f + warp * 4.5f) * Mathf.PI * 2f);
            float fine = Fbm(u, v, 40, 3, 3, 83);
            float t = Mathf.Clamp01(ring * 0.55f + fine * 0.45f);
            Color dark = new Color(0.20f, 0.105f, 0.05f), light = new Color(0.46f, 0.28f, 0.14f);
            Color c = Color.Lerp(dark, light, t);
            float pore = Sm(0.72f, 0.9f, Fbm(u, v, 90, 4, 2, 85)); c *= 1f - pore * 0.25f;
            return c;
        });

        // Pasto
        s.grass = Color2("Pasto", N, (u, v) =>
        {
            float a = Fbm(u, v, 5, 5, 4, 91), b = Rnd((int)(u * N), (int)(v * N), 93), blade = Fbm(u, v, 120, 120, 2, 95);
            float g = 0.55f + a * 0.5f + (blade - 0.5f) * 0.45f + (b - 0.5f) * 0.18f;
            Color c = new Color(0.17f, 0.36f, 0.10f) * g;
            Color dry = new Color(0.45f, 0.45f, 0.18f); c = Color.Lerp(c, dry * g * 0.8f, Sm(0.62f, 0.85f, Fbm(u, v, 3, 3, 3, 97)) * 0.5f);
            c.a = 1f; return c;
        });
        s.grassN = Norm("Pasto", N, (u, v) => Fbm(u, v, 110, 110, 3, 99), 2.5f);

        // Pavimento: losetas de hormigón 50x50 con juntas (la textura cubre 4x4 piezas = 2 m)
        Func<float, float, float> paverH = (u, v) =>
        {
            float fu = Frac(u * 4f), fv = Frac(v * 4f); float d = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            return Sm(0.006f, 0.03f, d) * 0.8f + Fbm(u, v, 80, 80, 3, 101) * 0.25f;
        };
        s.paver = Color2("Pavimento", N, (u, v) =>
        {
            float tu = u * 4f, tv = v * 4f; float fu = Frac(tu), fv = Frac(tv);
            float d = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            float tile = 0.92f + 0.08f * Rnd(Mathf.FloorToInt(tu), Mathf.FloorToInt(tv), 103);
            float g = 0.60f * tile + (Fbm(u, v, 6, 6, 4, 105) - 0.5f) * 0.10f + (Rnd((int)(u * N), (int)(v * N), 107) - 0.5f) * 0.07f;
            float joint = 1f - Sm(0.006f, 0.022f, d);
            return Color.Lerp(Gray(g), new Color(0.27f, 0.27f, 0.26f), joint);
        });
        s.paverN = Norm("Pavimento", N, paverH, 4f);

        // Metal cepillado
        s.metal = Color2("Metal", N, (u, v) =>
        {
            float streak = Fbm(u, v, 3, 220, 3, 111);
            float g = 0.58f + (streak - 0.5f) * 0.07f + (Fbm(u, v, 6, 6, 3, 113) - 0.5f) * 0.04f;
            return Gray(g, -0.01f);
        });

        // Cortina azul marino con pliegues verticales y trama de tela
        Func<float, float, float> curtH = (u, v) => 0.5f + 0.5f * Mathf.Sin((u * 8f + (Fbm(u, v, 2, 1, 3, 121) - 0.5f) * 0.9f) * Mathf.PI * 2f);
        s.curtain = Color2("Cortina", N, (u, v) =>
        {
            float fold = curtH(u, v);
            float weave = 0.93f + 0.07f * Mathf.Sin(u * N * 1.6f) * Mathf.Sin(v * N * 1.6f);
            float shade = Mathf.Lerp(0.45f, 1.1f, fold) * weave * (0.95f + 0.1f * Fbm(u, v, 4, 8, 2, 123));
            return new Color(0.085f * shade * 1.15f, 0.105f * shade * 1.15f, 0.30f * shade, 1f);
        });
        s.curtainN = Norm("Cortina", N, curtH, 3.2f);

        // Tela genérica en escala de gris (se tiñe con el color del material): ropa, sillones
        s.fabric = Color2("Tela", N, (u, v) =>
        {
            float w = 0.88f + 0.12f * Mathf.Sin(u * 96f * Mathf.PI * 2f) * Mathf.Sin(v * 96f * Mathf.PI * 2f);
            float g = w * (0.92f + 0.08f * Fbm(u, v, 8, 8, 3, 131));
            return Gray(g);
        });

        // Hojas de árbol
        s.leaves = Color2("Hojas", N, (u, v) =>
        {
            float a = Fbm(u, v, 8, 8, 4, 141), b = Fbm(u, v, 40, 40, 3, 143);
            float g = 0.5f + a * 0.6f + (b - 0.5f) * 0.5f;
            return new Color(0.10f * g, 0.30f * g, 0.08f * g, 1f);
        });

        // Laminado de mesa (blanco hueso, casi liso)
        s.laminate = Color2("Laminado", N, (u, v) =>
        {
            float g = 0.93f + (Rnd((int)(u * N), (int)(v * N), 151) - 0.5f) * 0.02f + (Fbm(u, v, 5, 5, 3, 153) - 0.5f) * 0.025f;
            return Gray(g);
        });

        // ---- relieve y texturas extra (más detalle realista) ----
        // Relieve de la veta de la madera y poros
        s.woodN = Norm("Madera", N, (u, v) =>
        {
            float warp = Fbm(u, v, 3, 2, 4, 81);
            float ring = 0.5f + 0.5f * Mathf.Sin((u * 11f + warp * 4.5f) * Mathf.PI * 2f);
            return ring * 0.5f + Fbm(u, v, 90, 4, 2, 85) * 0.5f;
        }, 1.6f);
        // Metal cepillado: rayitas finas
        s.metalN = Norm("Metal", N, (u, v) => Fbm(u, v, 3, 260, 3, 111) * 0.7f + Rnd((int)(u * N), (int)(v * N), 117) * 0.3f, 0.9f);
        // Cielo raso: juntas hundidas y micro-perforado
        s.ceilingN = Norm("CieloRaso", N, (u, v) =>
        {
            float fu = Frac(u * 2f), fv = Frac(v * 2f); float d = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            float hole = (Rnd((int)(u * N / 3f), (int)(v * N / 3f), 47) > 0.86f) ? 0f : 0.15f;
            return Sm(0.002f, 0.014f, d) * 0.8f + hole;
        }, 3f);
        // Trama de tejido de la tela
        s.fabricN = Norm("Tela", N, (u, v) => 0.5f + 0.5f * Mathf.Sin(u * 96f * Mathf.PI * 2f) * Mathf.Sin(v * 96f * Mathf.PI * 2f), 1.2f);

        // Piel: tono casi uniforme con poros y rubor (se tiñe con el color de cada persona)
        s.skin = Color2("Piel", N, (u, v) =>
        {
            float g = 0.93f + (Fbm(u, v, 4, 4, 4, 161) - 0.5f) * 0.10f + (Rnd((int)(u * N), (int)(v * N), 163) - 0.5f) * 0.04f;
            float pore = Sm(0.78f, 0.92f, Fbm(u, v, 70, 70, 2, 165)) * 0.07f;
            float blush = Sm(0.45f, 0.75f, Fbm(u, v, 2, 2, 3, 167)) * 0.05f;
            return new Color(g - pore + blush, g - pore - blush * 0.4f, g - pore - blush * 0.8f, 1f);
        });
        s.skinN = Norm("Piel", N, (u, v) => Fbm(u, v, 80, 80, 3, 169), 0.5f);

        // Jean: trama diagonal azul con desgaste
        Func<float, float, float> denimH = (u, v) =>
        {
            float diag = 0.5f + 0.5f * Mathf.Sin((u + v) * 140f * Mathf.PI * 2f);
            return diag * 0.7f + Fbm(u, v, 20, 20, 2, 171) * 0.3f;
        };
        s.denim = Color2("Jean", N, (u, v) =>
        {
            float h = denimH(u, v);
            float wear = Fbm(u, v, 5, 7, 4, 173);
            float g = 0.78f + h * 0.22f - Sm(0.6f, 0.85f, wear) * 0.18f;
            return new Color(0.75f * g, 0.85f * g, 1.0f * g, 1f);
        });
        s.denimN = Norm("Jean", N, denimH, 1.4f);

        // Granito de la escalera: fondo pardo-grisáceo con granos oscuros, claros y rojizos
        s.granite = Color2("Granito", N, (u, v) =>
        {
            float big = Fbm(u, v, 5, 5, 4, 181);
            float sp = Rnd((int)(u * N / 2f), (int)(v * N / 2f), 183), sp2 = Rnd((int)(u * N / 3f), (int)(v * N / 3f), 187);
            Color c = Color.Lerp(new Color(0.46f, 0.41f, 0.33f), new Color(0.62f, 0.58f, 0.50f), big);
            if (sp > 0.82f) c = Color.Lerp(c, new Color(0.08f, 0.07f, 0.06f), 0.85f);
            else if (sp2 > 0.86f) c = Color.Lerp(c, new Color(0.92f, 0.90f, 0.84f), 0.8f);
            else if (sp > 0.70f) c = Color.Lerp(c, new Color(0.32f, 0.20f, 0.12f), 0.5f);
            c.a = 1f; return c;
        });

        // Pintura gris oscuro rugosa (pilares de la entrada y pared de los ascensores)
        s.pilar = Color2("PinturaGris", N, (u, v) =>
        {
            float g = 0.30f + (Fbm(u, v, 4, 4, 4, 201) - 0.5f) * 0.06f + (Rnd((int)(u * N), (int)(v * N), 203) - 0.5f) * 0.05f
                      - Mathf.Pow(Fbm(u, v, 3, 8, 3, 205), 3f) * 0.05f;
            return new Color(g, g * 1.02f, g * 1.04f, 1f);
        });

        // Baldosa verde pequeña (camino de la entrada), con desgaste
        s.greenTile = Color2("BaldosaVerde", N, (u, v) =>
        {
            float tu = u * 16f, tv = v * 16f, fu = Frac(tu), fv = Frac(tv);
            float d = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            float wear = Fbm(u, v, 6, 6, 4, 191), g = 0.8f + 0.2f * Rnd(Mathf.FloorToInt(tu), Mathf.FloorToInt(tv), 193);
            Color c = new Color(0.13f, 0.50f, 0.26f) * g; c.a = 1f;
            c = Color.Lerp(c, new Color(0.55f, 0.62f, 0.55f), Sm(0.55f, 0.8f, wear) * 0.5f);
            return Color.Lerp(c, new Color(0.62f, 0.64f, 0.60f), 1f - Sm(0.03f, 0.12f, d));
        });

        // Ladrillo terracota en hiladas
        s.brick = Color2("Ladrillo", N, (u, v) =>
        {
            float row = Mathf.Floor(v * 8f), tu = u * 4f + (row % 2f) * 0.5f, fu = Frac(tu), fv = Frac(v * 8f);
            float d = Mathf.Min(Mathf.Min(fu, 1f - fu) * 2f, Mathf.Min(fv, 1f - fv));
            float tone = 0.85f + 0.3f * Rnd(Mathf.FloorToInt(tu), (int)row, 211) + (Fbm(u, v, 20, 20, 2, 213) - 0.5f) * 0.1f;
            Color c = new Color(0.62f, 0.27f, 0.17f) * tone; c.a = 1f;
            return Color.Lerp(c, new Color(0.66f, 0.62f, 0.55f), 1f - Sm(0.02f, 0.07f, d));
        });

        AssetDatabase.SaveAssets();
        return s;
    }
}
