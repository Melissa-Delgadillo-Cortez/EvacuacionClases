using UnityEngine;
using UnityEngine.AI;

/// <summary>Derrumbe que bloquea la salida principal (NavMeshObstacle con carve). Obliga a recalcular rutas.</summary>
public class BlockedRoute : MonoBehaviour
{
    // Acceso global a la ruta bloqueable.
    public static BlockedRoute I;
    // Los escombros que cierran la salida (empiezan ocultos).
    public GameObject debris;
    // Se registra y esconde los escombros.
    void Awake() { I = this; if (debris != null) debris.SetActive(false); }

    // Derrumbe: muestra los escombros, pone la señal de la salida principal en 'BLOQUEADA', avisa a las personas que recalculen y muestra un mensaje.
    public void Block()
    {
        if (debris == null) return;
        debris.SetActive(true);
        foreach (ExitSign s in ExitSign.All) if (s.exit == ExitSign.Exit.Main) s.SetState(2);
        NpcAgent.NotifyRouteChanged();
        Hud.I.Msg("¡DERRUMBE! La salida principal quedó bloqueada. Usa la ESCALERA DE EMERGENCIA (fondo del pasillo).", 7f);
    }
}
