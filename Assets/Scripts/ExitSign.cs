using System.Collections.Generic;
using UnityEngine;

/// <summary>Señal de salida con material de Shader Graph (_Estado: 0 normal, 1 emergencia, 2 bloqueada).</summary>
public class ExitSign : MonoBehaviour
{
    // Tipo de salida: la principal o la escalera de emergencia.
    public enum Exit { Main, Emergency }
    // Todas las señales, para cambiarlas a la vez.
    public static List<ExitSign> All = new List<ExitSign>();
    // Qué salida señala, el panel que se ilumina y sus textos.
    public Exit exit; public Renderer rend; public TextMesh[] labels;
    // Permite cambiar el parámetro del shader en esta señal sin tocar el material de las demás.
    MaterialPropertyBlock mpb;

    // Se registra en la lista al activarse.
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // Cambia el estado del shader (0 normal, 1 emergencia, 2 bloqueada) y el texto: 'BLOQUEADA' si está cerrada.
    public void SetState(int s)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        rend.GetPropertyBlock(mpb); mpb.SetFloat("_Estado", s); rend.SetPropertyBlock(mpb);
        if (labels != null)
            foreach (TextMesh l in labels)
                l.text = s == 2 ? "BLOQUEADA" : (exit == Exit.Main ? "SALIDA" : "SALIDA EMERGENCIA");
    }
}
