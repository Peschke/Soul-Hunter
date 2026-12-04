using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Jefe: igual que un enemigo (guía 6) pero con más vida,
// patrulla, persigue al jugador y lo ataca de cerca.
public class BossController : MonoBehaviour
{
    [Header("Vida")]
    public int vida = 10;

    [Header("Repulsion")]
    public float fuerzaRepulsion = 3f;
    public float impulsoVertical = 0.3f;
    public float tiempoRepulsion = 0.2f;

    [Header("Parpadeo")]
    public float tiempoInvulnerable = 0.5f;
    public float intervaloParpadeo = 0.08f;

    [Header("Puntaje")]
    public int puntosAlMorir = 1000;

    [Header("Patrulla")]
    public float velocidadPatrulla = 1.5f;
    public float tiempoIdle = 2f;
    public float tiempoCaminar = 2f;

    [Header("Persecucion")]
    public Transform jugador;
    public float velocidadPersecucion = 4f;
    public float rangoVision = 8f;
    public float rangoAtaque = 2.5f;

    [Header("Ataque")]
    public GameObject puntoAtaque;
    [Tooltip("Largo del clip 'ataque' (ventana Animation).")]
    public float duracionAtaque = 1.02f;
    [Tooltip("Si el jugador sigue al alcance del golpe, vuelve a atacar tras estos segundos.")]
    public float cadenciaAtaque = 1f;
    [Tooltip("Si el jugador está más lejos que el golpe pero a esta distancia o menos, espera.")]
    public float distanciaEspera = 5f;
    [Tooltip("Segundos que espera cuando el jugador está a 'distanciaEspera' o menos.")]
    public float tiempoEspera = 1.5f;

    [Header("Muerte")]
    [Tooltip("Largo del clip 'muerte', antes de pasar a la Victoria.")]
    public float tiempoMuerte = 1.4f;
    public string escenaVictoria = "Victoria";

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private Color colorOriginal;

    // Variables de estado (guía 7)
    private bool invulnerable = false;
    private bool repelido = false;
    private bool muerto = false;
    private bool atacando = false;
    private bool descansando = false;
    private bool caminando = false;
    private bool mirandoDerecha = true;

    // Contadores
    private float tiempoAtaque;
    private float tiempoDescansoRestante;
    private float tiempoPatrulla;

    private float direccionPatrulla = -1f;
    private float direccionMovimiento;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        colorOriginal = sprite.color;
        tiempoPatrulla = tiempoIdle;
    }

    void Update()
    {
        if (muerto) return;

        // Mientras ataca no hace nada más (igual que Atacar() de la guía 7)
        if (atacando)
        {
            direccionMovimiento = 0f;
            tiempoAtaque = tiempoAtaque - Time.deltaTime;
            if (tiempoAtaque <= 0f)
            {
                atacando = false;
                ElegirDescanso();
            }
            ActualizarAnimaciones();
            return;
        }

        // Después de atacar se queda quieto: oportunidad para el jugador
        if (descansando)
        {
            direccionMovimiento = 0f;
            tiempoDescansoRestante = tiempoDescansoRestante - Time.deltaTime;

            // Si el jugador se aleja más de 'distanciaEspera', lo persigue al instante
            if (tiempoDescansoRestante <= 0f || DistanciaAlJugador() > distanciaEspera)
            {
                descansando = false;
            }
            else
            {
                ActualizarAnimaciones();
                return;
            }
        }

        float distancia = DistanciaAlJugador();

        if (distancia <= rangoAtaque)
        {
            Atacar();
        }
        else if (distancia <= rangoVision)
        {
            Perseguir();
        }
        else
        {
            Patrullar();
        }

        // Voltear según hacia dónde se mueve
        if (direccionMovimiento > 0 && mirandoDerecha == false)
        {
            Voltear();
        }
        else if (direccionMovimiento < 0 && mirandoDerecha == true)
        {
            Voltear();
        }

        ActualizarAnimaciones();
    }

    private void FixedUpdate()
    {
        if (muerto) return;

        // Igual que Caminar del player: no pisar el empujón mientras está repelido
        if (!repelido)
        {
            rb.linearVelocity = new Vector2(direccionMovimiento, rb.linearVelocity.y);
        }
    }

    // Distancia horizontal al jugador (si no hay jugador, "muy lejos")
    private float DistanciaAlJugador()
    {
        if (jugador == null) return rangoVision + 1f;
        return Mathf.Abs(jugador.position.x - transform.position.x);
    }

    // Al terminar un golpe, la distancia decide cuánto espera:
    // al alcance -> cadenciaAtaque, hasta distanciaEspera -> tiempoEspera, más lejos -> nada
    private void ElegirDescanso()
    {
        float distancia = DistanciaAlJugador();

        if (distancia <= rangoAtaque)
        {
            descansando = true;
            tiempoDescansoRestante = cadenciaAtaque;
        }
        else if (distancia <= distanciaEspera)
        {
            descansando = true;
            tiempoDescansoRestante = tiempoEspera;
        }
        else
        {
            descansando = false;   // lo persigue de inmediato
        }
    }

    private void Patrullar()
    {
        tiempoPatrulla = tiempoPatrulla - Time.deltaTime;

        if (tiempoPatrulla <= 0f)
        {
            caminando = !caminando;

            if (caminando)
            {
                // Cada vez que vuelve a caminar, cambia de lado
                direccionPatrulla = -direccionPatrulla;
                tiempoPatrulla = tiempoCaminar;
            }
            else
            {
                tiempoPatrulla = tiempoIdle;
            }
        }

        if (caminando)
        {
            direccionMovimiento = direccionPatrulla * velocidadPatrulla;
        }
        else
        {
            direccionMovimiento = 0f;
        }
    }

    private void Perseguir()
    {
        float lado = Mathf.Sign(jugador.position.x - transform.position.x);
        direccionMovimiento = lado * velocidadPersecucion;
    }

    private void Atacar()
    {
        direccionMovimiento = 0f;

        // Mirar al jugador antes de golpear
        bool jugadorADerecha = jugador.position.x > transform.position.x;
        if (jugadorADerecha != mirandoDerecha)
        {
            Voltear();
        }

        atacando = true;
        tiempoAtaque = duracionAtaque;
        anim.SetTrigger("atacar");
    }

    private void Voltear()
    {
        mirandoDerecha = !mirandoDerecha;
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
    }

    private void ActualizarAnimaciones()
    {
        anim.SetBool("corriendo", direccionMovimiento != 0f);
    }

    // Llamados por Animation Events del clip 'ataque' (guía 5)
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
            // No interrumpe su ataque: solo muestra 'dañado' si no está golpeando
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

        StartCoroutine(Victoria());
    }

    // Espera a que termine la animación de muerte y gana la partida
    private IEnumerator Victoria()
    {
        yield return new WaitForSeconds(tiempoMuerte);
        SceneManager.LoadScene(escenaVictoria);
    }
}
