using UnityEngine;

/// <summary>
/// CPU (torre de computadora) que el jugador puede tomar con E, cargar en la mano, lanzar (clic derecho o G) o soltar (Q).
/// Si un CPU lanzado cae sobre un fuego, el fuego se alimenta y se hace más grande; el CPU se quema y desaparece.
/// </summary>
public class CpuPickup : Interactable
{
    // El CPU que el jugador tiene en la mano ahora (solo puede cargar uno a la vez).
    public static CpuPickup held;
    // Fuerza con la que se lanza (m/s) y cuánto crece el fuego por cada CPU que le cae.
    const float ThrowSpeed = 11f, FireGrowth = 0.4f;

    Rigidbody rb; Collider col;
    // thrown: el jugador lo lanzó o soltó (solo esos pueden alimentar un fuego). burned: ya cayó al fuego.
    bool thrown, burned; float burnT;

    void Awake() { rb = GetComponent<Rigidbody>(); col = GetComponent<Collider>(); }
    void OnDestroy() { if (held == this) held = null; }

    // Se puede tomar si el jugador tiene las manos libres y el CPU no se quemó.
    public override bool CanInteract(PlayerController p) { return held == null && !burned && !p.dead; }
    public override string Prompt(PlayerController p) { return "E: Tomar CPU"; }

    // Al pulsar E: el CPU pasa a la mano del jugador (hijo de la cámara, sin física ni colisión).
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
        // Ya quemado: espera unos segundos y desaparece.
        if (burned) { burnT -= Time.deltaTime; if (burnT <= 0f) Destroy(gameObject); return; }
        if (held != this) return;
        PlayerController p = PlayerController.I;
        if (p == null || p.dead || Time.timeScale == 0f || Cursor.lockState != CursorLockMode.Locked) return;
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.G)) Release(p, ThrowSpeed, true);
        else if (Input.GetKeyDown(KeyCode.Q)) Release(p, 2f, false);
    }

    // Suelta el CPU de la mano: vuelve a tener física y sale disparado hacia donde mira el jugador.
    void Release(PlayerController p, float speed, bool isThrow)
    {
        held = null; thrown = true;
        Vector3 dir = p.cam.transform.forward;
        transform.SetParent(null, true);
        transform.position = p.cam.transform.position + dir * 0.5f;
        col.enabled = true; rb.isKinematic = false; rb.mass = 4f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        CharacterController cc = p.GetComponent<CharacterController>();
        if (cc != null) Physics.IgnoreCollision(col, cc);     // que no choque con el propio jugador
        rb.linearVelocity = dir * speed + Vector3.up * (isThrow ? 1.5f : 0f);
        rb.angularVelocity = Random.insideUnitSphere * (isThrow ? 6f : 1f);
        Fx.PlayBeep(transform.position, 300f);
    }

    // Mientras vuela o está en el suelo, comprueba si cayó dentro de un fuego (en el mismo piso).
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

    // El CPU se quema: queda negro, se queda donde cayó y desaparece a los 3 segundos.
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
