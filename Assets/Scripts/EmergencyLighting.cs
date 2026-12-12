using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Al empezar la emergencia se cortan las luces normales y quedan solo las de emergencia (que laten).
/// Como el ControladorIluminacion del video: baja la luz del sol y entra poco a poco un Volume de posproceso.
/// </summary>
public class EmergencyLighting : MonoBehaviour
{
    // Acceso global.
    public static EmergencyLighting I;
    // Luces normales, luces rojas de emergencia y los paneles del techo (se apagan).
    public Light[] normalLights, emergencyLights;
    public Renderer[] panels;
    // Material del panel encendido y apagado.
    public Material panelOn, panelOff;
    // Color de la luz ambiente normal y en emergencia (casi oscuro).
    public Color ambientNormal = new Color(0.55f, 0.55f, 0.6f), ambientEmergency = new Color(0.07f, 0.07f, 0.09f);
    // El sol y su intensidad durante la emergencia.
    public Light sun; public float sunEmergency = 0.25f;
    // Volume de posproceso (viñeta roja) y cuánto tarda en entrar.
    public UnityEngine.Rendering.Volume emergencyVolume; public float transitionSeconds = 1.5f;
    // Verdadero cuando ya sonó la alarma.
    public bool emergency;
    // Intensidad original de cada luz de emergencia (para hacerlas latir).
    float[] baseInt;

    // Deja las luces de emergencia apagadas y la luz ambiente normal.
    void Awake()
    {
        I = this;
        if (sun == null) sun = RenderSettings.sun;
        if (emergencyVolume != null) emergencyVolume.weight = 0f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientNormal;
        baseInt = new float[emergencyLights.Length];
        for (int i = 0; i < emergencyLights.Length; i++) { baseInt[i] = emergencyLights[i].intensity; emergencyLights[i].enabled = false; }
    }

    // Se llama al sonar la alarma: apaga luces y paneles normales, enciende las rojas, oscurece el ambiente y el sol, y pone las señales de salida en modo emergencia.
    public void SetEmergency()
    {
        emergency = true;
        foreach (Light l in normalLights) if (l != null) l.enabled = false;
        foreach (Renderer r in panels) if (r != null) r.sharedMaterial = panelOff;
        foreach (Light l in emergencyLights) l.enabled = true;
        RenderSettings.ambientLight = ambientEmergency;
        if (sun != null) sun.intensity = sunEmergency;
        foreach (ExitSign s in ExitSign.All) s.SetState(1);
    }

    // En emergencia: el Volume entra gradualmente y las luces rojas laten (suben y bajan).
    void Update()
    {
        if (!emergency) return;
        if (emergencyVolume != null) emergencyVolume.weight = Mathf.MoveTowards(emergencyVolume.weight, 1f, Time.deltaTime / transitionSeconds);
        for (int i = 0; i < emergencyLights.Length; i++)
            emergencyLights[i].intensity = baseInt[i] * (0.55f + 0.45f * Mathf.PingPong(Time.time * 1.4f + i * 0.37f, 1f));
    }
}
