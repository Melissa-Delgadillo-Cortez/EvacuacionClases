using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// va prendiendo los fuegos con el tiempo, asi parece que el incendio se propaga
public class FireManager : MonoBehaviour
{
    public static FireManager I;
    public List<IgnitionPoint> points = new List<IgnitionPoint>();
    public bool started;
    // cuando se prende el proximo, lo usa la mision de apagar el fuego
    public float nextAt = -1f;
    void Awake() { I = this; }

    public void StartFires()
    {
        if (started) return;
        started = true; StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        points.Sort((a, b) => a.delay.CompareTo(b.delay));
        float t0 = Time.time; bool first = true;
        foreach (IgnitionPoint p in points)
        {
            nextAt = t0 + p.delay;
            while (Time.time - t0 < p.delay) yield return null;
            if (GameManager.I.phase == GameManager.Phase.Terminado) yield break;
            // aula con la puerta cerrada: ahi el fuego no se propaga
            if (p.needsOpenDoor && p.door != null && p.door.IsClosed) continue;
            GameObject g = new GameObject("Fuego_" + p.label);
            g.transform.position = p.transform.position;
            FireSpot f = g.AddComponent<FireSpot>();
            f.floor = Mathf.Clamp(Mathf.FloorToInt((p.transform.position.y + 0.3f) / 4f), 0, 4);
            f.roomDoor = p.inRoom ? p.door : null;
            f.segment = SmokeSystem.SegOf(p.transform.position.z);
            if (first) { Hud.I.Msg("¡FUEGO en " + p.label + "! Busca el pulsador de alarma y un extintor.", 6f); first = false; }
            else if (Random.value < 0.5f) Hud.I.Msg("El fuego se propaga: " + p.label, 3f);
        }
    }
}
