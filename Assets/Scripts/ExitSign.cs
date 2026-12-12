using System.Collections.Generic;
using UnityEngine;

/// <summary>Señal de salida con material de Shader Graph (_Estado: 0 normal, 1 emergencia, 2 bloqueada).</summary>
public class ExitSign : MonoBehaviour
{
    public enum Exit { Main, Emergency }
    public static List<ExitSign> All = new List<ExitSign>();
    public Exit exit; public Renderer rend; public TextMesh[] labels;
    MaterialPropertyBlock mpb;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void SetState(int s)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        rend.GetPropertyBlock(mpb); mpb.SetFloat("_Estado", s); rend.SetPropertyBlock(mpb);
        if (labels != null)
            foreach (TextMesh l in labels)
                l.text = s == 2 ? "BLOQUEADA" : (exit == Exit.Main ? "SALIDA" : "SALIDA EMERGENCIA");
    }
}
