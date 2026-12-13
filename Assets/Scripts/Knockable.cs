using UnityEngine;

// objeto que cae cuando algo con fisica lo golpea fuerte. mientras nadie lo toca queda quieto (kinematic)
public class Knockable : MonoBehaviour
{
    // threshold: velocidad minima del golpe. tip: cuanto vuelca. carries: mesa, suelta lo que tiene encima
    public float threshold = 2.5f, mass = 3f, tip = 3f; public bool carries;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = mass; rb.isKinematic = true;
    }

    Bounds GetBounds()
    {
        Collider[] cs = GetComponentsInChildren<Collider>();
        Bounds b = cs.Length > 0 ? cs[0].bounds : new Bounds(transform.position, Vector3.one * 0.2f);
        for (int i = 1; i < cs.Length; i++) b.Encapsulate(cs[i].bounds);
        return b;
    }

    float lastThud;
    void OnCollisionEnter(Collision c)
    {
        if (rb == null) return;
        // si ya se esta moviendo solo suena el golpe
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
        // lo empuja en la direccion del golpe, mas fuerte si el otro pesa mas
        Vector3 dir = b.center - o.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.ProjectOnPlane(o.linearVelocity, Vector3.up);
        dir = dir.sqrMagnitude < 0.0001f ? Vector3.forward : dir.normalized;
        float v = Mathf.Clamp(speed * o.mass / (o.mass + mass) * 1.4f, 1f, 7f);
        Release(dir * v + Vector3.up * 0.6f, dir, b, true);
    }

    void Release(Vector3 vel, Vector3 dir, Bounds b, bool sound)
    {
        rb.isKinematic = false; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.WakeUp();
        rb.linearVelocity = vel;
        rb.angularVelocity = Vector3.Cross(Vector3.up, dir) * tip + Random.insideUnitSphere * 0.4f;
        if (sound) { lastThud = Time.time; Fx.PlayAt(Fx.Crash(), b.center, 1f); }
        if (!carries) return;
        // lo que estaba encima de la mesa (monitores, cpu) cae con ella
        Collider[] hits = Physics.OverlapBox(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z), new Vector3(b.extents.x, 0.3f, b.extents.z), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider h in hits)
        {
            Knockable k = h.GetComponentInParent<Knockable>();
            if (k != null && k != this && k.rb != null && k.rb.isKinematic) k.Drop();
        }
    }

    public void Drop() { Release(Vector3.zero, Vector3.forward, GetBounds(), false); }
}
