using UnityEngine;

public class SalidaNivel : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player")) ControlJuego.instancia.Victoria();
    }
}
