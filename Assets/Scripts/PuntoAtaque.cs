using UnityEngine;

public class PuntoAtaque : MonoBehaviour
{
    public int danio = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            Debug.Log("Atacando enemigo");

            EnemyController enemigo = collision.GetComponent<EnemyController>();

            if (enemigo != null)
            {
                // Se usa la posición del jugador (padre) como origen, para que el
                // enemigo siempre sea empujado lejos del jugador
                Vector2 origen = transform.parent != null
                    ? (Vector2)transform.parent.position
                    : (Vector2)transform.position;
                enemigo.RecibirDanio(danio, origen);
            }
        }
    }
}