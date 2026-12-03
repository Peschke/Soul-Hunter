using UnityEngine;

// Hitbox de la espada del boss (igual que PuntoAtaque, guía 5),
// pero daña al jugador en vez de a los enemigos.
public class PuntoAtaqueBoss : MonoBehaviour
{
    public int danio = 1;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player"))
        {
            VidaJugador jugador = otro.GetComponentInParent<VidaJugador>();
            if (jugador != null)
            {
                jugador.RecibirDanio(danio);
            }
        }
    }
}
