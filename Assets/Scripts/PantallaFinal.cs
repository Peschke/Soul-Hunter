using UnityEngine;
using UnityEngine.SceneManagement;

// Sirve para las escenas GameOver y Victoria.
// Botón Reintentar -> Reintentar()   Botón Menú -> VolverAlMenu()
public class PantallaFinal : MonoBehaviour
{
    public string nivel = "Nivel1";
    public string menu = "Menu";

    public void Reintentar()
    {
        if (GameManager.instancia != null)
        {
            GameManager.instancia.Reiniciar();
        }
        SceneManager.LoadScene(nivel);
    }

    public void VolverAlMenu()
    {
        SceneManager.LoadScene(menu);
    }
}
