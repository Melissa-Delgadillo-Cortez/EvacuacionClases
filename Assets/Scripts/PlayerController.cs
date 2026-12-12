using System.Collections.Generic;
using UnityEngine;

/// <summary>Jugador en primera persona: movimiento, agacharse, interacción (E), extintor y daño.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController I;
    public Camera cam;
    public GameObject extModel;
    public float walkSpeed = 3.6f, runSpeed = 6.2f, crouchSpeed = 1.8f, jumpSpeed = 5.2f, gravity = -20f, mouseSens = 2.2f;
    public float health = 100f, extCharge = 100f;
    public bool hasExtinguisher, crouching, dead;
    public float smokeDensity, smokeVision, damageFlash;
    public List<NpcAgent> followers = new List<NpcAgent>();

    bool god = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-godmode") >= 0;
    CharacterController cc;
    float yaw, pitch, vy, camY = 1.62f, nextWarn;
    bool inSmokeZone;   // para penalizar una sola vez cada vez que se entra a una zona con humo
    ParticleSystem spray; AudioSource hiss;

    void Awake()
    {
        I = this; cc = GetComponent<CharacterController>();
        yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    void Start()
    {
        if (extModel != null)
        {
            spray = Fx.Spray(extModel.transform);
            spray.transform.localPosition = new Vector3(0, 0.45f, 0.1f);
            spray.transform.localRotation = Quaternion.Euler(-80f, 0f, 0f);
            extModel.SetActive(false);
        }
        hiss = gameObject.AddComponent<AudioSource>();
        hiss.clip = Fx.Hiss(); hiss.loop = true; hiss.volume = 0.5f;
    }

    public void GiveExtinguisher()
    {
        hasExtinguisher = true; extCharge = 100f;
        if (extModel != null) extModel.SetActive(true);
        Hud.I.Msg("Tienes un extintor. Mantén clic izquierdo para rociar. Solo apaga fuegos PEQUEÑOS.", 5f);
    }

    public void Damage(float a)
    {
        if (dead || a <= 0f || god) return;
        health -= a; damageFlash = Mathf.Min(1f, damageFlash + a * 0.06f);
        if (health <= 0f) { health = 0f; dead = true; }
    }

    void Update()
    {
        if (dead || Time.timeScale == 0f) return;
        if (GameManager.I != null && GameManager.I.phase == GameManager.Phase.Inicio) return;   // pantalla de bienvenida: todavía no se mueve
        damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.deltaTime * 1.2f);
        if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0)) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            return;
        }
        Look(); Move(); Smoke(); Interact(); Extinguisher();
        if (transform.position.y < -20f) { transform.position = new Vector3(0, 8.2f, 9f); vy = 0; }
    }

    void Look()
    {
        yaw += Input.GetAxis("Mouse X") * mouseSens;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSens, -85f, 85f);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    void Move()
    {
        bool want = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
        if (want) crouching = true;
        else if (crouching && !Physics.Raycast(transform.position + Vector3.up * 1.0f, Vector3.up, 0.9f, ~0, QueryTriggerInteraction.Ignore)) crouching = false;
        float h = crouching ? 1.1f : 1.8f;
        cc.height = Mathf.MoveTowards(cc.height, h, Time.deltaTime * 6f);
        cc.center = new Vector3(0, cc.height / 2f, 0);
        camY = Mathf.MoveTowards(camY, crouching ? 0.95f : 1.62f, Time.deltaTime * 4f);
        cam.transform.localPosition = new Vector3(0, camY, 0.05f);

        float speed = crouching ? crouchSpeed : (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed);
        Vector3 dir = transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical");
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        if (cc.isGrounded && vy < 0f) vy = -2f;
        if (cc.isGrounded && Input.GetKeyDown(KeyCode.Space) && !crouching) vy = jumpSpeed;
        vy += gravity * Time.deltaTime;
        cc.Move((dir * speed + Vector3.up * vy) * Time.deltaTime);
    }

    void Smoke()
    {
        Vector3 head = transform.position + Vector3.up * camY;
        float d = 0f, bottom = 99f;
        if (SmokeSystem.I != null) SmokeSystem.I.Sample(head, out d, out bottom);
        smokeDensity = d;
        // entrar a una zona con humo resta puntos (como la ZonaRiesgo del video); se vuelve a contar al salir y volver a entrar
        if (!inSmokeZone && d > 0.25f) { inSmokeZone = true; if (GameManager.I != null) GameManager.I.Penalize("Entraste en una zona con humo", GameManager.I.smokePenalty); }
        else if (inSmokeZone && d < 0.1f) inSmokeZone = false;
        bool headInSmoke = head.y > bottom;
        float vis = d * (headInSmoke ? 1f : 0.35f);
        smokeVision = Mathf.MoveTowards(smokeVision, vis, Time.deltaTime * 0.8f);
        if (d > 0.05f)
        {
            float rate = crouching ? 1.0f : 4.5f;        // de pie pierdes vida mucho más rápido
            if (!headInSmoke) rate *= 0.2f;
            Damage(rate * d * Time.deltaTime);
        }
    }

    void Interact()
    {
        Interactable best = null;
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, 3.2f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits)
        {
            Interactable it = h.collider.GetComponentInParent<Interactable>();
            if (it != null && it.CanInteract(this)) { best = it; break; }
            if (!h.collider.isTrigger && h.collider.GetComponentInParent<PlayerController>() == null) break;
        }
        Hud.I.Prompt(best != null ? best.Prompt(this) : "");
        if (best != null && Input.GetKeyDown(KeyCode.E)) best.Interact(this);
    }

    void Extinguisher()
    {
        bool fire = hasExtinguisher && extCharge > 0f && Input.GetMouseButton(0);
        if (spray != null) { var em = spray.emission; em.enabled = fire; }
        if (hiss != null) { if (fire && !hiss.isPlaying) hiss.Play(); else if (!fire && hiss.isPlaying) hiss.Stop(); }
        if (hasExtinguisher && extCharge <= 0f && Input.GetMouseButtonDown(0)) Hud.I.Msg("El extintor está vacío.", 2f);
        if (!fire) return;
        extCharge = Mathf.Max(0f, extCharge - 8f * Time.deltaTime);
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, 8f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits)
        {
            FireSpot f = h.collider.GetComponentInParent<FireSpot>();
            if (f != null)
            {
                if (!f.Spray(Time.deltaTime) && Time.time > nextWarn) { Hud.I.Msg("¡Ese fuego es demasiado grande! ¡Evacúa!", 3f); nextWarn = Time.time + 4f; }
                break;
            }
            if (!h.collider.isTrigger && h.collider.GetComponentInParent<PlayerController>() == null) break;
        }
    }
}
