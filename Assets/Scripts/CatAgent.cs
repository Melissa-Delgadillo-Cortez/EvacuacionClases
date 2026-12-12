using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Gato de la facultad. Camina tranquilo por el edificio y el patio, se puede acariciar con E y,
/// cuando suena la alarma, sale corriendo al punto de encuentro (el patio). No cuenta como persona en el puntaje.
/// </summary>
public class CatAgent : Interactable
{
    // Nombre que se muestra al mirarlo y número para variar su comportamiento.
    public string displayName = "Gato"; public int id;
    // Puntos por donde pasea y puntos del patio (donde se queda después de la alarma).
    public Transform[] points, patioPoints;
    // Partes que se mueven: patas, cola (dos tramos) y cabeza.
    public Transform legFL, legFR, legBL, legBR, tail, tail2, head;

    NavMeshAgent agent;
    // waitT: espera antes de ir a otro punto. petT: tiempo que se queda quieto al acariciarlo. swing/swingAmp: paso de las patas.
    float waitT, petT, swing, swingAmp; bool fleeing;

    void OnEnable() { GameManager.OnAlarm += HandleAlarm; }
    void OnDisable() { GameManager.OnAlarm -= HandleAlarm; }

    // Lo coloca sobre el piso navegable y activa su agente (igual que las personas).
    void Start()
    {
        agent = GetComponent<NavMeshAgent>(); agent.enabled = false;
        NavMeshHit h;
        if (NavMesh.SamplePosition(transform.position, out h, 4f, NavMesh.AllAreas)) transform.position = h.position;
        agent.enabled = true; agent.speed = 0.9f;
        waitT = Random.Range(0f, 3f);
    }

    // Alarma: corre hacia un lugar del patio y desde entonces solo pasea por el patio.
    void HandleAlarm()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        fleeing = true; petT = 0f; agent.isStopped = false; agent.speed = 4f;
        if (patioPoints != null && patioPoints.Length > 0) points = patioPoints;
        if (AssemblyPoint.I != null) agent.SetDestination(AssemblyPoint.I.SpotFor(1000 + id));
    }

    public override bool CanInteract(PlayerController p) { return !fleeing; }
    public override string Prompt(PlayerController p) { return "E: Acariciar a " + displayName; }

    // Al acariciarlo se queda quieto un rato y ronronea.
    public override void Interact(PlayerController p)
    {
        petT = 3.5f;
        if (agent != null && agent.isOnNavMesh) { agent.ResetPath(); }
        Fx.PlayBeep(transform.position, 900f);
        Hud.I.Msg("Acaricias a " + displayName + ". ¡Ronronea!", 3f);
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        if (petT > 0f) { petT -= Time.deltaTime; return; }
        if (fleeing)
        {
            // al llegar al patio se calma y vuelve a pasear
            if (!agent.pathPending && agent.remainingDistance < 0.7f) { fleeing = false; agent.speed = 0.9f; waitT = Random.Range(2f, 5f); }
            return;
        }
        if (points == null || points.Length == 0) return;
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            waitT -= Time.deltaTime;
            if (waitT <= 0f)
            {
                agent.speed = 0.9f;
                agent.SetDestination(points[Random.Range(0, points.Length)].position);
                waitT = Random.Range(3f, 9f);
            }
        }
    }

    // Animación: las patas se mueven en diagonal al caminar, la cola se balancea y la cabeza gira un poco al estar quieto.
    void LateUpdate()
    {
        if (agent == null) return;
        float v = agent.velocity.magnitude;
        swing += Time.deltaTime * (4f + v * 5f);
        swingAmp = Mathf.MoveTowards(swingAmp, v > 0.1f ? Mathf.Clamp(v * 14f, 15f, 40f) : 0f, Time.deltaTime * 120f);
        float sw = Mathf.Sin(swing) * swingAmp;
        if (legFL) legFL.localRotation = Quaternion.Euler(sw, 0, 0);
        if (legBR) legBR.localRotation = Quaternion.Euler(sw, 0, 0);
        if (legFR) legFR.localRotation = Quaternion.Euler(-sw, 0, 0);
        if (legBL) legBL.localRotation = Quaternion.Euler(-sw, 0, 0);
        float tailUp = fleeing ? -30f : -60f;
        if (tail) tail.localRotation = Quaternion.Euler(tailUp, Mathf.Sin(Time.time * 2.2f + id) * 22f, 0);
        if (tail2) tail2.localRotation = Quaternion.Euler(35f + Mathf.Sin(Time.time * 3f + id) * 8f, 0, 0);
        if (head) head.localRotation = Quaternion.Euler(0, v < 0.1f ? Mathf.Sin(Time.time * 0.7f + id) * 28f : 0f, 0);
    }
}
