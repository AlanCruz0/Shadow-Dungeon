using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    public Jugador jugador;
    public VidaJugador vidaJugador;
    public RectTransform barraVida;
    public Text textoLlaves;

    void Update()
    {
        float porcentaje = (float)vidaJugador.vidaActual / vidaJugador.vidaMaxima;
        barraVida.localScale = new Vector3(porcentaje, 1, 1);
        textoLlaves.text = "x " + jugador.llaves;
    }
}
