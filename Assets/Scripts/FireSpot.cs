using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Un foco de incendio. Pequeño: se apaga con el extintor. Grande: no se apaga y obliga a evacuar.</summary>
public class FireSpot : MonoBehaviour
{
    public static List<FireSpot> All = new List<FireSpot>();
    public int floor, segment; public Door roomDoor;
    public float size = 0.55f, growTime = 42f;
    public bool Large { get { return size >= 1.15f; } }
    float hp = 1f, age; bool dying; Light lamp; ParticleSystem flames, smoke; NavMeshObstacle obs;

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

    public float Strength { get { return Mathf.Clamp01(size / 1.5f); } }

    public bool Spray(float dt)
    {
        if (dying) return true;
        if (Large) return false;
        hp -= dt * 0.4f;
        size = Mathf.Max(0.3f, size - dt * 0.1f);
        if (hp <= 0f) StartCoroutine(Die());
        return true;
    }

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

    void Update()
    {
        if (dying) return;
        age += Time.deltaTime;
        hp = Mathf.Min(1f, hp + Time.deltaTime * 0.03f);
        if (size < 1.5f) { size = Mathf.Min(1.5f, size + Time.deltaTime * (0.95f / growTime)); Scale(); }
        if (Large && obs == null)
        {
            obs = gameObject.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Capsule; obs.radius = 1.1f; obs.height = 2f; obs.center = Vector3.up; obs.carving = true;
            NpcAgent.NotifyRouteChanged();
        }
        lamp.intensity = 2f + Mathf.PerlinNoise(Time.time * 6f, age) * 2f * size;
        lamp.range = 4f + 4f * size;
        PlayerController p = PlayerController.I;
        if (p != null && !p.dead)
        {
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 2.5f)
            {
                d.y = 0; float r = (Large ? 3.2f : 1.7f) * (0.6f + 0.4f * size);
                if (d.magnitude < r) p.Damage((Large ? 22f : 10f) * (1f - d.magnitude / r) * Time.deltaTime);
            }
        }
    }
}
