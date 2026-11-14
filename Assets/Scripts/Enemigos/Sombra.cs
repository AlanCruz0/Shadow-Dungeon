using UnityEngine;

public class Sombra : MonoBehaviour
{
    public int vida = 3;
    public int dano = 1;
    public float velocidad = 1.2f;
    public float velocidadPersecucion = 1.8f;
    public float radioDeteccion = 4f;
    public Vector2 recorrido = new Vector2(4, 0);
    public AudioClip sonidoGolpe;
    public AudioClip sonidoDesaparecer;
    public GameObject efectoDesaparecer;

    Rigidbody2D cuerpo;
    SpriteRenderer sprite;
    Transform jugador;
    Color colorNormal;
    Vector2 puntoA;
    Vector2 puntoB;
    Vector2 destino;
    float tiempoEmpuje;

    void Start()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        jugador = GameObject.FindWithTag("Player").transform;
        colorNormal = sprite.color;
        puntoA = transform.position;
        puntoB = puntoA + recorrido;
        destino = puntoB;
    }

    void FixedUpdate()
    {
        if (tiempoEmpuje > 0)
        {
            tiempoEmpuje -= Time.fixedDeltaTime;
            return;
        }

        if (Vector2.Distance(cuerpo.position, jugador.position) < radioDeteccion)
        {
            MoverHacia(jugador.position, velocidadPersecucion);
        }
        else
        {
            if (Vector2.Distance(cuerpo.position, destino) < 0.1f)
                destino = destino == puntoA ? puntoB : puntoA;
            MoverHacia(destino, velocidad);
        }
    }

    void MoverHacia(Vector2 objetivo, float rapidez)
    {
        Vector2 direccion = (objetivo - cuerpo.position).normalized;
        cuerpo.linearVelocity = direccion * rapidez;
        if (direccion.x != 0) sprite.flipX = direccion.x < 0;
    }

    void OnCollisionStay2D(Collision2D choque)
    {
        VidaJugador vidaJugador = choque.gameObject.GetComponent<VidaJugador>();
        if (vidaJugador != null) vidaJugador.RecibirDano(dano, transform.position);
    }

    public void RecibirDano(int cantidad, Vector2 direccionGolpe)
    {
        vida -= cantidad;

        if (vida <= 0)
        {
            ControlJuego.instancia.ReproducirSonido(sonidoDesaparecer);
            if (efectoDesaparecer != null)
                Destroy(Instantiate(efectoDesaparecer, transform.position, Quaternion.identity), 0.5f);
            Destroy(gameObject);
            return;
        }

        ControlJuego.instancia.ReproducirSonido(sonidoGolpe);
        cuerpo.linearVelocity = direccionGolpe * 6f;
        tiempoEmpuje = 0.2f;
        sprite.color = new Color(1f, 0.35f, 0.35f);
        Invoke(nameof(RestaurarColor), 0.1f);
    }

    void RestaurarColor()
    {
        sprite.color = colorNormal;
    }
}
