using System.Collections;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Header("vida")]
    public int vida = 2;

    [Header("Repulsion")]
    public float fuerzaRepulsion = 8f;
    public float impulsoVertical = 0.5f;

    [Header("Parpadeo")]
    public float tiempoInvulnerable = 0.5f;
    public float intervaloParpadeo = 0.08f;

    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private bool invulnerable = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
    }

    public void RecibirDanio(int danio, Vector2 origenGolpe) 
    {
        if (invulnerable) return;
        vida = vida - danio;
        Repeler(origenGolpe);

        if (vida <= 0) { Morir(); }
        else { StartCoroutine(Parpadear()); }
    }
    private void Repeler(Vector2 origenGolpe)
    {
        // Lado desde el que llega el golpe (-1 o 1) + componente vertical, normalizado
        float lado = Mathf.Sign(transform.position.x - origenGolpe.x);
        Vector2 direccion = new Vector2(lado, impulsoVertical).normalized;

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(direccion * fuerzaRepulsion, ForceMode2D.Impulse);
    }

    private IEnumerator Parpadear()
    {
        invulnerable = true;
        float tiempo = 0f;

        while (tiempo < tiempoInvulnerable)
        {
            sprite.color = new Color(1f, 1f, 1f, 0.3f);
            yield return new WaitForSeconds(intervaloParpadeo);
            sprite.color = Color.white;
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempo = tiempo + intervaloParpadeo * 2f;
        }
        invulnerable = false;
    }
    private void Morir()
    {
        invulnerable = true;
        sprite.color = Color.white;
        Destroy(gameObject, 0.3f);
    }
}
