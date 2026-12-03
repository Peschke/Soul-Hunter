using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Va en el Player, junto al PlayerController.
// Maneja los golpes que recibe el jugador y su muerte.
public class VidaJugador : MonoBehaviour
{
    [Header("Vida")]
    public int vidaMaxima = 3;
    public int vida;

    [Header("Escenas")]
    public string escenaDerrota = "GameOver";

    [Header("Parpadeo")]
    public float tiempoInvulnerable = 1f;
    public float intervaloParpadeo = 0.1f;
    [Tooltip("Color con el que parpadea el personaje al recibir daño.")]
    public Color colorDanio = new Color(1f, 0.25f, 0.25f, 1f);

    private SpriteRenderer sprite;
    private Rigidbody2D rb;
    private PlayerController controlador;
    private Color colorOriginal;
    private bool invulnerable = false;
    private bool muerto = false;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        controlador = GetComponent<PlayerController>();
        colorOriginal = sprite.color;
        vida = vidaMaxima;
    }

    // Lo llaman los enemigos al tocar al jugador
    public void RecibirDanio(int danio)
    {
        if (invulnerable || muerto) return;

        vida = vida - danio;

        if (vida <= 0)
        {
            Morir();
        }
        else
        {
            StartCoroutine(Parpadear());
        }
    }

    private IEnumerator Parpadear()
    {
        invulnerable = true;
        float tiempo = 0f;

        while (tiempo < tiempoInvulnerable)
        {
            sprite.color = colorDanio;
            yield return new WaitForSeconds(intervaloParpadeo);
            sprite.color = colorOriginal;
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempo = tiempo + intervaloParpadeo * 2f;
        }

        invulnerable = false;
    }

    private void Morir()
    {
        muerto = true;
        invulnerable = true;
        StopAllCoroutines();
        sprite.color = colorDanio; // queda en rojo mientras muere

        // El jugador deja de moverse
        if (controlador != null) controlador.enabled = false;
        rb.linearVelocity = Vector2.zero;

        // Espera 1 segundo para que se alcance a ver la muerte
        Invoke("DespuesDeMorir", 1f);
    }

    private void DespuesDeMorir()
    {
        // Sin GameManager (por ejemplo, probando Nivel1 directo en el editor): Game Over inmediato
        if (GameManager.instancia == null)
        {
            SceneManager.LoadScene(escenaDerrota);
            return;
        }

        GameManager.instancia.vidas = GameManager.instancia.vidas - 1;

        if (GameManager.instancia.vidas <= 0)
        {
            SceneManager.LoadScene(escenaDerrota);
        }
        else
        {
            // Todavía quedan vidas: se repite el nivel actual
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}