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

    [Header("Ataque al jugador")]
    public int danioAlJugador = 1;

    [Header("Puntaje")]
    public int puntosAlMorir = 100;

    private Rigidbody2D rb;
    private bool muerto = false;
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
        muerto = true;
        sprite.color = Color.white;

        // Puntaje por matar al enemigo
        if (GameManager.instancia != null)
        {
            GameManager.instancia.puntaje = GameManager.instancia.puntaje + puntosAlMorir;
        }

        Destroy(gameObject, 0.3f);
    }

    // Daño al jugador por contacto. Se usa Stay para que siga dañando
    // si el jugador se queda pegado (la invulnerabilidad evita golpes seguidos).
    private void OnCollisionStay2D(Collision2D colision)
    {
        if (muerto) return;

        if (colision.collider.CompareTag("Player"))
        {
            VidaJugador jugador = colision.collider.GetComponentInParent<VidaJugador>();
            if (jugador != null)
            {
                jugador.RecibirDanio(danioAlJugador);
            }
        }
    }
}
