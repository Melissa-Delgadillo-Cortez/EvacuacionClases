using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// punto donde puede empezar un fuego, lo lee FireManager
public class IgnitionPoint : MonoBehaviour
{
    public float delay; public string label; public Door door; public bool needsOpenDoor, inRoom;
}
