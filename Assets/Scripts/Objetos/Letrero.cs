using UnityEngine;

public class Letrero : MonoBehaviour
{
    [TextArea] public string texto;

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player")) ControlJuego.instancia.MostrarMensaje(texto);
    }

    void OnTriggerExit2D(Collider2D otro)
    {
        if (otro.CompareTag("Player")) ControlJuego.instancia.OcultarMensaje();
    }
}
