using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Enciende los fuegos con el tiempo (corrutina): el incendio se propaga a zonas nuevas.</summary>
public class FireManager : MonoBehaviour
{
    // Acceso global al administrador de fuegos.
    public static FireManager I;
    // Los puntos del edificio donde puede empezar un fuego, cada uno con su retraso.
    public List<IgnitionPoint> points = new List<IgnitionPoint>();
    // Evita encender los fuegos dos veces.
    public bool started;
    // Momento (Time.time) en que se enciende el próximo fuego; lo usa la misión "Apagar el fuego" para no darse por cumplida si otro está por empezar.
    public float nextAt = -1f;
    void Awake() { I = this; }

    // Inicia la propagación del incendio (una sola vez).
    public void StartFires()
    {
        if (started) return;
        started = true; StartCoroutine(Run());
    }

    // Enciende los puntos en orden de retraso: cada uno espera su turno y crea un fuego allí, como si el incendio se propagara.
    IEnumerator Run()
    {
        points.Sort((a, b) => a.delay.CompareTo(b.delay));
        float t0 = Time.time; bool first = true;
        foreach (IgnitionPoint p in points)
        {
            nextAt = t0 + p.delay;
            while (Time.time - t0 < p.delay) yield return null;
            if (GameManager.I.phase == GameManager.Phase.Terminado) yield break;
            // Si el fuego está dentro de un aula con la puerta cerrada, no se propaga (cerrar la puerta ayuda).
            if (p.needsOpenDoor && p.door != null && p.door.IsClosed) continue;
            // Crea el fuego en ese punto y le anota piso, tramo y puerta (para calcular el humo).
            GameObject g = new GameObject("Fuego_" + p.label);
            g.transform.position = p.transform.position;
            FireSpot f = g.AddComponent<FireSpot>();
            f.floor = Mathf.Clamp(Mathf.FloorToInt((p.transform.position.y + 0.3f) / 4f), 0, 4);
            f.roomDoor = p.inRoom ? p.door : null;
            f.segment = SmokeSystem.SegOf(p.transform.position.z);
            // Avisa al jugador del primer fuego y, a veces, de los siguientes.
            if (first) { Hud.I.Msg("¡FUEGO en " + p.label + "! Busca el pulsador de alarma y un extintor.", 6f); first = false; }
            else if (Random.value < 0.5f) Hud.I.Msg("El fuego se propaga: " + p.label, 3f);
        }
    }
}
