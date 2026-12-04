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
    [Tooltip("Segundos que se espera tras morir, para que se vea la animación de muerte.")]
    public float esperaTrasMorir = 1.5f;

    [Header("Parpadeo")]
    public float tiempoInvulnerable = 1f;
    public float intervaloParpadeo = 0.1f;
    [Tooltip("Color con el que parpadea el personaje al recibir daño.")]
    public Color colorDanio = new Color(1f, 0.25f, 0.25f, 1f);

    private SpriteRenderer sprite;
    private Rigidbody2D rb;
    private PlayerController controlador;
    private Animator anim;
    private Color colorOriginal;
    private bool invulnerable = false;
    private bool muerto = false;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        controlador = GetComponent<PlayerController>();
        anim = GetComponent<Animator>();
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
            // Animación de golpe (si estaba atacando, el ataque se corta)
            if (controlador != null) controlador.finAtaque();
            if (anim != null) anim.SetTrigger("hurt");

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
        if (controlador != null)
        {
            controlador.finAtaque();
            controlador.enabled = false;
            // Si murió colgado de una pared (gravedad en 0), que igual caiga al suelo
            rb.gravityScale = controlador.gravedadNormal;
        }
        rb.linearVelocity = Vector2.zero;

        // Animación de muerte. Se apagan los estados de pared y el roll,
        // porque desde Any State podrían sacarlo de la animación de muerte.
        if (anim != null)
        {
            anim.SetBool("iswallsliding", false);
            anim.SetBool("iswallhang", false);
            anim.SetBool("iswallclimbing", false);
            anim.ResetTrigger("dash");
            anim.ResetTrigger("hurt");
            anim.ResetTrigger("slide");
            anim.SetBool("isDead", true);
        }

        // Espera para que se alcance a ver la animación de muerte
        Invoke("DespuesDeMorir", esperaTrasMorir);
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