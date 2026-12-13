using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// maneja las fases del simulacro (Inicio, Normal, Alarma, Terminado), misiones, reloj y puntaje
public class GameManager : MonoBehaviour
{
    // singleton, para llamarlo desde cualquier script
    public static GameManager I;
    public enum Phase { Inicio, Normal, Alarma, Terminado }
    public class Mission { public string id, text; public bool done; }

    public Phase phase = Phase.Inicio;
    // tiempos en segundos
    public float fireStartDelay = 12f, autoAlarmDelay = 80f, blockDelay = 25f;
    public float timeLimitAfterAlarm = 330f;   // si se acaba, pierdes
    public float idealTime = 150f;   // más que esto y te penalizan
    public int startScore = 100, smokePenalty = 20, slowPenalty = 10, autoAlarmPenalty = 10;
    public int minSavedForSuccess = 2;
    [NonSerialized] public int score;
    public List<string> penalties = new List<string>();
    float arrivalTime = -1f;
    [NonSerialized] public float elapsed, alarmAt = -1f;
    [NonSerialized] public int savedByPlayer, evacuatedNpc, totalNpc;
    public List<Mission> missions = new List<Mission>();
    // los npc y los letreros se enganchan acá
    public static event Action OnAlarm;
    AudioSource siren;
    // para no contar dos veces la llegada al patio
    bool arriving;

    void Awake()
    {
        I = this; Time.timeScale = 1f; FixTexts(); Perf(); score = startScore;
        missions.Add(new Mission { id = "alarma", text = "Activar el pulsador de alarma" });
        missions.Add(new Mission { id = "puerta", text = "Cerrar la puerta del aula en llamas (Aula 23)" });
        missions.Add(new Mission { id = "fuego", text = "Apagar el fuego con el extintor" });
        missions.Add(new Mission { id = "salvar", text = "Salvar a 3 personas atrapadas o heridas" });
        siren = gameObject.AddComponent<AudioSource>();
        siren.clip = Fx.Siren(); siren.loop = true; siren.volume = 0.3f; siren.spatialBlend = 0f;
    }

    static Material textMat;
    static void Perf()
    {
        // bajo un poco la calidad para que corra fluido
        Application.runInBackground = true;
        try
        {
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp != null) { urp.shadowDistance = 35f; urp.shadowCascadeCount = 2; urp.msaaSampleCount = 1; urp.renderScale = 0.9f; }
        }
        catch (System.Exception e) { Debug.LogWarning("Ajustes de rendimiento: " + e.Message); }
    }
    // los carteles 3D con un shader que respeta la profundidad, si no se ven a través de las paredes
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
        totalNpc = FindObjectsByType<NpcAgent>(FindObjectsSortMode.None).Length;
        StartCoroutine(Flow());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-godmode") >= 0) { StartSimulation(); StartCoroutine(Heartbeat()); }   // con -godmode se salta la pantalla de inicio (pruebas)
    }

    // solo para pruebas (-godmode), imprime cómo va todo cada 15 s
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

    public void StartSimulation()
    {
        if (phase != Phase.Inicio) return;
        phase = Phase.Normal;
        AudioSource mm = gameObject.AddComponent<AudioSource>();
        mm.clip = Fx.Murmur(); mm.loop = true; mm.volume = 0.25f; mm.spatialBlend = 0f; mm.Play();
        Hud.I.HideStart();
        Hud.I.Msg("Simulacro de incendio FICCT. Explora con calma... pero mantente atento.", 6f);
    }

    // solo resta mientras el simulacro está corriendo
    public void Penalize(string reason, int points)
    {
        if (phase != Phase.Normal && phase != Phase.Alarma) return;
        score = Mathf.Max(0, score - points);
        penalties.Add("-" + points + "  " + reason);
        Hud.I.Msg("-" + points + " puntos: " + reason, 3.5f);
    }

    // primero el fuego y, si nadie pulsa la alarma, suena sola
    IEnumerator Flow()
    {
        while (phase == Phase.Inicio) yield return null;
        yield return new WaitForSeconds(fireStartDelay);
        if (FireManager.I != null) FireManager.I.StartFires();
        while (phase == Phase.Normal && elapsed < autoAlarmDelay) yield return null;
        if (phase == Phase.Normal) TriggerAlarm(false);
    }

    void OnDestroy() { OnAlarm = null; Font.textureRebuilt -= OnRebuilt; }

    // la llama el pulsador o el guion si nadie lo hace; solo vale una vez
    public void TriggerAlarm(bool byPlayer)
    {
        if (phase != Phase.Normal) return;
        phase = Phase.Alarma; alarmAt = elapsed;
        if (!byPlayer) Penalize("La alarma sonó sola: nadie la activó a tiempo", autoAlarmPenalty);
        if (FireManager.I != null) FireManager.I.StartFires();
        siren.Play();
        if (EmergencyLighting.I != null) EmergencyLighting.I.SetEmergency();
        if (byPlayer) CompleteMission("alarma");
        Hud.I.Msg(byPlayer ? "¡Activaste la alarma! Evacúa el edificio y ayuda a los demás." : "¡Suena la alarma de incendio! Nadie la activó a tiempo.", 6f);
        if (OnAlarm != null) OnAlarm();
        // el derrumbe llega unos segundos después
        StartCoroutine(BlockLater());
    }

    IEnumerator BlockLater()
    {
        yield return new WaitForSeconds(blockDelay);
        if (BlockedRoute.I != null && phase == Phase.Alarma) BlockedRoute.I.Block();
    }

    public void CompleteMission(string id)
    {
        foreach (Mission m in missions)
            if (m.id == id && !m.done) { m.done = true; Hud.I.Msg("Misión cumplida: " + m.text, 4f); Fx.PlayBeep(Camera.main.transform.position, 1200f); }
    }

    // llegó al patio: evacuada, y salvada por ti si la habías ayudado
    public void NpcSafe(NpcAgent n)
    {
        evacuatedNpc++;
        if (n.rescued) { savedByPlayer++; if (savedByPlayer >= 3) CompleteMission("salvar"); }
    }

    // las dos formas de perder: morir o que se acabe el tiempo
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

    public void PlayerArrived()
    {
        if (phase != Phase.Alarma || arriving) return;
        arriving = true;
        arrivalTime = elapsed - alarmAt;
        if (arrivalTime > idealTime) Penalize("Evacuación lenta (más de " + Hud.Fmt(idealTime) + ")", slowPenalty);
        StartCoroutine(Arrive());
    }

    // espera máximo 8 s a los que lo siguen
    IEnumerator Arrive()
    {
        float t = 0f; PlayerController p = PlayerController.I;
        while (t < 8f && p.followers.Count > 0) { t += Time.deltaTime; yield return null; }
        if (phase != Phase.Alarma) yield break;
        if (savedByPlayer >= minSavedForSuccess) Finish(true, "Llegaste vivo al punto de encuentro y ayudaste a otros.");
        else Finish(false, "Llegaste al punto de encuentro, pero dejaste atrás a demasiadas personas (mínimo " + minSavedForSuccess + ").");
    }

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
        // congelo todo para que nada se mueva detrás de los resultados
        Time.timeScale = 0f;
        if (siren != null) siren.Stop();
    }
}
