using UnityEngine;

// Objeto persistente: se coloca UNA sola vez, en la escena Menu,
// y sobrevive a los cambios de escena gracias a DontDestroyOnLoad.
public class GameManager : MonoBehaviour
{
    public static GameManager instancia;

    [Header("Valores iniciales de la partida")]
    public int vidasIniciales = 3;

    [Header("Estado actual")]
    public int puntaje = 0;
    public int vidas = 3;

    private void Awake()
    {
        if (instancia == null)
        {
            instancia = this;
            DontDestroyOnLoad(gameObject);
            Reiniciar();
        }
        else
        {
            // Ya existe uno (por ejemplo, al volver al menú): se destruye el duplicado
            Destroy(gameObject);
        }
    }

    // Deja la partida en cero. Se llama al presionar Jugar o Reintentar,
    // si no, después de un Game Over las vidas quedarían en 0.
    public void Reiniciar()
    {
        puntaje = 0;
        vidas = vidasIniciales;
    }
}
