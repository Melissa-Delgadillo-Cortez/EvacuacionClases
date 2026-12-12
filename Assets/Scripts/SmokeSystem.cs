using UnityEngine;

/// <summary>Humo por zonas (piso x tramo). Crece con los fuegos. Una capa gris baja desde el techo.</summary>
public class SmokeSystem : MonoBehaviour
{
    // Acceso global al sistema de humo.
    public static SmokeSystem I;
    // Los 3 tramos del edificio a lo largo del pasillo (lobby, tramo medio, tramo final).
    static readonly float[] segZ = { 0f, 20f, 44f, 54f };
    const float CeilH = 3.7f;
    // Densidad de humo (0 a 1) de cada zona: 5 pisos por 3 tramos.
    float[,] dens = new float[5, 3];
    // Una caja gris translúcida por zona que representa la capa de humo.
    Renderer[,] vis = new Renderer[5, 3];
    Material[,] mats = new Material[5, 3];

    // Dice en qué tramo cae una posición según su coordenada z.
    public static int SegOf(float z) { return z < 20f ? 0 : (z < 44f ? 1 : 2); }

    // Crea las 15 cajas de humo (invisibles al inicio y sin colisión).
    void Awake()
    {
        I = this;
        Material baseMat = Resources.Load<Material>("FICCT/Mat_HumoVol");
        for (int f = 0; f < 5; f++)
            for (int s = 0; s < 3; s++)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "Humo_P" + f + "_" + s;
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(transform, false);
                vis[f, s] = g.GetComponent<Renderer>();
                mats[f, s] = new Material(baseMat);
                vis[f, s].sharedMaterial = mats[f, s];
                vis[f, s].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                vis[f, s].enabled = false;
            }
    }

    // Grosor de la capa: más humo, más baja desde el techo.
    float Thick(float d) { return Mathf.Lerp(0.3f, 3.1f, d); }

    // Cada cuadro recalcula la densidad de cada zona sumando la influencia de cada fuego.
    void Update()
    {
        for (int f = 0; f < 5; f++)
            for (int s = 0; s < 3; s++)
            {
                float sum = 0f;
                foreach (FireSpot fs in FireSpot.All)
                {
                    int df = fs.floor - f;
                    // Los fuegos también afectan a los pisos de arriba (el humo sube): 100% mismo piso, 35% el de arriba, 10% dos pisos.
                    float wf = df == 0 ? 1f : (df == -1 ? 0.35f : (df == -2 ? 0.1f : 0f));   // el humo sube
                    if (wf == 0f) continue;
                    int ds = Mathf.Abs(fs.segment - s);
                    // Y a los tramos vecinos, con menos fuerza.
                    float ws = ds == 0 ? 1f : (ds == 1 ? 0.3f : 0.1f);
                    float w = fs.Strength * wf * ws;
                    // Una puerta cerrada contiene casi todo el humo.
                    if (fs.roomDoor != null && fs.roomDoor.IsClosed) w *= 0.12f;      // puerta cerrada contiene el humo
                    sum += w;
                }
                // La densidad sube despacio (20 s) y baja más rápido (hasta 6 s) hacia su valor objetivo.
                float target = 1f - Mathf.Exp(-sum * 1.3f);
                dens[f, s] = Mathf.MoveTowards(dens[f, s], target, Time.deltaTime * (target > dens[f, s] ? 0.02f : 0.06f));
                float d = dens[f, s];
                Renderer r = vis[f, s];
                r.enabled = d > 0.03f;
                if (!r.enabled) continue;
                float th = Thick(d);
                float y0 = f * 4f;
                float z0 = segZ[s], z1 = segZ[s + 1];
                // Coloca y estira la caja pegada al techo, con grosor y opacidad según la densidad.
                r.transform.position = new Vector3(0, y0 + CeilH - th / 2f, (z0 + z1) / 2f);
                r.transform.localScale = new Vector3(21.6f, th, z1 - z0 - 0.3f);
                mats[f, s].SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.17f, Mathf.Lerp(0.15f, 0.7f, d)));
            }
    }

    // Responde al jugador: cuánto humo hay en su posición y a qué altura empieza la capa.
    public void Sample(Vector3 head, out float density, out float bottom)
    {
        density = 0f; bottom = 99f;
        if (Mathf.Abs(head.x) > 11f || head.z < 0f || head.z > 54f) return;
        int f = Mathf.Clamp(Mathf.FloorToInt((head.y - 1f + 0.3f) / 4f), 0, 4);
        int s = SegOf(head.z);
        density = dens[f, s];
        bottom = f * 4f + CeilH - Thick(density);
    }
}
