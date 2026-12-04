using UnityEngine;

public class PuntoAtaque : MonoBehaviour
{
    public int danio = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            Debug.Log("Atacando enemigo");

            // Se usa la posición del jugador (padre) como origen, para que el
            // enemigo siempre sea empujado lejos del jugador
            Vector2 origen = transform.parent != null
                ? (Vector2)transform.parent.position
                : (Vector2)transform.position;

            EnemyController enemigo = collision.GetComponent<EnemyController>();
            if (enemigo != null)
            {
                enemigo.RecibirDanio(danio, origen);
            }

            // El boss también tiene el tag Enemy, pero usa su propio script
            BossController boss = collision.GetComponent<BossController>();
            if (boss != null)
            {
                boss.RecibirDanio(danio, origen);
            }

            // Los esqueletos también usan su propio script
            EsqueletoController esqueleto = collision.GetComponent<EsqueletoController>();
            if (esqueleto != null)
            {
                esqueleto.RecibirDanio(danio, origen);
            }
        }
    }
}