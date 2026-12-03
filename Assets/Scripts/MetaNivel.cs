using UnityEngine;
using UnityEngine.SceneManagement;

// Va en un objeto vacío al final del nivel, con Box Collider 2D (Is Trigger marcado).
// En Nivel1: siguienteEscena = "Nivel2". En Nivel2: siguienteEscena = "Victoria".
public class MetaNivel : MonoBehaviour
{
    public string siguienteEscena = "Nivel2";

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player"))
        {
            SceneManager.LoadScene(siguienteEscena);
        }
    }
}
