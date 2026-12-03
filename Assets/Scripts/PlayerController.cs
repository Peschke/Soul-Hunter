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

    [Header("Salto")]
    public float velocidadSalto = 12f;
    public bool puedoSaltar;
    public LayerMask suelo;
    public float rangoColision;
    public Transform controlSuelo;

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

    [Header("Dash")]
    public float velocidadDash = 15f;
    public float duracionDash = 0.2f;
    public float cooldownDash = 1f;
    private bool estaHaciendoDash = false;
    private float tiempoRestanteDash;
    private float tiempoUltimoDash;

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

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        movimientoAction = InputSystem.actions.FindAction("Move");
        saltarAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Dash");
        ataqueAction = InputSystem.actions.FindAction("Attack");
        crouchAction = InputSystem.actions.FindAction("Crouch");
    }

    void Update()
    {
        if (estaSubiendoBorde || estaHaciendoDash) return; // Bloquear inputs mientras sube la repisa o hace dash

        EnSuelo();
        DetectarParedes();
        Atacar();

        // Captura de Inputs
        Vector2 inputMove = movimientoAction != null ? movimientoAction.ReadValue<Vector2>() : Vector2.zero;
        direccionMovimiento = inputMove.x;

        // Agacharse
        estaAgachado = (crouchAction != null && crouchAction.IsPressed()) || (inputMove.y < -0.5f && puedoSaltar);

        // Control de los Dual Colliders
        if (colliderDePie != null && colliderAgachado != null)
        {
            colliderDePie.enabled = !estaAgachado;
            colliderAgachado.enabled = estaAgachado;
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

        // Salto
        if (puedoSaltar && saltarAction != null && saltarAction.WasPerformedThisFrame())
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
        if (estaHaciendoDash || estaSubiendoBorde) return;

        MoverYSaltoFisicas();
    }

    private void MoverYSaltoFisicas()
    {
        float velocidadActual = estaAgachado ? velocidadMovimiento * 0.5f : velocidadMovimiento;

        rb.linearVelocity = new Vector2(direccionMovimiento * velocidadActual, rb.linearVelocity.y);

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
            rb.gravityScale = 3f;

            if (estaDeslizandoPared && rb.linearVelocity.y < 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -velocidadDeslizamientoPared);
            }
        }

        if (direccionMovimiento > 0 && !mirandoDerecha)
        {
            Voltear();
        }
        else if (direccionMovimiento < 0 && mirandoDerecha)
        {
            Voltear();
        }
    }

    // Corrutina que ejecuta el movimiento limpio para subir la repisa
    private IEnumerator SubirBordeRoutine()
    {
        estaSubiendoBorde = true;
        estaColgadoBorde = false;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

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
        rb.gravityScale = 3f;
        estaSubiendoBorde = false;
    }

    private void SaltarDesdePared()
    {
        estaColgadoBorde = false;
        float direccionSaltoX = mirandoDerecha ? -1f : 1f;
        rb.linearVelocity = new Vector2(direccionSaltoX * velocidadMovimiento, velocidadSalto);
        Voltear();
        quiereSaltar = false;
    }


    private void Voltear()
    {
        mirandoDerecha = !mirandoDerecha;
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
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

    private void Atacar()
    {
        if (ataqueAction.WasPressedThisFrame())
        {
            anim.SetBool("attack", true);
        }
    }

    public void Hitbox()
    {
        puntoAtaque.SetActive(true);
    }

    public void finAtaque()
    {
        anim.SetBool("attack", false);
        puntoAtaque.SetActive(false);
    }

    private void ActualizarAnimaciones()
    {
        if (anim == null) return;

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