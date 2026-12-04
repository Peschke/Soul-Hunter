using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;

    [Header("Dual Colliders")]
    [Tooltip("CapsuleCollider2D superior (el que usas para estar de pie).")]
    public CapsuleCollider2D colliderDePie;
    [Tooltip("CapsuleCollider2D inferior (el que usas para agacharte).")]
    public CapsuleCollider2D colliderAgachado;

    [Header("Movimiento")]
    public float velocidadMovimiento = 5f;
    public float direccionMovimiento;
    public bool mirandoDerecha = true;

    [Header("Gravedad")]
    public float gravedadNormal = 3f;

    [Header("Salto")]
    public float velocidadSalto = 12f;
    public bool puedoSaltar;
    public LayerMask suelo;
    public float rangoColision;
    public Transform controlSuelo;

    [Header("Salto de pared")]
    [Tooltip("Tiempo en que el input horizontal no puede anular el impulso del salto de pared.")]
    public float tiempoBloqueoSaltoPared = 0.2f;
    private float bloqueoHorizontal;

    [Header("Detección de Paredes (Wall Slide / Climb)")]
    public Transform controlPared;
    public float rangoPared = 0.2f;
    public LayerMask capaPared;
    public bool estaEnPared;
    public bool estaDeslizandoPared;
    public float velocidadDeslizamientoPared = 2f;

    [Header("Wall Hang & Ledge Climb (Sostenerse y Subir)")]
    public Transform controlBorde;
    public float rangoBorde = 0.15f;
    public LayerMask capaBorde;
    private bool estaColgadoBorde;
    private bool estaSubiendoBorde = false; // Estado mientras realiza la animación/movimiento de subida
    [Header("Puntos de destino al subir la repisa")]
    public Vector2 offsetSubida1 = new Vector2(0.2f, 0.5f); // Hacia dónde se mueve al trepar

    [Header("Slide (deslizarse por el suelo)")]
    public float velocidadSlide = 9f;
    public float duracionSlide = 0.5f;
    public float cooldownSlide = 0.6f;
    private bool estaDeslizandoSuelo = false;
    private float tiempoUltimoSlide = -999f;
    private bool agacharPresionadoAntes = false;

    [Header("Dash")]
    public float velocidadDash = 15f;
    public float duracionDash = 0.2f;
    public float cooldownDash = 1f;
    private bool estaHaciendoDash = false;
    private float tiempoUltimoDash = -999f;

    // Inputs (Input System)
    private InputAction movimientoAction;
    private InputAction saltarAction;
    private InputAction dashAction;
    private InputAction ataqueAction;
    private InputAction crouchAction;
    private bool quiereSaltar;
    private bool estaAgachado;

    //variable ataque
    public GameObject puntoAtaque;
    [Tooltip("Si el ataque dura más que esto (por ejemplo, porque se perdió el evento finAtaque), se termina solo.")]
    public float duracionMaximaAtaque = 0.4f;
    private float tiempoInicioAtaque;
    private int pasoCombo = 0;        // 0: sin combo, 1: ataque 1, 2: ataque 2
    private bool quiereCombo = false; // se presionó atacar durante el ataque 1

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        movimientoAction = InputSystem.actions.FindAction("Move");
        saltarAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Dash");
        ataqueAction = InputSystem.actions.FindAction("Attack");
        crouchAction = InputSystem.actions.FindAction("Crouch");

        // El hitbox de ataque solo debe estar activo durante el golpe
        if (puntoAtaque != null) puntoAtaque.SetActive(false);

        // Por si la escena se recargó en medio de un deslizamiento
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
    }

    void Update()
    {
        if (estaSubiendoBorde || estaHaciendoDash || estaDeslizandoSuelo) return; // Bloquear inputs mientras sube la repisa, hace roll o slide

        EnSuelo();
        DetectarParedes();
        Atacar();

        // Captura de Inputs
        Vector2 inputMove = movimientoAction != null ? movimientoAction.ReadValue<Vector2>() : Vector2.zero;
        direccionMovimiento = inputMove.x;

        // Agacharse
        bool quiereAgacharse = (crouchAction != null && crouchAction.IsPressed()) || (inputMove.y < -0.5f && puedoSaltar);
        // Si ya estaba agachado y hay techo encima, no puede pararse
        estaAgachado = quiereAgacharse || (estaAgachado && HayTechoEncima());

        // Slide: agacharse justo en este frame mientras corre por el suelo
        bool agacharRecien = quiereAgacharse && !agacharPresionadoAntes;
        agacharPresionadoAntes = quiereAgacharse;
        if (agacharRecien && puedoSaltar && Mathf.Abs(direccionMovimiento) > 0.5f && !estaColgadoBorde
            && Time.time >= tiempoUltimoSlide + cooldownSlide && (anim == null || !anim.GetBool("attack")))
        {
            StartCoroutine(SlideRoutine());
            return;
        }

        // Control de los Dual Colliders
        if (colliderDePie != null && colliderAgachado != null)
        {
            colliderDePie.enabled = !estaAgachado;
            colliderAgachado.enabled = estaAgachado;
        }

        // Dash
        if (dashAction != null && dashAction.WasPressedThisFrame()
            && Time.time >= tiempoUltimoDash + cooldownDash && !estaColgadoBorde && puedoSaltar) // solo en el suelo
        {
            StartCoroutine(DashRoutine());
            return;
        }

        // Detección de Borde (Wall Hang)
        bool hayParedEnFrente = estaEnPared;
        bool hayBordeArriba = controlBorde != null && Physics2D.OverlapCircle(controlBorde.position, rangoBorde, capaBorde);

        if (hayParedEnFrente && !puedoSaltar && !hayBordeArriba)
        {
            estaColgadoBorde = true;
            estaDeslizandoPared = false;

            // Si está colgado y presiona ARRIBA, inicia la acción de trepar (Ledge Climb)
            if (inputMove.y > 0.5f)
            {
                StartCoroutine(SubirBordeRoutine());
            }
        }
        else
        {
            estaColgadoBorde = false;
            estaDeslizandoPared = (hayParedEnFrente && !puedoSaltar && rb.linearVelocity.y < 0);
        }

        // Si el ataque fue interrumpido por la pared, se limpia para que no quede trabado
        if ((estaColgadoBorde || estaDeslizandoPared) && anim != null && anim.GetBool("attack"))
        {
            finAtaque();
        }

        // Salto
        // (no se puede saltar agachado bajo un techo bajo)
        if (puedoSaltar && !(estaAgachado && HayTechoEncima()) && saltarAction != null && saltarAction.WasPerformedThisFrame())
        {
            quiereSaltar = true;
        }
        else if (estaColgadoBorde && saltarAction != null && saltarAction.WasPerformedThisFrame())
        {
            // Solo permitimos saltar si está colgado de la esquina (Wall Hang),
            // eliminando el salto directo desde el deslizamiento (Wall Slide) para evitar trampa.
            SaltarDesdePared();
        }

        ActualizarAnimaciones();
    }

    private void FixedUpdate()
    {
        if (estaHaciendoDash || estaSubiendoBorde || estaDeslizandoSuelo) return;

        MoverYSaltoFisicas();
    }

    private void MoverYSaltoFisicas()
    {
        float velocidadActual = estaAgachado ? velocidadMovimiento * 0.5f : velocidadMovimiento;

        if (bloqueoHorizontal > 0f)
        {
            // Durante el salto de pared se respeta el impulso horizontal
            bloqueoHorizontal -= Time.fixedDeltaTime;
        }
        else
        {
            rb.linearVelocity = new Vector2(direccionMovimiento * velocidadActual, rb.linearVelocity.y);

            if (direccionMovimiento > 0 && !mirandoDerecha)
            {
                Voltear();
            }
            else if (direccionMovimiento < 0 && mirandoDerecha)
            {
                Voltear();
            }
        }

        if (quiereSaltar)
        {
            rb.AddForce(new Vector2(0f, velocidadSalto), ForceMode2D.Impulse);
            quiereSaltar = false;
        }

        // Físicas de Wall Hang o Deslizamiento
        if (estaColgadoBorde)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
        }
        else
        {
            rb.gravityScale = gravedadNormal;

            if (estaDeslizandoPared && rb.linearVelocity.y < 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -velocidadDeslizamientoPared);
            }
        }
    }

    // Corrutina que ejecuta el movimiento limpio para subir la repisa
    private IEnumerator SubirBordeRoutine()
    {
        estaSubiendoBorde = true;
        estaColgadoBorde = false;
        finAtaque();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        ActualizarAnimaciones();

        // Desactivamos temporalmente los colisionadores para evitar que choquen contra la esquina al teletransportarse/moverse
        if (colliderDePie) colliderDePie.enabled = false;
        if (colliderAgachado) colliderAgachado.enabled = false;

        // Calculamos la dirección según a dónde mira el personaje
        float dirX = mirandoDerecha ? 1f : -1f;
        Vector2 puntoInicial = transform.position;

        // Posición final arriba en la plataforma
        Vector2 puntoFinal = new Vector2(controlBorde.position.x + (offsetSubida1.x * dirX), controlBorde.position.y + offsetSubida1.y);

        // Movimiento suave hacia arriba y adentro de la plataforma (durante 0.2 segundos)
        float tiempo = 0f;
        float duracionSubida = 0.2f;

        while (tiempo < duracionSubida)
        {
            transform.position = Vector2.Lerp(puntoInicial, puntoFinal, tiempo / duracionSubida);
            tiempo += Time.deltaTime;
            yield return null;
        }

        transform.position = puntoFinal;

        // Restauramos colisionadores y gravedad
        rb.linearVelocity = Vector2.zero;
        estaAgachado = false;
        if (colliderDePie) colliderDePie.enabled = true;
        if (colliderAgachado) colliderAgachado.enabled = false;
        rb.gravityScale = gravedadNormal;
        estaSubiendoBorde = false;
    }

    // ¿Se mantiene agachado? (botón de agacharse, flecha abajo o techo bajo encima)
    private bool SigueAgachado()
    {
        Vector2 inputMove = movimientoAction != null ? movimientoAction.ReadValue<Vector2>() : Vector2.zero;
        bool aprieta = (crouchAction != null && crouchAction.IsPressed()) || inputMove.y < -0.5f;
        return aprieta || HayTechoEncima();
    }

    // Corrutina del slide: se desliza por el suelo con el collider bajo, frenando de a poco
    private IEnumerator SlideRoutine()
    {
        estaDeslizandoSuelo = true;
        tiempoUltimoSlide = Time.time;
        finAtaque();

        // Collider bajo durante todo el slide (permite pasar por huecos)
        estaAgachado = true;
        if (colliderDePie) colliderDePie.enabled = false;
        if (colliderAgachado) colliderAgachado.enabled = true;

        float dir = mirandoDerecha ? 1f : -1f;
        if (anim != null) anim.SetTrigger("slide");

        // Mientras se desliza atraviesa a los enemigos (igual que el roll)
        int capaEnemigo = LayerMask.NameToLayer("Enemy");
        Physics2D.IgnoreLayerCollision(gameObject.layer, capaEnemigo, true);

        float tiempo = 0f;
        while (tiempo < duracionSlide)
        {
            float frenado = 1f - 0.5f * (tiempo / duracionSlide); // termina a la mitad de la velocidad
            rb.linearVelocity = new Vector2(dir * velocidadSlide * frenado, rb.linearVelocity.y);

            // Si sigue apretando agacharse (o hay techo), al terminar pasa directo a agachado,
            // sin pararse ni repetir la animación de agacharse
            if (anim != null) anim.SetBool("isCrouched", SigueAgachado());

            tiempo += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        Physics2D.IgnoreLayerCollision(gameObject.layer, capaEnemigo, false);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        estaDeslizandoSuelo = false;
        // estaAgachado queda en true: en el siguiente frame se para solo si no hay techo encima
    }

    // Corrutina del dash: impulso horizontal sin gravedad durante duracionDash
    private IEnumerator DashRoutine()
    {
        estaHaciendoDash = true;
        tiempoUltimoDash = Time.time;
        finAtaque();
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2((mirandoDerecha ? 1f : -1f) * velocidadDash, 0f);
        if (anim != null) anim.SetTrigger("dash");

        // Mientras se desliza atraviesa a los enemigos (y al boss)
        int capaEnemigo = LayerMask.NameToLayer("Enemy");
        Physics2D.IgnoreLayerCollision(gameObject.layer, capaEnemigo, true);

        yield return new WaitForSeconds(duracionDash);

        Physics2D.IgnoreLayerCollision(gameObject.layer, capaEnemigo, false);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        rb.gravityScale = gravedadNormal;
        estaHaciendoDash = false;
    }

    private void SaltarDesdePared()
    {
        estaColgadoBorde = false;
        float direccionSaltoX = mirandoDerecha ? -1f : 1f;
        rb.gravityScale = gravedadNormal;
        rb.linearVelocity = new Vector2(direccionSaltoX * velocidadMovimiento, velocidadSalto);
        Voltear();
        quiereSaltar = false;
        bloqueoHorizontal = tiempoBloqueoSaltoPared;
    }


    private void Voltear()
    {
        mirandoDerecha = !mirandoDerecha;
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);

        // Animación de giro: solo en el suelo, de pie y sin estar atacando ni haciendo roll
        if (anim != null && puedoSaltar && !estaAgachado && !estaHaciendoDash && !anim.GetBool("attack"))
        {
            anim.SetTrigger("turn");
        }
    }

    // Revisa si el collider de pie chocaría con el techo al pararse
    private bool HayTechoEncima()
    {
        if (colliderDePie == null) return false;

        Vector2 escala = new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        Vector2 tamano = Vector2.Scale(colliderDePie.size, escala);
        Vector2 offset = Vector2.Scale(colliderDePie.offset, escala);

        // Un poco más angosto y despegado del suelo, para que no detecte el piso ni las paredes de al lado
        Vector2 tamanoRevision = new Vector2(tamano.x * 0.8f, tamano.y * 0.9f);
        Vector2 centro = (Vector2)transform.position + offset + Vector2.up * (tamano.y * 0.05f);

        return Physics2D.OverlapCapsule(centro, tamanoRevision, colliderDePie.direction, 0f, suelo);
    }

    private void EnSuelo()
    {
        if (controlSuelo == null)
        {
            puedoSaltar = false;
            return;
        }
        puedoSaltar = Physics2D.OverlapCircle(controlSuelo.position, rangoColision, suelo);
    }

    private void DetectarParedes()
    {
        if (controlPared == null)
        {
            estaEnPared = false;
            return;
        }
        estaEnPared = Physics2D.OverlapCircle(controlPared.position, rangoPared, capaPared);
    }

    // Ataques:
    //  - De pie o en el aire: ataque 1. Si se vuelve a presionar mientras dura, encadena el ataque 2 (combo).
    //  - Agachado: ataque agachado (sin combo).
    private void Atacar()
    {
        if (ataqueAction == null || anim == null) return;

        bool atacando = anim.GetBool("attack");

        // Seguro: si el ataque quedó trabado (no llegó el evento FinGolpe), se libera
        if (atacando && Time.time - tiempoInicioAtaque > duracionMaximaAtaque)
        {
            finAtaque();
            atacando = false;
        }

        if (!ataqueAction.WasPressedThisFrame()) return;

        if (atacando)
        {
            // Durante el ataque 1, un segundo botonazo deja el combo "en cola"
            if (pasoCombo == 1) quiereCombo = true;
            return;
        }

        // Solo se puede volver a atacar cuando el Animator ya salió de los estados de ataque.
        // Si no, al spamear el botón el bool vuelve a true antes de salir y el estado queda congelado.
        AnimatorStateInfo estado = anim.GetCurrentAnimatorStateInfo(0);
        bool enEstadoAtaque = estado.IsTag("Ataque")
            || (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).IsTag("Ataque"));
        if (enEstadoAtaque) return;

        anim.SetBool("attack", true);
        pasoCombo = estaAgachado ? 0 : 1;   // agachado no tiene combo
        quiereCombo = false;
        tiempoInicioAtaque = Time.time;
    }

    // Llamado por evento de animación: activa el hitbox en el frame del golpe
    public void Hitbox()
    {
        if (puntoAtaque != null) puntoAtaque.SetActive(true);
    }

    // Llamado por evento de animación al final de cada ataque (ataque1, ataque2, ataqueAgachado)
    public void FinGolpe()
    {
        if (pasoCombo == 1 && quiereCombo)
        {
            // Encadena el ataque 2: se apaga el hitbox para que el segundo golpe vuelva a pegar
            quiereCombo = false;
            pasoCombo = 2;
            if (puntoAtaque != null) puntoAtaque.SetActive(false);
            if (anim != null) anim.SetTrigger("combo");
            tiempoInicioAtaque = Time.time;
            return;
        }

        finAtaque();
    }

    // Termina (o interrumpe) cualquier ataque
    public void finAtaque()
    {
        if (anim != null)
        {
            anim.SetBool("attack", false);
            anim.ResetTrigger("combo");
        }
        if (puntoAtaque != null) puntoAtaque.SetActive(false);
        pasoCombo = 0;
        quiereCombo = false;
    }

    private void ActualizarAnimaciones()
    {
        if (anim == null) return;

        // Si ya no está en el suelo (o se agachó), se descarta un giro pendiente
        if (!puedoSaltar || estaAgachado) anim.ResetTrigger("turn");

        anim.SetFloat("speed", Mathf.Abs(direccionMovimiento));
        anim.SetBool("jumping", !puedoSaltar);
        anim.SetFloat("verticalVelocity", rb.linearVelocity.y);
        anim.SetBool("isCrouched", estaAgachado);
        anim.SetBool("iswallsliding", estaDeslizandoPared);
        anim.SetBool("iswallhang", estaColgadoBorde);
        anim.SetBool("iswallclimbing", estaSubiendoBorde); // Envía true si está escalando o subiendo la repisa
    }

    private void OnDrawGizmosSelected()
    {
        if (controlSuelo != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(controlSuelo.position, rangoColision);
        }
        if (controlPared != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(controlPared.position, rangoPared);
        }
        if (controlBorde != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(controlBorde.position, rangoBorde);
        }
    }
}
