using UnityEngine;

// cpu que se toma con E, se lanza (clic derecho o G) o se suelta (Q). si cae en un fuego lo alimenta y se quema
public class CpuPickup : Interactable
{
    public static CpuPickup held;
    const float ThrowSpeed = 11f, FireGrowth = 0.4f;

    Rigidbody rb; Collider col;
    // thrown: solo los lanzados o soltados pueden alimentar el fuego
    bool thrown, burned; float burnT;

    void Awake() { rb = GetComponent<Rigidbody>(); col = GetComponent<Collider>(); }
    void OnDestroy() { if (held == this) held = null; }

    public override bool CanInteract(PlayerController p) { return held == null && !burned && !p.dead; }
    public override string Prompt(PlayerController p) { return "E: Tomar CPU"; }

    public override void Interact(PlayerController p)
    {
        held = this; thrown = false;
        rb.isKinematic = true; col.enabled = false;
        transform.SetParent(p.cam.transform, false);
        transform.localPosition = new Vector3(0.3f, -0.3f, 0.65f);
        transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
        Fx.PlayBeep(transform.position, 500f);
        Hud.I.Msg("Tienes un CPU. Clic derecho (o G) para lanzarlo al fuego; Q para soltarlo.", 5f);
    }

    void Update()
    {
        if (burned) { burnT -= Time.deltaTime; if (burnT <= 0f) Destroy(gameObject); return; }
        if (held != this) return;
        PlayerController p = PlayerController.I;
        if (p == null || p.dead || Time.timeScale == 0f || Cursor.lockState != CursorLockMode.Locked) return;
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.G)) Release(p, ThrowSpeed, true);
        else if (Input.GetKeyDown(KeyCode.Q)) Release(p, 2f, false);
    }

    void Release(PlayerController p, float speed, bool isThrow)
    {
        held = null; thrown = true;
        Vector3 dir = p.cam.transform.forward;
        transform.SetParent(null, true);
        transform.position = p.cam.transform.position + dir * 0.5f;
        col.enabled = true; rb.isKinematic = false; rb.mass = 4f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        CharacterController cc = p.GetComponent<CharacterController>();
        if (cc != null) Physics.IgnoreCollision(col, cc);  // que no choque con el jugador
        rb.linearVelocity = dir * speed + Vector3.up * (isThrow ? 1.5f : 0f);
        rb.angularVelocity = Random.insideUnitSphere * (isThrow ? 6f : 1f);
        Fx.PlayBeep(transform.position, 300f);
    }

    void FixedUpdate()
    {
        if (!thrown || burned || held == this) return;
        foreach (FireSpot f in FireSpot.All)
        {
            Vector3 d = transform.position - f.transform.position;
            if (Mathf.Abs(d.y) > 2.2f) continue;
            d.y = 0f;
            if (d.magnitude < 0.9f + 0.6f * f.size) { f.Feed(FireGrowth); Burn(); return; }
        }
    }

    void Burn()
    {
        burned = true; burnT = 3f; rb.isKinematic = true; col.enabled = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            MaterialPropertyBlock b = new MaterialPropertyBlock(); r.GetPropertyBlock(b);
            b.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.02f)); r.SetPropertyBlock(b);
        }
        Fx.PlayBeep(transform.position, 180f);
    }
}
