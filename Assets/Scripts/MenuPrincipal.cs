using UnityEngine;
using UnityEngine.SceneManagement;

// Va en un objeto de la escena Menu (por ejemplo, en el mismo GameManager).
// Cada método public se conecta en el On Click () de su botón.
public class MenuPrincipal : MonoBehaviour
{
    public string primerNivel = "Nivel1";

    [Tooltip("Panel con el texto de instrucciones (empieza desactivado).")]
    public GameObject panelInstrucciones;

    public void Jugar()
    {
        if (GameManager.instancia != null)
        {
            GameManager.instancia.Reiniciar();
        }
        SceneManager.LoadScene(primerNivel);
    }

    public void MostrarInstrucciones()
    {
        if (panelInstrucciones != null) panelInstrucciones.SetActive(true);
    }

    public void OcultarInstrucciones()
    {
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
    }

    public void Salir()
    {
        Application.Quit();
        Debug.Log("Salir del juego"); // En el editor no se cierra: es normal
    }
}
