using UnityEngine;

// Barra de vida: achica el "relleno" según la vida que queda.
// Asignar SOLO uno: jugador (barra del HUD) o boss (barra sobre su cabeza).
public class BarraVida : MonoBehaviour
{
    public VidaJugador jugador;
    public BossController boss;

    [Tooltip("Imagen de color que se achica a lo ancho.")]
    public RectTransform relleno;

    private int vidaMaxima;

    private void Start()
    {
        if (jugador != null)
        {
            vidaMaxima = jugador.vidaMaxima;
        }
        else if (boss != null)
        {
            vidaMaxima = boss.vida;
        }
    }

    void Update()
    {
        int vidaActual = 0;

        if (jugador != null)
        {
            vidaActual = jugador.vida;
        }
        else if (boss != null)
        {
            vidaActual = boss.vida;
        }

        if (vidaMaxima <= 0) return;

        float porcentaje = Mathf.Clamp01((float)vidaActual / vidaMaxima);
        relleno.localScale = new Vector3(porcentaje, 1f, 1f);
    }
}
