using UnityEngine;

// muebles que reaccionan a los impactos (ver Knockable.cs)
// las piezas NO pueden ser estáticas, si no, no se mueven
public static partial class FICCTBuilder
{
    static Transform MakeTable(Transform parent, string name, float mass, float threshold)
    {
        GameObject g = new GameObject(name); g.transform.SetParent(parent, false);
        Rigidbody rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = mass;
        Knockable k = g.AddComponent<Knockable>(); k.threshold = threshold; k.mass = mass; k.tip = 1.5f; k.carries = true;
        return g.transform;
    }

    // cx = centro en x, zBack = cara de atrás, lift = qué tan arriba de la mesa queda la carcasa
    static GameObject MakeMonitor(Transform parent, float cx, float zBack, float deskY, float lift)
    {
        GameObject g = new GameObject("Monitor"); g.transform.SetParent(parent, false);
        float yb = deskY + lift;
        Box(g.transform, "Carcasa", cx - 0.25f, yb, zBack, cx + 0.25f, yb + 0.3f, zBack + 0.05f, blackM, false, false);
        Box(g.transform, "Pantalla", cx - 0.23f, yb + 0.02f, zBack + 0.05f, cx + 0.23f, yb + 0.28f, zBack + 0.062f, screenM, false, false);
        Box(g.transform, "Pie", cx - 0.04f, deskY, zBack, cx + 0.04f, yb, zBack + 0.05f, blackM, false, false);
        BoxCollider bc = g.AddComponent<BoxCollider>();
        bc.center = new Vector3(cx, deskY + (lift + 0.3f) / 2f, zBack + 0.031f); bc.size = new Vector3(0.5f, lift + 0.3f, 0.062f);
        Rigidbody rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 3f;
        Knockable k = g.AddComponent<Knockable>(); k.threshold = 2.5f; k.mass = 3f; k.tip = 4f;
        return g;
    }
}
