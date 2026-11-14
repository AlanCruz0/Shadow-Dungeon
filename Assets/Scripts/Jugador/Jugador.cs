using UnityEngine;
using UnityEngine.InputSystem;

public class Jugador : MonoBehaviour
{
    public float velocidad = 4f;
    public int dano = 1;
    public float alcanceAtaque = 0.8f;
    public float radioAtaque = 0.55f;
    public float tiempoEntreAtaques = 0.35f;
    public SpriteRenderer espada;
    public AudioClip sonidoEspada;
    public int llaves = 0;

    Rigidbody2D cuerpo;
    SpriteRenderer sprite;
    Vector2 entrada;
    Vector2 direccion = Vector2.down;
    float siguienteAtaque;
    float tiempoEmpuje;

    void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        espada.enabled = false;
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null || Time.timeScale == 0) return;

        entrada = Vector2.zero;
        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) entrada.y = 1;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) entrada.y = -1;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) entrada.x = -1;
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) entrada.x = 1;

        // Solo cuatro direcciones: lo horizontal tiene prioridad
        if (entrada.x != 0) entrada.y = 0;

        if (entrada != Vector2.zero) direccion = entrada;
        if (entrada.x != 0) sprite.flipX = entrada.x < 0;

        if (teclado.spaceKey.wasPressedThisFrame && Time.time >= siguienteAtaque) Atacar();
    }

    void FixedUpdate()
    {
        if (tiempoEmpuje > 0)
        {
            tiempoEmpuje -= Time.fixedDeltaTime;
            return;
        }
        cuerpo.linearVelocity = entrada * velocidad;
    }

    void Atacar()
    {
        siguienteAtaque = Time.time + tiempoEntreAtaques;
        ControlJuego.instancia.ReproducirSonido(sonidoEspada);

        Vector2 puntoAtaque = (Vector2)transform.position + direccion * alcanceAtaque;
        espada.transform.position = puntoAtaque;
        espada.transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, direccion));
        espada.enabled = true;
        Invoke(nameof(GuardarEspada), 0.15f);

        Collider2D[] golpeados = Physics2D.OverlapCircleAll(puntoAtaque, radioAtaque);
        foreach (Collider2D golpeado in golpeados)
        {
            Sombra sombra = golpeado.GetComponent<Sombra>();
            if (sombra != null) sombra.RecibirDano(dano, direccion);
        }
    }

    void GuardarEspada()
    {
        espada.enabled = false;
    }

    public void Empujar(Vector2 fuerza)
    {
        cuerpo.linearVelocity = fuerza;
        tiempoEmpuje = 0.15f;
    }
}
