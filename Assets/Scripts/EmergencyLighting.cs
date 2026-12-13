using System.Collections.Generic;
using UnityEngine;

// al sonar la alarma se cortan las luces normales y quedan las de emergencia, que laten
public class EmergencyLighting : MonoBehaviour
{
    public static EmergencyLighting I;
    public Light[] normalLights, emergencyLights;
    public Renderer[] panels;
    public Material panelOn, panelOff;
    public Color ambientNormal = new Color(0.55f, 0.55f, 0.6f), ambientEmergency = new Color(0.07f, 0.07f, 0.09f);
    public Light sun; public float sunEmergency = 0.25f;
    // volume de posproceso (vineta roja) que entra de a poco
    public UnityEngine.Rendering.Volume emergencyVolume; public float transitionSeconds = 1.5f;
    public bool emergency;
    // intensidad original, para hacerlas latir
    float[] baseInt;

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

    // el volume entra gradual y las luces rojas laten
    void Update()
    {
        if (!emergency) return;
        if (emergencyVolume != null) emergencyVolume.weight = Mathf.MoveTowards(emergencyVolume.weight, 1f, Time.deltaTime / transitionSeconds);
        for (int i = 0; i < emergencyLights.Length; i++)
            emergencyLights[i].intensity = baseInt[i] * (0.55f + 0.45f * Mathf.PingPong(Time.time * 1.4f + i * 0.37f, 1f));
    }
}
