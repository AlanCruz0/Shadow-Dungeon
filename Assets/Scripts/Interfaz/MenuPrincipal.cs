using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuPrincipal : MonoBehaviour
{
    public string primerNivel = "Nivel1_Entrada";
    public Text textoNivel;

    string nivelGuardado;

    void Start()
    {
        nivelGuardado = PlayerPrefs.GetString(ControlJuego.ClaveUltimoNivel, primerNivel);
        if (!Application.CanStreamedLevelBeLoaded(nivelGuardado)) nivelGuardado = primerNivel;

        // "Nivel1_Entrada" se muestra como "Nivel 1 - Entrada"
        string nombreVisible = nivelGuardado.Replace("_", " - ").Replace("Nivel", "Nivel ");
        if (PlayerPrefs.HasKey(ControlJuego.ClaveUltimoNivel))
            textoNivel.text = "Continuarás en: " + nombreVisible;
        else
            textoNivel.text = "Comenzarás en: " + nombreVisible;
    }

    public void Jugar()
    {
        SceneManager.LoadScene(nivelGuardado);
    }

    public void Salir()
    {
        Application.Quit();
    }
}
