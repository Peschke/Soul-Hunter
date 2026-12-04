using UnityEngine;

// Va en un objeto vacío con Box Collider 2D (Is Trigger marcado),
// por ejemplo en el fondo de un pozo con agua.
// Si el jugador entra, pierde toda su vida (y con eso una vida de la partida).
public class ZonaMuerte : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D otro)
    {
        Matar(otro);
    }

    // También en Stay: si el jugador cae mientras parpadea (invulnerable),
    // el golpe se aplica apenas termina la invulnerabilidad.
    private void OnTriggerStay2D(Collider2D otro)
    {
        Matar(otro);
    }

    private void Matar(Collider2D otro)
    {
        if (!otro.CompareTag("Player")) return;

        VidaJugador vida = otro.GetComponent<VidaJugador>();
        if (vida != null && vida.vida > 0)
        {
            vida.RecibirDanio(vida.vidaMaxima);
        }
    }
}
