using UnityEngine;

/// <summary>
/// Objeto que cae o se desplaza cuando algo con física lo golpea fuerte (un CPU lanzado, un extintor tirado,
/// o cualquier otro objeto que ya esté cayendo). Mientras nadie lo golpea está quieto (kinemático), como un mueble normal.
/// Al recibir un impacto pasa a tener física: sale empujado, vuelca y, si es una mesa, también suelta lo que tiene encima.
/// </summary>
public class Knockable : MonoBehaviour
{
    // threshold: velocidad mínima de impacto (m/s) para moverlo. mass: su peso. tip: cuánto vuelca (rad/s).
    // carries: es una mesa o repisa: al moverse suelta también lo que tiene encima.
    public float threshold = 2.5f, mass = 3f, tip = 3f; public bool carries;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = mass; rb.isKinematic = true;
    }

    // Caja que abarca todas las piezas con colisión del objeto (una mesa tiene varias).
    Bounds GetBounds()
    {
        Collider[] cs = GetComponentsInChildren<Collider>();
        Bounds b = cs.Length > 0 ? cs[0].bounds : new Bounds(transform.position, Vector3.one * 0.2f);
        for (int i = 1; i < cs.Length; i++) b.Encapsulate(cs[i].bounds);
        return b;
    }

    // Solo reacciona si está quieto (kinemático) y lo golpea un cuerpo con física, lo bastante rápido.
    float lastThud;
    void OnCollisionEnter(Collision c)
    {
        if (rb == null) return;
        // ya cayendo: cada golpe fuerte contra el piso u otro objeto suena
        if (!rb.isKinematic)
        {
            if (c.relativeVelocity.magnitude > 1.5f && Time.time - lastThud > 0.25f)
            { lastThud = Time.time; Fx.PlayAt(Fx.Crash(), transform.position, Mathf.Clamp01(c.relativeVelocity.magnitude / 6f)); }
            return;
        }
        Rigidbody o = c.rigidbody;
        if (o == null || o.isKinematic) return;
        float speed = c.relativeVelocity.magnitude;
        if (speed < threshold) return;
        Bounds b = GetBounds();
        // Lo empuja en la dirección en que venía el golpe (en horizontal); más fuerte si el que golpea pesa más que él.
        Vector3 dir = b.center - o.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.ProjectOnPlane(o.linearVelocity, Vector3.up);
        dir = dir.sqrMagnitude < 0.0001f ? Vector3.forward : dir.normalized;
        float v = Mathf.Clamp(speed * o.mass / (o.mass + mass) * 1.4f, 1f, 7f);
        Release(dir * v + Vector3.up * 0.6f, dir, b, true);
    }

    // Lo vuelve un objeto con física: sale con esa velocidad, vuelca y, si carga cosas encima, también las suelta.
    void Release(Vector3 vel, Vector3 dir, Bounds b, bool sound)
    {
        rb.isKinematic = false; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.WakeUp();
        rb.linearVelocity = vel;
        rb.angularVelocity = Vector3.Cross(Vector3.up, dir) * tip + Random.insideUnitSphere * 0.4f;
        if (sound) { lastThud = Time.time; Fx.PlayAt(Fx.Crash(), b.center, 1f); }
        if (!carries) return;
        // suelta todo lo que estaba apoyado encima de la mesa (monitores, CPU...): cae junto con ella
        Collider[] hits = Physics.OverlapBox(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z), new Vector3(b.extents.x, 0.3f, b.extents.z), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider h in hits)
        {
            Knockable k = h.GetComponentInParent<Knockable>();
            if (k != null && k != this && k.rb != null && k.rb.isKinematic) k.Drop();
        }
    }

    // Cae sin recibir golpe (porque lo que lo sostenía se movió).
    public void Drop() { Release(Vector3.zero, Vector3.forward, GetBounds(), false); }
}
