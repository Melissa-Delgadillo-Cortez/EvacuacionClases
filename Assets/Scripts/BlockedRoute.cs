using UnityEngine;
using UnityEngine.AI;

/// <summary>Derrumbe que bloquea la salida principal (NavMeshObstacle con carve). Obliga a recalcular rutas.</summary>
public class BlockedRoute : MonoBehaviour
{
    public static BlockedRoute I;
    public GameObject debris;
    void Awake() { I = this; if (debris != null) debris.SetActive(false); }

    public void Block()
    {
        if (debris == null) return;
        debris.SetActive(true);
        foreach (ExitSign s in ExitSign.All) if (s.exit == ExitSign.Exit.Main) s.SetState(2);
        NpcAgent.NotifyRouteChanged();
        Hud.I.Msg("¡DERRUMBE! La salida principal quedó bloqueada. Usa la ESCALERA DE EMERGENCIA (fondo del pasillo).", 7f);
    }
}
