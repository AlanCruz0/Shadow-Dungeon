using UnityEngine;

public class VidaJugador : MonoBehaviour
{
    public int vidaMaxima = 5;
    public int vidaActual;
    public float tiempoInvulnerable = 1f;
    public float fuerzaEmpuje = 6f;
    public AudioClip sonidoDano;

    Jugador jugador;
    SpriteRenderer sprite;
    float finInvulnerable;

    void Awake()
    {
        jugador = GetComponent<Jugador>();
        sprite = GetComponent<SpriteRenderer>();
        vidaActual = vidaMaxima;
    }

    void Update()
    {
        // Parpadea mientras es invulnerable
        if (Time.time < finInvulnerable)
            sprite.enabled = Mathf.FloorToInt(Time.time * 12) % 2 == 0;
        else
            sprite.enabled = true;
    }

    public void RecibirDano(int cantidad, Vector2 origen)
    {
        if (vidaActual <= 0 || Time.time < finInvulnerable) return;

        vidaActual -= cantidad;
        finInvulnerable = Time.time + tiempoInvulnerable;
        ControlJuego.instancia.ReproducirSonido(sonidoDano);

        Vector2 direccion = ((Vector2)transform.position - origen).normalized;
        jugador.Empujar(direccion * fuerzaEmpuje);

        if (vidaActual <= 0)
        {
            vidaActual = 0;
            ControlJuego.instancia.Derrota();
        }
    }
}
