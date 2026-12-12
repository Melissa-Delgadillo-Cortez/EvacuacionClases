using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Persona del edificio. Rutina antes de la alarma; evacuación después. Algunas se desorientan o están atrapadas.</summary>
public class NpcAgent : Interactable
{
    // Tipo de persona: camina por el edificio, está desorientada, atrapada/herida, o es quien guarda las llaves (Don Mateo).
    public enum Role { Wanderer, Disoriented, Trapped, Keyholder }
    // Qué está haciendo ahora: rutina, evacuando, esperando ayuda, siguiendo al jugador, a salvo o quieta.
    public enum St { Routine, Evacuating, Waiting, Following, Safe, Idle }
    // Su tipo y su estado actual.
    public Role role; public St state = St.Routine;
    public string displayName = "Persona";
    // Puntos del edificio a los que va caminando en su rutina (aulas, pasillos...).
    public Transform[] points;
    // El cuerpo 3D (para el balanceo al caminar) y el letrero '!' o '?' sobre su cabeza.
    public Transform bodyRoot; public TextMesh marker;
    // Brazos, piernas y cabeza de la persona (pivotes que se balancean al caminar).
    public Transform armL, armR, legL, legR, head;
    float swing, swingAmp;
    // Verdadero si el jugador la ayudó (cuenta como 'salvada por ti').
    [System.NonSerialized] public bool rescued;

    // Aviso general: cuando un fuego o escombro cierra un paso, todos recalculan su ruta.
    public static event System.Action RouteChanged;
    public static void NotifyRouteChanged() { if (RouteChanged != null) RouteChanged(); }

    // El NavMeshAgent es quien camina por el piso navegable; el resto son temporizadores internos.
    NavMeshAgent agent; float baseSpeed, waitT, reactT, repathT, stuckT, bob; Vector3 lastPos; bool panic;

    // Se suscribe a la alarma y a los cambios de ruta (y se desuscribe al apagarse).
    void OnEnable() { GameManager.OnAlarm += HandleAlarm; RouteChanged += Repath; }
    void OnDisable() { GameManager.OnAlarm -= HandleAlarm; RouteChanged -= Repath; }

    // Configura la persona: velocidad al azar, si entra en pánico (40%) y la coloca sobre el piso navegable.
    void Start()
    {
        agent = GetComponent<NavMeshAgent>(); agent.enabled = false;
        baseSpeed = Random.Range(1.5f, 3.0f);
        panic = Random.value < 0.4f;
        agent.speed = baseSpeed; agent.acceleration = 9f; agent.angularSpeed = 360f;
        agent.avoidancePriority = Random.Range(20, 80);
        NavMeshHit h;
        if (NavMesh.SamplePosition(transform.position, out h, 4f, NavMesh.AllAreas)) transform.position = h.position;
        agent.enabled = true;     // el agente se activa recién ahora, cuando el NavMesh ya está cargado
        waitT = Random.Range(0f, 4f);
        // Las atrapadas esperan agachadas con '!'; el portero espera quieto.
        if (role == Role.Trapped) { state = St.Waiting; SetMarker("!"); if (bodyRoot) bodyRoot.localScale = new Vector3(1f, 0.6f, 1f); }
        else if (role == Role.Keyholder) state = St.Idle;
        lastPos = transform.position;
    }

    void SetMarker(string s) { if (marker != null) { marker.text = s; marker.gameObject.SetActive(s != ""); } }

    // Reacción a la alarma: las atrapadas siguen esperando, las desorientadas se quedan con '?', las demás evacúan tras una pausa al azar.
    void HandleAlarm()
    {
        if (state == St.Safe || state == St.Following) return;
        if (role == Role.Trapped) return;
        if (role == Role.Disoriented) { state = St.Waiting; agent.ResetPath(); SetMarker("?"); return; }
        reactT = Random.Range(0.5f, 6f);
        state = St.Evacuating; agent.ResetPath();
    }

    // Cada cuadro hace lo que corresponde al estado en que está.
    void Update()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        switch (state)
        {
            case St.Routine: Routine(); break;
            case St.Evacuating: Evacuate(); break;
            case St.Following: Follow(); break;
            case St.Waiting: if (role == Role.Disoriented) Dither(); break;
        }
    }

    // Antes de la alarma: al llegar a un punto espera unos segundos y elige otro al azar.
    void Routine()
    {
        if (points == null || points.Length == 0) return;
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            waitT -= Time.deltaTime;
            if (waitT <= 0f)
            {
                agent.speed = baseSpeed;
                Transform p = points[Random.Range(0, points.Length)];
                agent.SetDestination(p.position);
                waitT = Random.Range(2f, 7f);
            }
        }
    }

    void Dither()
    {
        // Desorientada: camina a puntos cercanos sin rumbo hasta que alguien la guíe.
        // desorientada: da pasitos sin rumbo
        if (!agent.pathPending && agent.remainingDistance < 0.3f)
        {
            waitT -= Time.deltaTime;
            if (waitT <= 0f)
            {
                NavMeshHit h;
                if (NavMesh.SamplePosition(transform.position + Random.insideUnitSphere * 3f, out h, 3f, NavMesh.AllAreas)) { agent.speed = 1f; agent.SetDestination(h.position); }
                waitT = Random.Range(1.5f, 4f);
            }
        }
    }

    // Evacuando: corre al punto de encuentro (más rápido si está en pánico) y pide la ruta de nuevo cada 0.5 s.
    void Evacuate()
    {
        if (reactT > 0f) { reactT -= Time.deltaTime; return; }
        agent.speed = baseSpeed * (panic ? 1.9f : 1.4f);
        repathT -= Time.deltaTime;
        if (repathT <= 0f) { repathT = 0.5f; Repath(); }   // vuelve a pedir la ruta cada medio segundo, por si se cerró un paso
        // Si lleva más de 4 s sin moverse (atascada), reintenta la ruta.
        if ((transform.position - lastPos).magnitude < 0.02f) stuckT += Time.deltaTime; else stuckT = 0f;
        lastPos = transform.position;
        if (stuckT > 4f && AssemblyPoint.I != null) { stuckT = 0f; agent.ResetPath(); Repath(); }
    }

    // Pide al NavMesh la ruta al punto de encuentro; si algo la cerró, encuentra otra.
    void Repath()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        if (state == St.Evacuating && reactT <= 0f && AssemblyPoint.I != null)
            agent.SetDestination(AssemblyPoint.I.SpotFor(gameObject.name.GetHashCode()));
    }

    // Siguiendo al jugador: se le acerca y acelera si se queda lejos.
    void Follow()
    {
        PlayerController p = PlayerController.I;
        if (p == null) return;
        float d = Vector3.Distance(transform.position, p.transform.position);
        agent.stoppingDistance = 1.8f;
        agent.speed = (role == Role.Trapped ? 0.8f : 1f) * (d > 6f ? 6.4f : 3.6f);
        repathT -= Time.deltaTime;
        if (repathT <= 0f) { repathT = 0.3f; if (d > 2.2f) agent.SetDestination(p.transform.position); }
    }

    // Llegó al patio: queda a salvo y se avisa al GameManager para contarla.
    public void SetSafe()
    {
        if (state == St.Safe) return;
        state = St.Safe; agent.ResetPath(); agent.stoppingDistance = 0.5f; SetMarker("");
        if (bodyRoot) bodyRoot.localScale = Vector3.one;
        PlayerController p = PlayerController.I; if (p != null) p.followers.Remove(this);
        if (GameManager.I != null) GameManager.I.NpcSafe(this);
    }

    // Texto que aparece al mirarla: 'E: Guiar a ...' o 'E: Ayudar a ...' si está herida.
    public override string Prompt(PlayerController p)
    {
        return role == Role.Trapped ? "E: Ayudar a " + displayName + " (herido)" : "E: Guiar a " + displayName;
    }

    // Solo se le puede hablar mientras espera ayuda.
    public override bool CanInteract(PlayerController p) { return state == St.Waiting; }

    // Al pulsar E: empieza a seguir al jugador y cuenta como rescatada.
    public override void Interact(PlayerController p)
    {
        state = St.Following; rescued = true; SetMarker("");
        if (bodyRoot) bodyRoot.localScale = Vector3.one;
        p.followers.Add(this);
        Hud.I.Msg(displayName + " te sigue. ¡Llévalo al punto de encuentro (patio)!", 4f);
    }

    // Animación simple: un pequeño rebote y balanceo del cuerpo al caminar.
    void LateUpdate()
    {
        if (bodyRoot == null || agent == null) return;
        float v = agent.velocity.magnitude;
        bob += Time.deltaTime * (2f + v * 3f);
        float amp = v > 0.2f ? 0.04f : 0f;
        bodyRoot.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bob)) * amp, 0);
        bodyRoot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bob) * (v > 0.2f ? 2.5f : 0f));
        // Paso: piernas y brazos opuestos; más amplio cuanto más rápido camina; en reposo vuelven a su sitio.
        swing += Time.deltaTime * (3f + v * 2.5f);
        swingAmp = Mathf.MoveTowards(swingAmp, v > 0.2f ? Mathf.Clamp(v * 12f, 18f, 42f) : 0f, Time.deltaTime * 120f);
        float sw = Mathf.Sin(swing) * swingAmp;
        if (legL) legL.localRotation = Quaternion.Euler(sw, 0, 0);
        if (legR) legR.localRotation = Quaternion.Euler(-sw, 0, 0);
        if (armL) armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0, 4f);
        if (armR) armR.localRotation = Quaternion.Euler(sw * 0.8f, 0, -4f);
        if (head) head.localRotation = Quaternion.Euler(0, state == St.Waiting && role == Role.Disoriented ? Mathf.Sin(Time.time * 1.3f + bob) * 35f : 0f, 0);
    }
}
