using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ControlJuego : MonoBehaviour
{
    public static ControlJuego instancia;
    public const string ClaveUltimoNivel = "UltimoNivel";

    public GameObject panelPausa;
    public GameObject panelDerrota;
    public GameObject panelVictoria;
    public GameObject cajaMensaje;
    public Text textoMensaje;
    public AudioClip sonidoVictoria;
    public AudioClip sonidoDerrota;
    public string siguienteEscena = "Nivel2_Cripta";
    public string escenaMenu = "Menu";

    AudioSource fuenteAudio;
    bool terminado;
    bool gano;

    void Awake()
    {
        instancia = this;
        fuenteAudio = GetComponent<AudioSource>();
        Time.timeScale = 1;
        panelPausa.SetActive(false);
        panelDerrota.SetActive(false);
        panelVictoria.SetActive(false);
        OcultarMensaje();
        GuardarNivel(SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        if (terminado)
        {
            if (gano && teclado.enterKey.wasPressedThisFrame) Continuar();
            if (!gano && teclado.rKey.wasPressedThisFrame) Reiniciar();
            return;
        }

        if (teclado.escapeKey.wasPressedThisFrame) Pausar(!panelPausa.activeSelf);
        if (panelPausa.activeSelf && teclado.rKey.wasPressedThisFrame) Reiniciar();
        if (panelPausa.activeSelf && teclado.mKey.wasPressedThisFrame) IrAlMenu();
    }

    public void Pausar(bool pausar)
    {
        panelPausa.SetActive(pausar);
        Time.timeScale = pausar ? 0 : 1;
    }

    public void Derrota()
    {
        terminado = true;
        panelDerrota.SetActive(true);
        ReproducirSonido(sonidoDerrota);
        Time.timeScale = 0;
    }

    public void Victoria()
    {
        if (terminado) return;
        terminado = true;
        gano = true;
        panelVictoria.SetActive(true);
        ReproducirSonido(sonidoVictoria);
        Time.timeScale = 0;

        if (Application.CanStreamedLevelBeLoaded(siguienteEscena)) GuardarNivel(siguienteEscena);
    }

    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void IrAlMenu()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(escenaMenu);
    }

    void GuardarNivel(string nombreEscena)
    {
        PlayerPrefs.SetString(ClaveUltimoNivel, nombreEscena);
        PlayerPrefs.Save();
    }

    void Continuar()
    {
        // Mientras no exista el siguiente nivel, se vuelve a jugar este
        if (Application.CanStreamedLevelBeLoaded(siguienteEscena))
            SceneManager.LoadScene(siguienteEscena);
        else
            Reiniciar();
    }

    public void ReproducirSonido(AudioClip sonido)
    {
        if (sonido != null) fuenteAudio.PlayOneShot(sonido);
    }

    public void MostrarMensaje(string texto, float duracion = 0)
    {
        textoMensaje.text = texto;
        cajaMensaje.SetActive(true);
        CancelInvoke(nameof(OcultarMensaje));
        if (duracion > 0) Invoke(nameof(OcultarMensaje), duracion);
    }

    public void OcultarMensaje()
    {
        // Los letreros y la puerta llaman a esto también mientras se descarga la escena
        if (cajaMensaje != null) cajaMensaje.SetActive(false);
    }
}
