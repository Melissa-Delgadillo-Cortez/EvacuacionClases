using System.Collections.Generic;
using UnityEngine;

/// <summary>Jugador en primera persona: movimiento, agacharse, interacción (E), extintor y daño.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // Acceso global al jugador (PlayerController.I).
    public static PlayerController I;
    // La cámara es la vista en primera persona; extModel es el extintor que se ve en la mano.
    public Camera cam;
    public GameObject extModel;
    // Velocidades en m/s, salto, gravedad y sensibilidad del mouse.
    public float walkSpeed = 3.6f, runSpeed = 6.2f, crouchSpeed = 1.8f, jumpSpeed = 5.2f, gravity = -20f, mouseSens = 2.2f;
    // Vida y carga del extintor (0 a 100).
    public float health = 100f, extCharge = 100f;
    // Estado del jugador: si tiene extintor, está agachado o murió.
    public bool hasExtinguisher, crouching, dead;
    // Cuánto humo hay donde está la cabeza y los efectos en pantalla (oscurecimiento y destello rojo al dañarse).
    public float smokeDensity, smokeVision, damageFlash;
    // Personas rescatadas que lo siguen hacia la salida.
    public List<NpcAgent> followers = new List<NpcAgent>();

    // Modo de pruebas automáticas (-godmode): no recibe daño.
    bool god = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-godmode") >= 0;
    CharacterController cc;
    // Giro horizontal (yaw) y vertical (pitch) de la mirada, velocidad vertical y altura de la cámara.
    float yaw, pitch, vy, camY = 1.62f, nextWarn;
    bool inSmokeZone;   // para penalizar una sola vez cada vez que se entra a una zona con humo
    ParticleSystem spray; AudioSource hiss;

    // Se registra como jugador y bloquea el cursor en el centro de la pantalla.
    void Awake()
    {
        I = this; cc = GetComponent<CharacterController>();
        yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // Prepara el chorro y el sonido del extintor; el extintor empieza oculto.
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

    // Recoge el extintor: se muestra en la mano y se carga al 100%.
    public void GiveExtinguisher()
    {
        hasExtinguisher = true; extCharge = 100f;
        if (extModel != null) extModel.SetActive(true);
        Hud.I.Msg("Tienes un extintor. Mantén clic izquierdo para rociar. Solo apaga fuegos PEQUEÑOS.", 5f);
    }

    // Resta vida. Si llega a 0, el jugador muere (y el GameManager termina el simulacro).
    public void Damage(float a)
    {
        if (dead || a <= 0f || god) return;
        health -= a; damageFlash = Mathf.Min(1f, damageFlash + a * 0.06f);
        if (health <= 0f) { health = 0f; dead = true; }
    }

    void Update()
    {
        // No hace nada si murió o el juego está congelado.
        if (dead || Time.timeScale == 0f) return;
        if (GameManager.I != null && GameManager.I.phase == GameManager.Phase.Inicio) return;   // pantalla de bienvenida: todavía no se mueve
        damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.deltaTime * 1.2f);
        // Esc suelta el cursor; un clic lo vuelve a bloquear. Con el cursor suelto no se mueve.
        if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0)) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            return;
        }
        // Cada cuadro, en orden: mirar, caminar, revisar humo, buscar algo que usar con E y manejar el extintor.
        Look(); Move(); Smoke(); Interact(); Extinguisher(); DropEmptyExtinguisher();
        // Red de seguridad: si cae fuera del edificio, vuelve al piso 2.
        if (transform.position.y < -20f) { transform.position = new Vector3(0, 8.2f, 9f); vy = 0; }
    }

    // Mouse: gira el cuerpo a los lados y solo la cámara arriba/abajo (limitada a +-85 grados).
    void Look()
    {
        yaw += Input.GetAxis("Mouse X") * mouseSens;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSens, -85f, 85f);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    // Caminar, correr (Shift), agacharse (C o Ctrl) y saltar (Espacio), con gravedad.
    void Move()
    {
        // Se agacha al mantener C/Ctrl; solo se levanta si hay espacio libre sobre la cabeza.
        bool want = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
        if (want) crouching = true;
        else if (crouching && !Physics.Raycast(transform.position + Vector3.up * 1.0f, Vector3.up, 0.9f, ~0, QueryTriggerInteraction.Ignore)) crouching = false;
        // La altura del cuerpo y de la cámara cambia suavemente al agacharse.
        float h = crouching ? 1.1f : 1.8f;
        cc.height = Mathf.MoveTowards(cc.height, h, Time.deltaTime * 6f);
        cc.center = new Vector3(0, cc.height / 2f, 0);
        camY = Mathf.MoveTowards(camY, crouching ? 0.95f : 1.62f, Time.deltaTime * 4f);
        cam.transform.localPosition = new Vector3(0, camY, 0.05f);

        // Elige la velocidad según esté agachado, corriendo o caminando.
        float speed = crouching ? crouchSpeed : (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed);
        // Convierte WASD en una dirección relativa a hacia dónde mira.
        Vector3 dir = transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical");
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        // Gravedad: si está en el piso se pega a él; si salta, sube y luego cae.
        if (cc.isGrounded && vy < 0f) vy = -2f;
        if (cc.isGrounded && Input.GetKeyDown(KeyCode.Space) && !crouching) vy = jumpSpeed;
        vy += gravity * Time.deltaTime;
        cc.Move((dir * speed + Vector3.up * vy) * Time.deltaTime);
        // pasos suaves al caminar (más seguidos al correr, más bajitos al agacharse)
        if (cc.isGrounded && dir.sqrMagnitude > 0.01f && Time.timeScale > 0f)
        {
            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                if (stepSrc == null) { stepSrc = gameObject.AddComponent<AudioSource>(); stepSrc.spatialBlend = 0f; }
                stepSrc.pitch = Random.Range(0.9f, 1.1f); stepSrc.PlayOneShot(Fx.Step(), crouching ? 0.2f : 0.45f);
                stepT = 1.7f / Mathf.Max(speed, 1f);   // una pisada cada ~1,7 m recorridos: caminando ~0,47 s, corriendo ~0,27 s, agachado ~0,95 s
            }
        }
    }
    AudioSource stepSrc; float stepT;

    // Mide el humo a la altura de la cabeza: oscurece la pantalla y quita vida.
    void Smoke()
    {
        Vector3 head = transform.position + Vector3.up * camY;
        float d = 0f, bottom = 99f;
        // Pregunta al sistema de humo cuánta densidad hay aquí y desde qué altura baja el humo.
        if (SmokeSystem.I != null) SmokeSystem.I.Sample(head, out d, out bottom);
        smokeDensity = d;
        // entrar a una zona con humo resta puntos (como la ZonaRiesgo del video); se vuelve a contar al salir y volver a entrar
        if (!inSmokeZone && d > 0.25f) { inSmokeZone = true; if (GameManager.I != null) GameManager.I.Penalize("Entraste en una zona con humo", GameManager.I.smokePenalty); }
        else if (inSmokeZone && d < 0.1f) inSmokeZone = false;
        // Si la cabeza está por debajo del humo, la visión y el daño se reducen (por eso conviene agacharse).
        bool headInSmoke = head.y > bottom;
        float vis = d * (headInSmoke ? 1f : 0.35f);
        smokeVision = Mathf.MoveTowards(smokeVision, vis, Time.deltaTime * 0.8f);
        if (d > 0.05f)
        {
            // Daño por segundo: de pie 4.5, agachado 1.0, y mucho menos si la cabeza está bajo el humo.
            float rate = crouching ? 1.0f : 4.5f;        // de pie pierdes vida mucho más rápido
            if (!headInSmoke) rate *= 0.2f;
            Damage(rate * d * Time.deltaTime);
        }
    }

    // Lanza un rayo desde la cámara (3.2 m): si apunta a algo usable muestra su texto y, al pulsar E, lo usa.
    // Una pared u objeto sólido tapa el rayo: no se puede usar lo que está detrás.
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

    // Q: tira el extintor vacío (sale volando hacia adelante y rueda) para poder agarrar otro con E.
    void DropEmptyExtinguisher()
    {
        if (!hasExtinguisher || extCharge > 0f || !Input.GetKeyDown(KeyCode.Q) || CpuPickup.held != null) return;
        hasExtinguisher = false;
        Material red = null;
        if (extModel != null) { Renderer er = extModel.GetComponentInChildren<Renderer>(true); if (er != null) red = er.sharedMaterial; extModel.SetActive(false); }
        // el extintor tirado: un cilindro rojo con física (se borra solo a los 15 s)
        GameObject can = GameObject.CreatePrimitive(PrimitiveType.Cylinder); can.name = "ExtintorVacio";
        can.transform.localScale = new Vector3(0.26f, 0.25f, 0.26f);
        can.transform.position = cam.transform.position + cam.transform.forward * 0.6f;
        if (red != null) can.GetComponent<Renderer>().sharedMaterial = red;
        Rigidbody rb = can.AddComponent<Rigidbody>(); rb.mass = 3f;
        Physics.IgnoreCollision(can.GetComponent<Collider>(), cc);
        rb.linearVelocity = cam.transform.forward * 6f + Vector3.up * 1f;
        rb.angularVelocity = Random.insideUnitSphere * 5f;
        Destroy(can, 15f);
        Fx.PlayBeep(can.transform.position, 250f);
        Hud.I.Msg("Tiraste el extintor vacío. Busca otro y recógelo con E.", 4f);
    }

    // Extintor: con clic izquierdo rocía, gasta carga y apaga solo fuegos pequeños.
    void Extinguisher()
    {
        bool fire = hasExtinguisher && extCharge > 0f && Input.GetMouseButton(0);
        if (spray != null) { var em = spray.emission; em.enabled = fire; }
        if (hiss != null) { if (fire && !hiss.isPlaying) hiss.Play(); else if (!fire && hiss.isPlaying) hiss.Stop(); }
        if (hasExtinguisher && extCharge <= 0f && Input.GetMouseButtonDown(0)) Hud.I.Msg("El extintor está vacío. Pulsa Q para tirarlo o cámbialo por otro con E.", 3f);
        if (!fire) return;
        // Gasta 8% de carga por segundo.
        extCharge = Mathf.Max(0f, extCharge - 8f * Time.deltaTime);
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, 8f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits)
        {
            // Si el chorro (8 m) toca un fuego, le echa agua; si es muy grande avisa que hay que evacuar.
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
