using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Máquina de estados del simulacro (como el GestorSimulacion del video): Inicio -> Normal -> Alarma -> Terminado.
/// También lleva las misiones, el reloj, el puntaje con penalizaciones y los resultados.
/// </summary>
public class GameManager : MonoBehaviour
{
    // Acceso global: cualquier script puede usar GameManager.I para consultar o avisar al simulacro.
    public static GameManager I;
    // Las 4 etapas del simulacro, en orden.
    public enum Phase { Inicio, Normal, Alarma, Terminado }
    // Una misión de la lista: un id interno, el texto que ve el jugador y si ya se cumplió.
    public class Mission { public string id, text; public bool done; }

    public Phase phase = Phase.Inicio;   // arranca en la pantalla de bienvenida: Enter para empezar
    // Tiempos en segundos: cuándo empieza el fuego, cuándo suena sola la alarma y cuándo se bloquea la ruta tras la alarma.
    public float fireStartDelay = 12f, autoAlarmDelay = 80f, blockDelay = 25f;
    public float timeLimitAfterAlarm = 330f;   // si se acaba, la evacuación falla
    public float idealTime = 150f;             // si se tarda más en llegar al patio, se penaliza
    // Puntaje: empieza en 100 y cada error resta estos puntos.
    public int startScore = 100, smokePenalty = 20, slowPenalty = 10, autoAlarmPenalty = 10;
    // Cuántas personas debe salvar el jugador para que el simulacro cuente como éxito.
    public int minSavedForSuccess = 2;
    [NonSerialized] public int score;
    public List<string> penalties = new List<string>();
    float arrivalTime = -1f;
    [NonSerialized] public float elapsed, alarmAt = -1f;
    [NonSerialized] public int savedByPlayer, evacuatedNpc, totalNpc;
    public List<Mission> missions = new List<Mission>();
    // Evento: los demás scripts (personas, letreros) se suscriben para reaccionar cuando suena la alarma.
    public static event Action OnAlarm;
    // Sirena de alarma (se crea por código, sin archivos de audio).
    AudioSource siren;
    // Evita que se procese dos veces la llegada del jugador al patio.
    bool arriving;

    void Awake()
    {
        // Al arrancar: se registra como único GameManager, se repone el tiempo, se arregla el texto 3D y se ajusta el rendimiento.
        I = this; Time.timeScale = 1f; FixTexts(); Perf(); score = startScore;
        // Las 4 misiones del simulacro.
        missions.Add(new Mission { id = "alarma", text = "Activar el pulsador de alarma" });
        missions.Add(new Mission { id = "puerta", text = "Cerrar la puerta del aula en llamas (Aula 23)" });
        missions.Add(new Mission { id = "fuego", text = "Apagar el fuego con el extintor" });
        missions.Add(new Mission { id = "salvar", text = "Salvar a 3 personas atrapadas o heridas" });
        // Crea la sirena en bucle, sonido 2D (se oye igual en todo el edificio).
        siren = gameObject.AddComponent<AudioSource>();
        siren.clip = Fx.Siren(); siren.loop = true; siren.volume = 0.3f; siren.spatialBlend = 0f;
    }

    static Material textMat;
    static void Perf()
    {
        // Ajustes de calidad para que corra fluido: sombras cortas, sin MSAA y resolución al 90%.
        Application.runInBackground = true;
        try
        {
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp != null) { urp.shadowDistance = 35f; urp.shadowCascadeCount = 2; urp.msaaSampleCount = 1; urp.renderScale = 0.9f; }
        }
        catch (System.Exception e) { Debug.LogWarning("Ajustes de rendimiento: " + e.Message); }
    }
    /// <summary>Los carteles 3D usan un shader con prueba de profundidad (no se ven a través de las paredes).</summary>
    public static void FixTexts()
    {
        Material src = Resources.Load<Material>("FICCT/Mat_Texto");
        TextMesh[] all = FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (src == null || all.Length == 0) return;
        Font f = all[0].font;
        textMat = new Material(src); textMat.mainTexture = f.material.mainTexture;
        Font.textureRebuilt += OnRebuilt;
        foreach (TextMesh t in all) t.GetComponent<MeshRenderer>().sharedMaterial = textMat;
    }
    static void OnRebuilt(Font f) { if (textMat != null && f != null) textMat.mainTexture = f.material.mainTexture; }

    void Start()
    {
        // Cuenta cuántas personas hay en el edificio (para mostrar 'evacuados X/29').
        totalNpc = FindObjectsByType<NpcAgent>(FindObjectsSortMode.None).Length;
        // Lanza la secuencia automática del simulacro (fuego -> alarma sola).
        StartCoroutine(Flow());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-godmode") >= 0) { StartSimulation(); StartCoroutine(Heartbeat()); }   // pruebas automáticas: sin pantalla de inicio
    }

    // Solo para pruebas automáticas (-godmode): imprime cada 15 s cómo va la simulación.
    IEnumerator Heartbeat()
    {
        while (phase != Phase.Terminado)
        {
            int moving = 0, onMesh = 0;
            foreach (NpcAgent n in FindObjectsByType<NpcAgent>(FindObjectsSortMode.None)) { UnityEngine.AI.NavMeshAgent a = n.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (a.isOnNavMesh) { onMesh++; if (a.velocity.sqrMagnitude > 0.05f) moving++; } }
            Debug.Log("ESTADO t=" + elapsed.ToString("0") + " fase=" + phase + " fuegos=" + FireSpot.All.Count + " personas(navmesh/movimiento)=" + onMesh + "/" + moving + " evacuados=" + evacuatedNpc + " fps=" + (1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)).ToString("0"));
            yield return new WaitForSeconds(15f);
        }
    }

    /// <summary>Se llama al pulsar Enter en la pantalla de bienvenida: empieza el estado Normal.</summary>
    // Pasa de Inicio a Normal. Se llama al pulsar Enter en la pantalla de bienvenida.
    public void StartSimulation()
    {
        if (phase != Phase.Inicio) return;
        phase = Phase.Normal;
        AudioSource mm = gameObject.AddComponent<AudioSource>();   // murmullo de gente de fondo
        mm.clip = Fx.Murmur(); mm.loop = true; mm.volume = 0.25f; mm.spatialBlend = 0f; mm.Play();
        Hud.I.HideStart();
        Hud.I.Msg("Simulacro de incendio FICCT. Explora con calma... pero mantente atento.", 6f);
    }

    /// <summary>Anota un error del jugador y lo resta del puntaje (como RegistroPenalizaciones del video).</summary>
    // Resta puntos y los anota en la lista de penalizaciones. Solo cuenta mientras el simulacro está en marcha.
    public void Penalize(string reason, int points)
    {
        if (phase != Phase.Normal && phase != Phase.Alarma) return;
        score = Mathf.Max(0, score - points);
        penalties.Add("-" + points + "  " + reason);
        Hud.I.Msg("-" + points + " puntos: " + reason, 3.5f);
    }

    // Guion del simulacro: espera Enter, enciende el fuego a los fireStartDelay s y, si el jugador no pulsa la alarma, la activa sola a los autoAlarmDelay s.
    IEnumerator Flow()
    {
        while (phase == Phase.Inicio) yield return null;
        yield return new WaitForSeconds(fireStartDelay);
        if (FireManager.I != null) FireManager.I.StartFires();
        while (phase == Phase.Normal && elapsed < autoAlarmDelay) yield return null;
        if (phase == Phase.Normal) TriggerAlarm(false);
    }

    void OnDestroy() { OnAlarm = null; Font.textureRebuilt -= OnRebuilt; }

    // Da la alarma (la llama el pulsador, o el guion si nadie lo hace). Solo funciona una vez y estando en estado Normal.
    public void TriggerAlarm(bool byPlayer)
    {
        if (phase != Phase.Normal) return;
        phase = Phase.Alarma; alarmAt = elapsed;
        if (!byPlayer) Penalize("La alarma sonó sola: nadie la activó a tiempo", autoAlarmPenalty);
        if (FireManager.I != null) FireManager.I.StartFires();
        // Efectos de la alarma: suena la sirena, se cortan las luces normales y se avisa a todos con el evento OnAlarm.
        siren.Play();
        if (EmergencyLighting.I != null) EmergencyLighting.I.SetEmergency();
        if (byPlayer) CompleteMission("alarma");
        Hud.I.Msg(byPlayer ? "¡Activaste la alarma! Evacúa el edificio y ayuda a los demás." : "¡Suena la alarma de incendio! Nadie la activó a tiempo.", 6f);
        if (OnAlarm != null) OnAlarm();
        // Programa el bloqueo de una ruta (escombros) unos segundos después.
        StartCoroutine(BlockLater());
    }

    // Espera blockDelay segundos y cierra la ruta principal para que las personas tengan que buscar otro camino.
    IEnumerator BlockLater()
    {
        yield return new WaitForSeconds(blockDelay);
        if (BlockedRoute.I != null && phase == Phase.Alarma) BlockedRoute.I.Block();
    }

    // Marca una misión como cumplida (una sola vez) y avisa con mensaje y pitido.
    public void CompleteMission(string id)
    {
        foreach (Mission m in missions)
            if (m.id == id && !m.done) { m.done = true; Hud.I.Msg("Misión cumplida: " + m.text, 4f); Fx.PlayBeep(Camera.main.transform.position, 1200f); }
    }

    // Una persona llegó al patio: se cuenta como evacuada, y como 'salvada por ti' si el jugador la había ayudado.
    public void NpcSafe(NpcAgent n)
    {
        evacuatedNpc++;
        if (n.rescued) { savedByPlayer++; if (savedByPlayer >= 3) CompleteMission("salvar"); }
    }

    // Cada cuadro: avanza el reloj y revisa las dos formas de perder (morir o agotar el tiempo).
    void Update()
    {
        if (phase == Phase.Inicio)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartSimulation();
            return;
        }
        if (phase == Phase.Terminado) return;
        elapsed += Time.deltaTime;
        PlayerController p = PlayerController.I;
        if (p != null && p.dead) Finish(false, "Te quedaste sin vida por el fuego y el humo.");
        else if (phase == Phase.Alarma && elapsed - alarmAt > timeLimitAfterAlarm) Finish(false, "Se acabó el tiempo: el fuego dominó el edificio.");
    }

    // El jugador llegó al punto de encuentro: se mide su tiempo y, si fue lento, se penaliza.
    public void PlayerArrived()
    {
        if (phase != Phase.Alarma || arriving) return;
        arriving = true;
        arrivalTime = elapsed - alarmAt;
        if (arrivalTime > idealTime) Penalize("Evacuación lenta (más de " + Hud.Fmt(idealTime) + ")", slowPenalty);
        StartCoroutine(Arrive());
    }

    // Espera hasta 8 s a que las personas que lo seguían terminen de llegar, y luego decide éxito o fracaso.
    IEnumerator Arrive()
    {
        float t = 0f; PlayerController p = PlayerController.I;
        while (t < 8f && p.followers.Count > 0) { t += Time.deltaTime; yield return null; }
        if (phase != Phase.Alarma) yield break;
        if (savedByPlayer >= minSavedForSuccess) Finish(true, "Llegaste vivo al punto de encuentro y ayudaste a otros.");
        else Finish(false, "Llegaste al punto de encuentro, pero dejaste atrás a demasiadas personas (mínimo " + minSavedForSuccess + ").");
    }

    // Cierra el simulacro: arma el resumen (tiempo, personas, misiones, puntaje), lo muestra y congela el juego.
    public void Finish(bool ok, string reason)
    {
        if (phase == Phase.Terminado) return;
        float tEvac = (arrivalTime >= 0f ? arrivalTime : (alarmAt >= 0f ? elapsed - alarmAt : 0f));
        phase = Phase.Terminado;
        int done = 0; foreach (Mission m in missions) if (m.done) done++;
        string body = "Tiempo de evacuación: " + Hud.Fmt(tEvac) + "\n" +
                      "Personas salvadas por ti: " + savedByPlayer + "\n" +
                      "Personas evacuadas en total: " + evacuatedNpc + " de " + totalNpc + "\n" +
                      "Misiones cumplidas: " + done + " de " + missions.Count + "\n" +
                      "Puntaje: " + score + " de " + startScore + "\n" +
                      (penalties.Count == 0 ? "Sin penalizaciones" : string.Join("\n", penalties));
        Hud.I.ShowResults(ok, reason, body);
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        // Congela el juego para que nada se siga moviendo detrás de la pantalla de resultados.
        Time.timeScale = 0f;
        if (siren != null) siren.Stop();
    }
}
