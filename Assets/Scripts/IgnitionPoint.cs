using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Punto donde puede empezar un fuego: cuándo (delay), dónde (label) y qué puerta lo afecta. Lo lee FireManager.</summary>
public class IgnitionPoint : MonoBehaviour
{
    public float delay; public string label; public Door door; public bool needsOpenDoor, inRoom;
}
