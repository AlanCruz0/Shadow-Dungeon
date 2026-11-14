using UnityEngine;
using UnityEngine.InputSystem;

public class PuertaBloqueada : MonoBehaviour
{
    public Sprite spriteAbierta;
    public Collider2D bloqueo;
    public AudioClip sonidoAbrir;
    public AudioClip sonidoCerrada;

    Jugador jugadorCerca;
    bool abierta;

    void Update()
    {
        if (abierta || jugadorCerca == null || Time.timeScale == 0) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (jugadorCerca.llaves > 0)
                Abrir();
            else
            {
                ControlJuego.instancia.ReproducirSonido(sonidoCerrada);
                ControlJuego.instancia.MostrarMensaje("Está cerrada. Necesitas una llave.", 2f);
            }
        }
    }

    void Abrir()
    {
        abierta = true;
        jugadorCerca.llaves--;
        bloqueo.enabled = false;
        GetComponent<SpriteRenderer>().sprite = spriteAbierta;
        ControlJuego.instancia.ReproducirSonido(sonidoAbrir);
        ControlJuego.instancia.OcultarMensaje();
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        Jugador jugador = otro.GetComponent<Jugador>();
        if (jugador == null || abierta) return;

        jugadorCerca = jugador;
        ControlJuego.instancia.MostrarMensaje("Presiona E para abrir la puerta");
    }

    void OnTriggerExit2D(Collider2D otro)
    {
        if (otro.GetComponent<Jugador>() == null) return;

        jugadorCerca = null;
        if (!abierta) ControlJuego.instancia.OcultarMensaje();
    }
}
