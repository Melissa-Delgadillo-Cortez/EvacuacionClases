using UnityEngine;
using UnityEngine.AI;

// derrumbe que tapa la salida principal (NavMeshObstacle con carve) y obliga a recalcular rutas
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
