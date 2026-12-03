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
                enemigo.RecibirDanio(danio, transform.position);
            }
        }
    }
}