using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// persona del edificio: rutina antes de la alarma y evacuación después
public class NpcAgent : Interactable
{
    // don mateo es el que guarda las llaves
    public enum Role { Wanderer, Disoriented, Trapped, Keyholder }
    public enum St { Routine, Evacuating, Waiting, Following, Safe, Idle }
    public Role role; public St state = St.Routine;
    public string displayName = "Persona";
    public Transform[] points;
    public Transform bodyRoot; public TextMesh marker;
    public Transform armL, armR, legL, legR, head;
    float swing, swingAmp;
    [System.NonSerialized] public bool rescued;

    // cuando algo cierra un paso, todos recalculan su ruta
    public static event System.Action RouteChanged;
    public static void NotifyRouteChanged() { if (RouteChanged != null) RouteChanged(); }

    NavMeshAgent agent; float baseSpeed, waitT, reactT, repathT, stuckT, bob; Vector3 lastPos; bool panic;

    void OnEnable() { GameManager.OnAlarm += HandleAlarm; RouteChanged += Repath; }
    void OnDisable() { GameManager.OnAlarm -= HandleAlarm; RouteChanged -= Repath; }

    // velocidad al azar y 40% de probabilidad de que entre en pánico
    void Start()
    {
        agent = GetComponent<NavMeshAgent>(); agent.enabled = false;
        baseSpeed = Random.Range(1.5f, 3.0f);
        panic = Random.value < 0.4f;
        agent.speed = baseSpeed; agent.acceleration = 9f; agent.angularSpeed = 360f;
        agent.avoidancePriority = Random.Range(20, 80);
        NavMeshHit h;
        if (NavMesh.SamplePosition(transform.position, out h, 4f, NavMesh.AllAreas)) transform.position = h.position;
        agent.enabled = true;   // el agente se activa recién acá porque antes el NavMesh no estaba cargado
        waitT = Random.Range(0f, 4f);
        if (role == Role.Trapped) { state = St.Waiting; SetMarker("!"); if (bodyRoot) bodyRoot.localScale = new Vector3(1f, 0.6f, 1f); }
        else if (role == Role.Keyholder) state = St.Idle;
        lastPos = transform.position;
    }

    void SetMarker(string s) { if (marker != null) { marker.text = s; marker.gameObject.SetActive(s != ""); } }

    // las atrapadas siguen esperando, las desorientadas se quedan con ?, el resto evacúa tras una pausa al azar
    void HandleAlarm()
    {
        if (state == St.Safe || state == St.Following) return;
        if (role == Role.Trapped) return;
        if (role == Role.Disoriented) { state = St.Waiting; agent.ResetPath(); SetMarker("?"); return; }
        reactT = Random.Range(0.5f, 6f);
        state = St.Evacuating; agent.ResetPath();
    }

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

    void Evacuate()
    {
        if (reactT > 0f) { reactT -= Time.deltaTime; return; }
        agent.speed = baseSpeed * (panic ? 1.9f : 1.4f);
        repathT -= Time.deltaTime;
        if (repathT <= 0f) { repathT = 0.5f; Repath(); }   // repite la ruta cada 0.5 s por si se cerró un paso
        // si lleva 4 s sin moverse está atascada, reintenta
        if ((transform.position - lastPos).magnitude < 0.02f) stuckT += Time.deltaTime; else stuckT = 0f;
        lastPos = transform.position;
        if (stuckT > 4f && AssemblyPoint.I != null) { stuckT = 0f; agent.ResetPath(); Repath(); }
    }

    void Repath()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        if (state == St.Evacuating && reactT <= 0f && AssemblyPoint.I != null)
            agent.SetDestination(AssemblyPoint.I.SpotFor(gameObject.name.GetHashCode()));
    }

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

    public void SetSafe()
    {
        if (state == St.Safe) return;
        state = St.Safe; agent.ResetPath(); agent.stoppingDistance = 0.5f; SetMarker("");
        if (bodyRoot) bodyRoot.localScale = Vector3.one;
        PlayerController p = PlayerController.I; if (p != null) p.followers.Remove(this);
        if (GameManager.I != null) GameManager.I.NpcSafe(this);
    }

    public override string Prompt(PlayerController p)
    {
        return role == Role.Trapped ? "E: Ayudar a " + displayName + " (herido)" : "E: Guiar a " + displayName;
    }

    public override bool CanInteract(PlayerController p) { return state == St.Waiting; }

    public override void Interact(PlayerController p)
    {
        state = St.Following; rescued = true; SetMarker("");
        if (bodyRoot) bodyRoot.localScale = Vector3.one;
        p.followers.Add(this);
        Hud.I.Msg(displayName + " te sigue. ¡Llévalo al punto de encuentro (patio)!", 4f);
    }

    void LateUpdate()
    {
        if (bodyRoot == null || agent == null) return;
        float v = agent.velocity.magnitude;
        bob += Time.deltaTime * (2f + v * 3f);
        float amp = v > 0.2f ? 0.04f : 0f;
        bodyRoot.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bob)) * amp, 0);
        bodyRoot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bob) * (v > 0.2f ? 2.5f : 0f));
        // brazos y piernas van opuestos; en reposo vuelven a su lugar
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
