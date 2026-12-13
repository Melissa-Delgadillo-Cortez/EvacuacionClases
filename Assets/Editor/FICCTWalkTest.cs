using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Camina la escalera con el CharacterController real del jugador y avisa dónde se atora.</summary>
public static class FICCTWalkTest
{
    static string Flags(CollisionFlags f) { return ((f & CollisionFlags.Above) != 0 ? "ARRIBA " : "") + ((f & CollisionFlags.Sides) != 0 ? "LADOS " : "") + ((f & CollisionFlags.Below) != 0 ? "SUELO" : ""); }

    static void Walk(CharacterController cc, string name, Vector3 start, Vector3[] targets)
    {
        cc.enabled = false; cc.transform.position = start; cc.enabled = true;
        Physics.SyncTransforms();
        for (int s = 0; s < 40; s++) cc.Move(Vector3.down * 0.1f);   // se asienta en el piso
        int stuck = 0; int total = 0;
        foreach (Vector3 tg in targets)
        {
            for (int i = 0; i < 400; i++)
            {
                Vector3 p = cc.transform.position; Vector3 d = new Vector3(tg.x - p.x, 0, tg.z - p.z);
                if (d.magnitude < 0.12f) break;
                Vector3 before = p;
                CollisionFlags fl = cc.Move(d.normalized * 0.05f + Vector3.down * 0.08f);
                total++;
                if ((cc.transform.position - before).Equals(Vector3.zero) || Vector3.Distance(new Vector3(cc.transform.position.x, 0, cc.transform.position.z), new Vector3(before.x, 0, before.z)) < 0.005f)
                {
                    if (++stuck > 12) { Debug.Log("WALK " + name + ": ATORADO en " + cc.transform.position + " camino a " + tg + " flags: " + Flags(fl)); return; }
                }
                else stuck = 0;
            }
        }
        Debug.Log("WALK " + name + ": OK, termina en " + cc.transform.position + " (" + total + " pasos)");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT.unity");
        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        pc.enabled = false;
        CharacterController cc = pc.GetComponent<CharacterController>();
        float SXE = -5.5f, SXL1 = -8.2f, SXL0 = -10.6f, SZ0 = 6.1f, SZ1 = 9.5f, SZ2 = 10.3f, SZ3 = 13.7f;
        float zA = (SZ0 + SZ1) / 2f, zB = (SZ2 + SZ3) / 2f;
        foreach (float zoff in new[] { 0f, -0.8f, 0.8f })
            for (int f = 4; f >= 1; f--)
            {
                float y = 4f * f + 0.05f;
                // bajar: desde el lobby del piso f, por B hacia el oeste, giro en el descanso, y por A hacia el este
                Walk(cc, "BAJAR piso " + f + " z" + zoff, new Vector3(-3.5f, y, zB + zoff), new[] { new Vector3(SXL0 + 0.7f, 0, zB + zoff), new Vector3(SXL0 + 0.7f, 0, zA + zoff), new Vector3(-3.5f, 0, zA + zoff) });
            }
        foreach (float zoff in new[] { 0f, -0.8f, 0.8f })
            for (int f = 0; f < 4; f++)
            {
                float y = 4f * f + 0.05f;
                // subir: desde el lobby, por A hacia el oeste, giro, y por B hacia el este
                Walk(cc, "SUBIR piso " + f + " z" + zoff, new Vector3(-3.5f, y, zA + zoff), new[] { new Vector3(SXL0 + 0.7f, 0, zA + zoff), new Vector3(SXL0 + 0.7f, 0, zB + zoff), new Vector3(-3.5f, 0, zB + zoff) });
            }
    }
}
