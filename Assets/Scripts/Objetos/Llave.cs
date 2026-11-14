using UnityEngine;

public class Llave : MonoBehaviour
{
    public AudioClip sonido;

    Vector3 posicionInicial;

    void Start()
    {
        posicionInicial = transform.position;
    }

    void Update()
    {
        transform.position = posicionInicial + Vector3.up * Mathf.Sin(Time.time * 3) * 0.08f;
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        Jugador jugador = otro.GetComponent<Jugador>();
        if (jugador == null) return;

        jugador.llaves++;
        ControlJuego.instancia.ReproducirSonido(sonido);
        ControlJuego.instancia.MostrarMensaje("¡Conseguiste una llave!", 2.5f);
        Destroy(gameObject);
    }
}
