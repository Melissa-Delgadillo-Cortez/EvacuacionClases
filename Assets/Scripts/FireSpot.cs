using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Un foco de incendio. Pequeño: se apaga con el extintor. Grande: no se apaga y obliga a evacuar.</summary>
public class FireSpot : MonoBehaviour
{
    // Lista de todos los fuegos activos (la usa el sistema de humo).
    public static List<FireSpot> All = new List<FireSpot>();
    // En qué piso y tramo del edificio está, y la puerta del aula si está dentro de una.
    public int floor, segment; public Door roomDoor;
    // Tamaño del fuego: crece con el tiempo. A partir de 1.15 ya es grande.
    public float size = 0.55f, growTime = 42f;
    // Fuego grande: el extintor ya no lo apaga.
    public bool Large { get { return size >= 1.15f; } }
    // Vida del fuego (el extintor la baja) y partes visuales: llamas, humo, luz y obstáculo para las personas.
    float hp = 1f, age; bool dying; Light lamp; ParticleSystem flames, smoke; NavMeshObstacle obs;

    // Crea todo por código: zona de contacto, llamas, humo y una luz naranja. Crece en 36-48 s.
    void Awake()
    {
        growTime = Random.Range(36f, 48f);
        SphereCollider c = gameObject.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 0.9f; c.center = Vector3.up * 0.6f;
        flames = Fx.Fire(transform); smoke = Fx.Smoke(transform);
        GameObject lg = new GameObject("Luz"); lg.transform.SetParent(transform, false); lg.transform.localPosition = Vector3.up * 1f;
        lamp = lg.AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1f, 0.5f, 0.15f); lamp.range = 7f; lamp.intensity = 2.5f;
        All.Add(this); Scale();
    }

    void OnDestroy() { All.Remove(this); }

    void Scale() { transform.localScale = Vector3.one * size; }

    // Fuerza de 0 a 1 que usa el humo para saber cuánto producir.
    public float Strength { get { return Mathf.Clamp01(size / 1.5f); } }

    // El extintor le quita vida y lo achica. Devuelve false si es grande (no se puede apagar).
    public bool Spray(float dt)
    {
        if (dying) return true;
        if (Large) return false;
        hp -= dt * 0.4f;
        size = Mathf.Max(0.3f, size - dt * 0.1f);
        if (hp <= 0f) StartCoroutine(Die());
        return true;
    }

    // Le cae algo combustible (un CPU lanzado por el jugador): el fuego crece de golpe, se recupera y suelta más llamas y humo.
    public void Feed(float amount)
    {
        if (dying) return;
        size = Mathf.Min(2.4f, size + amount); hp = 1f; Scale();
        flames.Emit(30); smoke.Emit(20);
        Hud.I.Msg(Large ? "¡El fuego se hizo enorme! Ya no se puede apagar con el extintor: ¡evacúa!" : "¡El CPU alimentó el fuego! Las llamas crecieron.", 4f);
    }

    // Se apaga: detiene llamas, humo y luz, avisa al jugador y se destruye a los 3 s.
    IEnumerator Die()
    {
        dying = true;
        var em = flames.emission; em.enabled = false; var em2 = smoke.emission; em2.enabled = false;
        lamp.enabled = false;
        Hud.I.Msg("¡Apagaste el fuego!", 2f);
        GetComponent<SphereCollider>().enabled = false;
        All.Remove(this);
        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }

    // Cada cuadro: se recupera algo de vida, crece, titila la luz y quema al jugador si está cerca.
    void Update()
    {
        if (dying) return;
        age += Time.deltaTime;
        hp = Mathf.Min(1f, hp + Time.deltaTime * 0.03f);
        if (size < 1.5f) { size = Mathf.Min(1.5f, size + Time.deltaTime * (0.95f / growTime)); Scale(); }
        // Al hacerse grande se vuelve un obstáculo: las personas lo rodean y recalculan su ruta.
        if (Large && obs == null)
        {
            obs = gameObject.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Capsule; obs.radius = 1.1f; obs.height = 2f; obs.center = Vector3.up; obs.carving = true;
            NpcAgent.NotifyRouteChanged();
        }
        // La luz titila y se hace más fuerte y amplia con el tamaño.
        lamp.intensity = 2f + Mathf.PerlinNoise(Time.time * 6f, age) * 2f * size;
        lamp.range = 4f + 4f * size;
        PlayerController p = PlayerController.I;
        if (p != null && !p.dead)
        {
            // Daño por calor al jugador: más fuerte cuanto más cerca y mayor sea el fuego (solo en el mismo piso).
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 2.5f)
            {
                d.y = 0; float r = (Large ? 3.2f : 1.7f) * (0.6f + 0.4f * size);
                if (d.magnitude < r) p.Damage((Large ? 22f : 10f) * (1f - d.magnitude / r) * Time.deltaTime);
            }
        }
    }
}
