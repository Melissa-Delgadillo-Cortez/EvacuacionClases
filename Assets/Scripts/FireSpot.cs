using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// foco de incendio: si es chico se apaga con el extintor, si es grande hay que evacuar
public class FireSpot : MonoBehaviour
{
    public static List<FireSpot> All = new List<FireSpot>();
    public int floor, segment; public Door roomDoor;
    // de 1.15 para arriba ya cuenta como grande
    public float size = 0.55f, growTime = 42f;
    public bool Large { get { return size >= 1.15f; } }
    // 1 normal, sube cuando le caen cpu
    public float density = 1f;
    float hp = 1f, age; bool dying; Light lamp; ParticleSystem flames, smoke; NavMeshObstacle obs; AudioSource crackle;

    void Awake()
    {
        growTime = Random.Range(36f, 48f);
        SphereCollider c = gameObject.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 0.9f; c.center = Vector3.up * 0.6f;
        flames = Fx.Fire(transform); smoke = Fx.Smoke(transform);
        GameObject lg = new GameObject("Luz"); lg.transform.SetParent(transform, false); lg.transform.localPosition = Vector3.up * 1f;
        lamp = lg.AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1f, 0.5f, 0.15f); lamp.range = 7f; lamp.intensity = 2.5f;
        crackle = gameObject.AddComponent<AudioSource>();
        crackle.clip = Fx.Crackle(); crackle.loop = true; crackle.spatialBlend = 1f; crackle.minDistance = 2f; crackle.maxDistance = 22f;
        crackle.rolloffMode = AudioRolloffMode.Linear; crackle.volume = 0.5f; crackle.time = Random.value * 2f; crackle.Play();
        All.Add(this); Scale();
    }

    void OnDestroy() { All.Remove(this); }

    void Scale() { transform.localScale = Vector3.one * size; }

    public float Strength { get { return Mathf.Clamp01(size / 1.5f) * Mathf.Sqrt(density); } }

    // devuelve false si es grande, ahi el extintor ya no sirve
    public bool Spray(float dt)
    {
        if (dying) return true;
        if (Large) return false;
        hp -= dt * 0.4f;
        size = Mathf.Max(0.3f, size - dt * 0.1f);
        if (hp <= 0f) StartCoroutine(Die());
        return true;
    }

    // un cpu lanzado lo hace crecer de golpe y suelta mas humo
    public void Feed(float amount)
    {
        if (dying) return;
        size = Mathf.Min(2.4f, size + amount); hp = 1f; Scale();
        density = Mathf.Min(3.5f, density + 1f); ApplyDensity();
        flames.Emit(70); smoke.Emit(45);
        Hud.I.Msg(Large ? "¡El fuego se hizo enorme y muy denso! Ya no se puede apagar con el extintor: ¡evacúa!" : "¡El CPU alimentó el fuego! Las llamas crecieron y hay más humo.", 4f);
    }

    void ApplyDensity()
    {
        var fm = flames.main; fm.maxParticles = Mathf.RoundToInt(200f * density); fm.startSize = new ParticleSystem.MinMaxCurve(0.5f * (0.8f + 0.2f * density), 1.0f * (0.8f + 0.2f * density));
        var fe = flames.emission; fe.rateOverTime = 34f * density;
        var sm = smoke.main; sm.maxParticles = Mathf.RoundToInt(150f * density); sm.startSize = new ParticleSystem.MinMaxCurve(0.8f * (0.8f + 0.2f * density), 1.4f * (0.8f + 0.2f * density));
        var se = smoke.emission; se.rateOverTime = 7f * density;
    }

    IEnumerator Die()
    {
        dying = true;
        var em = flames.emission; em.enabled = false; var em2 = smoke.emission; em2.enabled = false;
        lamp.enabled = false;
        Hud.I.Msg("¡Apagaste el fuego!", 2f);
        GetComponent<SphereCollider>().enabled = false;
        All.Remove(this);
        // si no queda ningun fuego ni otro por empezar en 10 s, se da por cumplida la mision
        bool soon = FireManager.I != null && FireManager.I.nextAt > Time.time && FireManager.I.nextAt - Time.time < 10f;
        if (All.Count == 0 && !soon && GameManager.I != null) GameManager.I.CompleteMission("fuego");
        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }

    void Update()
    {
        if (dying) return;
        age += Time.deltaTime;
        hp = Mathf.Min(1f, hp + Time.deltaTime * 0.03f);
        if (size < 1.5f) { size = Mathf.Min(1.5f, size + Time.deltaTime * (0.95f / growTime)); Scale(); }
        // ya grande estorba: la gente lo rodea (carving recalcula la ruta)
        if (Large && obs == null)
        {
            obs = gameObject.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Capsule; obs.radius = 1.1f; obs.height = 2f; obs.center = Vector3.up; obs.carving = true;
            NpcAgent.NotifyRouteChanged();
        }
        lamp.intensity = (2f + Mathf.PerlinNoise(Time.time * 6f, age) * 2f * size) * (0.75f + 0.25f * density);
        lamp.range = 4f + 4f * size;
        PlayerController p = PlayerController.I;
        if (p != null && !p.dead)
        {
            // calor: mas daño mientras mas cerca y mas grande, solo en el mismo piso
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 2.5f)
            {
                d.y = 0; float r = (Large ? 3.2f : 1.7f) * (0.6f + 0.4f * size);
                if (d.magnitude < r) p.Damage((Large ? 22f : 10f) * (1f - d.magnitude / r) * Time.deltaTime);
            }
        }
    }
}
