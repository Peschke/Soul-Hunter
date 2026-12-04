using System.Collections;
using UnityEngine;

// Esqueletos (blanco "esqueleto_malito" y amarillo "veneko").
// Mismo script para los dos: cambian los valores en el inspector.
//
// Reglas:
// - Al ver al jugador DELANTE de él, se acerca y lanza el ataque normal.
// - Después espera (esperaEstocada) y desde ahí solo ataca con estocada,
//   un ataque cada "cadenciaAtaque" segundos, retrocediendo un paso en cada una.
// - Si el jugador queda a su espalda, se queda en idle "esperaEspalda" segundos,
//   se da vuelta y vuelve a empezar con el ataque normal.
public class EsqueletoController : MonoBehaviour
{
    [Header("Vida")]
    public int vida = 1;

    [Header("Repulsion")]
    public float fuerzaRepulsion = 5f;
    public float impulsoVertical = 0.4f;
    public float tiempoRepulsion = 0.2f;

    [Header("Parpadeo")]
    public float tiempoInvulnerable = 0.5f;
    public float intervaloParpadeo = 0.08f;

    [Header("Puntaje")]
    public int puntosAlMorir = 100;

    [Header("Deteccion")]
    [Tooltip("Si se deja vacío, busca solo al objeto con tag Player.")]
    public Transform jugador;
    public float rangoVision = 7f;
    [Tooltip("Diferencia de altura máxima para verlo (que no vea a través de plataformas).")]
    public float alturaVision = 2.5f;
    public float rangoAtaque = 1.8f;
    public float velocidadCaminar = 1.5f;

    [Header("Ataque")]
    public GameObject puntoAtaque;
    [Tooltip("Largo del clip 'ataque'.")]
    public float duracionAtaque = 0.85f;
    [Tooltip("Largo del clip 'ataque_estocada'.")]
    public float duracionEstocada = 0.68f;
    [Tooltip("Espera entre el ataque normal y la primera estocada.")]
    public float esperaEstocada = 2f;
    [Tooltip("Cada cuántos segundos lanza una estocada.")]
    public float cadenciaAtaque = 1.5f;
    [Tooltip("Fuerza del paso hacia atrás al dar la estocada.")]
    public float fuerzaRetroceso = 4f;

    [Header("Espalda")]
    [Tooltip("Segundos en idle cuando el jugador queda detrás, antes de darse vuelta.")]
    public float esperaEspalda = 1.5f;

    [Header("Muerte")]
    [Tooltip("Largo del clip 'muerte'.")]
    public float tiempoMuerte = 0.85f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private Color colorOriginal;

    // Variables de estado (guía 7)
    private bool invulnerable = false;
    private bool repelido = false;
    private bool muerto = false;
    private bool atacando = false;
    private bool yaAtacoNormal = false;   // el primer ataque al verlo ya se hizo
    private bool esperandoEspalda = false;
    private bool mirandoDerecha = true;

    // Contadores
    private float tiempoAtaque;           // lo que queda del golpe actual
    private float tiempoParaAtacar;       // lo que falta para poder atacar de nuevo
    private float tiempoEspalda;

    private float direccionMovimiento;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        colorOriginal = sprite.color;

        // Para poder copiarlo a cualquier nivel sin arrastrar al jugador a mano
        if (jugador == null)
        {
            GameObject objetoJugador = GameObject.FindWithTag("Player");
            if (objetoJugador != null)
            {
                jugador = objetoJugador.transform;
            }
        }

        if (puntoAtaque != null) puntoAtaque.SetActive(false);
    }

    void Update()
    {
        if (muerto) return;

        direccionMovimiento = 0f;

        if (tiempoParaAtacar > 0f)
        {
            tiempoParaAtacar = tiempoParaAtacar - Time.deltaTime;
        }

        // Mientras golpea no hace nada más
        if (atacando)
        {
            tiempoAtaque = tiempoAtaque - Time.deltaTime;
            if (tiempoAtaque <= 0f)
            {
                atacando = false;
            }
            ActualizarAnimaciones();
            return;
        }

        // El jugador quedó a su espalda: idle, luego se da vuelta
        if (esperandoEspalda)
        {
            tiempoEspalda = tiempoEspalda - Time.deltaTime;
            if (tiempoEspalda <= 0f)
            {
                esperandoEspalda = false;
                Voltear();
                yaAtacoNormal = false;   // vuelve a empezar con el ataque normal
                tiempoParaAtacar = 0f;
            }
            ActualizarAnimaciones();
            return;
        }

        if (jugador == null || !LoVe())
        {
            // No lo ve: idle, y la próxima vez que lo vea parte con el ataque normal
            yaAtacoNormal = false;
            ActualizarAnimaciones();
            return;
        }

        if (!EstaDelante())
        {
            esperandoEspalda = true;
            tiempoEspalda = esperaEspalda;
            ActualizarAnimaciones();
            return;
        }

        float distancia = Mathf.Abs(jugador.position.x - transform.position.x);

        if (distancia > rangoAtaque)
        {
            // Se acerca caminando (en_guardia)
            direccionMovimiento = mirandoDerecha ? velocidadCaminar : -velocidadCaminar;
        }
        else if (tiempoParaAtacar <= 0f)
        {
            if (!yaAtacoNormal)
            {
                AtaqueNormal();
            }
            else
            {
                Estocada();
            }
        }

        ActualizarAnimaciones();
    }

    private void FixedUpdate()
    {
        if (muerto) return;

        if (!repelido)
        {
            rb.linearVelocity = new Vector2(direccionMovimiento, rb.linearVelocity.y);
        }
    }

    private bool LoVe()
    {
        float distanciaX = Mathf.Abs(jugador.position.x - transform.position.x);
        float distanciaY = Mathf.Abs(jugador.position.y - transform.position.y);
        return distanciaX <= rangoVision && distanciaY <= alturaVision;
    }

    private bool EstaDelante()
    {
        bool jugadorADerecha = jugador.position.x > transform.position.x;
        return jugadorADerecha == mirandoDerecha;
    }

    private void AtaqueNormal()
    {
        atacando = true;
        yaAtacoNormal = true;
        tiempoAtaque = duracionAtaque;
        // La primera estocada llega "esperaEstocada" segundos después de terminar este golpe
        tiempoParaAtacar = duracionAtaque + esperaEstocada;
        anim.SetTrigger("atacar");
    }

    private void Estocada()
    {
        atacando = true;
        tiempoAtaque = duracionEstocada;
        tiempoParaAtacar = cadenciaAtaque;
        anim.SetTrigger("estocada");
        StartCoroutine(Retroceso());
    }

    // Un paso hacia atrás al dar la estocada (mismo empujón de la guía 6)
    private IEnumerator Retroceso()
    {
        float haciaAtras = mirandoDerecha ? -1f : 1f;

        repelido = true;
        rb.linearVelocity = Vector2.zero;
        rb.AddForce(new Vector2(haciaAtras, 0f) * fuerzaRetroceso, ForceMode2D.Impulse);
        yield return new WaitForSeconds(tiempoRepulsion);
        repelido = false;
    }

    private void Voltear()
    {
        mirandoDerecha = !mirandoDerecha;
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
    }

    private void ActualizarAnimaciones()
    {
        anim.SetBool("caminando", direccionMovimiento != 0f);
    }

    // Llamados por Animation Events de 'ataque' y 'ataque_estocada' (guía 5)
    public void ActivarHitbox()
    {
        if (muerto) return;
        puntoAtaque.SetActive(true);
    }

    public void DesactivarHitbox()
    {
        puntoAtaque.SetActive(false);
    }

    // Lo llama el PuntoAtaque del jugador (guía 6)
    public void RecibirDanio(int danio, Vector2 origenGolpe)
    {
        if (invulnerable || muerto) return;

        vida = vida - danio;
        Repeler(origenGolpe);

        if (vida <= 0)
        {
            Morir();
        }
        else
        {
            if (!atacando)
            {
                anim.SetTrigger("danio");
            }
            StartCoroutine(Repulsion());
            StartCoroutine(Parpadear());
        }
    }

    private void Repeler(Vector2 origenGolpe)
    {
        Vector2 direccion = ((Vector2)transform.position - origenGolpe).normalized;
        direccion = new Vector2(direccion.x, impulsoVertical);

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(direccion * fuerzaRepulsion, ForceMode2D.Impulse);
    }

    private IEnumerator Repulsion()
    {
        repelido = true;
        yield return new WaitForSeconds(tiempoRepulsion);
        repelido = false;
    }

    private IEnumerator Parpadear()
    {
        invulnerable = true;
        float tiempo = 0f;

        while (tiempo < tiempoInvulnerable)
        {
            sprite.color = new Color(colorOriginal.r, colorOriginal.g, colorOriginal.b, 0.3f);
            yield return new WaitForSeconds(intervaloParpadeo);
            sprite.color = colorOriginal;
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempo = tiempo + intervaloParpadeo * 2f;
        }

        sprite.color = colorOriginal;
        invulnerable = false;
    }

    private void Morir()
    {
        muerto = true;
        invulnerable = true;
        StopAllCoroutines();
        sprite.color = colorOriginal;
        puntoAtaque.SetActive(false);
        rb.linearVelocity = Vector2.zero;
        anim.SetTrigger("morir");

        if (GameManager.instancia != null)
        {
            GameManager.instancia.puntaje = GameManager.instancia.puntaje + puntosAlMorir;
        }

        Destroy(gameObject, tiempoMuerte);
    }
}
