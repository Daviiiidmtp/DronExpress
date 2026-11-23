using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimiento del personaje principal a pie.
/// Modo "Como el dron" (por defecto):
///   W / S (o flechas)    avanzar / retroceder
///   A / D (o flechas)    girar
/// Modo "Relativo a la cámara":
///   W A S D              andar hacia donde mira la cámara
/// En los dos modos:
///   Shift izquierdo      correr
///   Espacio              saltar
///
/// Va en el objeto raíz del personaje, junto a un CharacterController.
/// Rellena los parámetros del Animator: Velocidad (float), EnSuelo (bool) y Saltar (trigger).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PersonajeController : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Animator del personaje. Si se deja vacío, se busca en los hijos.")]
    [SerializeField] private Animator animator;

    [Tooltip("Cámara que sigue al personaje. Si se deja vacía, se usa la Main Camera.")]
    [SerializeField] private Transform camara;

    public enum ModoControl { ComoElDron, RelativoACamara }

    [Header("Movimiento")]
    [Tooltip("ComoElDron: W/S avanza, A/D gira (la cámara se queda detrás, igual que con el dron).\n" +
             "RelativoACamara: WASD según hacia donde mira la cámara.")]
    [SerializeField] private ModoControl modoControl = ModoControl.ComoElDron;

    [Tooltip("Velocidad andando (m/s). Debe coincidir con el Threshold de Walking en el Blend Tree.")]
    [SerializeField] private float velocidadAndar = 2f;

    [Tooltip("Velocidad corriendo (m/s). Debe coincidir con el Threshold de Running en el Blend Tree.")]
    [SerializeField] private float velocidadCorrer = 6f;

    [Tooltip("Multiplica la velocidad al ir hacia atrás (1 = igual que hacia delante).")]
    [Range(0.1f, 1f)]
    [SerializeField] private float factorMarchaAtras = 1f;

    [Tooltip("Lo rápido que cambia de velocidad (m/s²).")]
    [SerializeField] private float aceleracion = 20f;

    [Tooltip("Modo ComoElDron: grados por segundo al girar con A/D.")]
    [SerializeField] private float velocidadGiroTeclas = 150f;

    [Tooltip("Modo RelativoACamara: grados por segundo al girarse hacia donde camina.")]
    [SerializeField] private float velocidadGiro = 720f;

    [Header("Salto")]
    [Tooltip("Altura del salto en metros.")]
    [SerializeField] private float alturaSalto = 1.2f;

    [Tooltip("Gravedad (negativa).")]
    [SerializeField] private float gravedad = -20f;

    [Tooltip("El clip de la animación de salto (Jump).")]
    [SerializeField] private AnimationClip clipSalto;

    [Tooltip("Frame del clip de salto en el que el personaje despega del suelo. " +
             "Míralo en la ventana Animation: es el número que sale arriba de la línea de tiempo.")]
    [Min(0)]
    [SerializeField] private int frameDespegue = 10;

    [Tooltip("Segundos mínimos entre un salto y el siguiente.")]
    [SerializeField] private float tiempoEntreSaltos = 0.3f;

    [Header("Nombres de los parámetros del Animator")]
    [SerializeField] private string paramVelocidad = "Velocidad";
    [SerializeField] private string paramEnSuelo = "EnSuelo";
    [SerializeField] private string paramSaltar = "Saltar";

    /// <summary>Si es false, el personaje no responde al teclado (por ejemplo, mientras se controla el dron).</summary>
    public bool PuedeControlarse { get; set; } = true;

    /// <summary>True si el personaje se controla como el dron (la cámara debe seguir su giro).</summary>
    public bool ControlComoElDron => modoControl == ModoControl.ComoElDron;

    private CharacterController controlador;
    private Vector3 velocidadHorizontal;
    private float velocidadVerticalActual;
    private bool saltoPedido;

    // Estado del salto.
    private bool saltando;          // desde que se pulsa hasta que vuelve a tocar el suelo
    private bool impulsoAplicado;   // ya ha despegado
    private float tiempoSinLlegarAlSalto;
    private float proximoSaltoPermitido;

    private int hashVelocidad, hashEnSuelo, hashSaltar;

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator != null)
            animator.applyRootMotion = false; // el movimiento lo hace este script

        if (clipSalto == null)
            Debug.LogWarning("PersonajeController: asigna el clip de salto en 'Clip Salto' o el personaje no despegará.", this);

        hashVelocidad = Animator.StringToHash(paramVelocidad);
        hashEnSuelo = Animator.StringToHash(paramEnSuelo);
        hashSaltar = Animator.StringToHash(paramSaltar);
    }

    private void Start()
    {
        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;
    }

    private void Update()
    {
        Vector2 entrada = Vector2.zero;
        bool correr = false;
        saltoPedido = false;

        Keyboard teclado = Keyboard.current;
        if (PuedeControlarse && teclado != null)
        {
            if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) entrada.y += 1f;
            if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) entrada.y -= 1f;
            if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) entrada.x += 1f;
            if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) entrada.x -= 1f;
            correr = teclado.leftShiftKey.isPressed;
            saltoPedido = teclado.spaceKey.wasPressedThisFrame;
        }

        Mover(Vector2.ClampMagnitude(entrada, 1f), correr);
        ActualizarAnimator();
    }

    private void Mover(Vector2 entrada, bool correr)
    {
        Vector3 direccion;

        if (modoControl == ModoControl.ComoElDron)
        {
            // A/D giran al personaje; W/S le hacen avanzar o retroceder.
            transform.Rotate(0f, entrada.x * velocidadGiroTeclas * Time.deltaTime, 0f);
            direccion = transform.forward * (entrada.y < 0f ? entrada.y * factorMarchaAtras : entrada.y);
        }
        else
        {
            // Dirección relativa a la cámara, sólo en horizontal.
            Vector3 adelante = camara != null ? camara.forward : transform.forward;
            Vector3 derecha = camara != null ? camara.right : transform.right;
            adelante.y = 0f;
            derecha.y = 0f;
            adelante.Normalize();
            derecha.Normalize();

            direccion = adelante * entrada.y + derecha * entrada.x;

            // Girarse hacia donde camina.
            if (direccion.sqrMagnitude > 0.001f)
            {
                Quaternion rotacionObjetivo = Quaternion.LookRotation(direccion, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, rotacionObjetivo, velocidadGiro * Time.deltaTime);
            }
        }

        direccion.y = 0f;
        float velocidadObjetivo = correr ? velocidadCorrer : velocidadAndar;
        Vector3 deseada = direccion * velocidadObjetivo;

        velocidadHorizontal = Vector3.MoveTowards(velocidadHorizontal, deseada, aceleracion * Time.deltaTime);

        // Gravedad y salto.
        bool enSuelo = controlador.isGrounded;
        if (enSuelo && velocidadVerticalActual < 0f)
            velocidadVerticalActual = -2f; // pequeño empuje hacia abajo para seguir pegado al suelo

        // Empezar un salto: sólo si está en el suelo y no está ya saltando.
        if (saltoPedido && enSuelo && !saltando && Time.time >= proximoSaltoPermitido)
        {
            saltando = true;
            impulsoAplicado = false;
            tiempoSinLlegarAlSalto = 0f;
            if (animator != null)
                animator.SetTrigger(hashSaltar);
        }

        // Despegar sólo cuando la animación de salto llega al frame indicado.
        if (saltando && !impulsoAplicado)
        {
            float frame = FrameActualSalto();
            if (frame >= frameDespegue)
            {
                AplicarImpulso();
            }
            else if (frame < 0f)
            {
                // El Animator todavía no ha entrado en la animación de salto.
                // Si no entra nunca (por ejemplo, transición mal puesta), se cancela el salto para no quedarse bloqueado.
                tiempoSinLlegarAlSalto += Time.deltaTime;
                if (tiempoSinLlegarAlSalto > 1f)
                {
                    saltando = false;
                    if (animator != null)
                        animator.ResetTrigger(hashSaltar);
                }
            }
        }
        // Aterrizar.
        else if (saltando && impulsoAplicado && enSuelo && velocidadVerticalActual <= 0f)
        {
            saltando = false;
            proximoSaltoPermitido = Time.time + tiempoEntreSaltos;
            if (animator != null)
                animator.ResetTrigger(hashSaltar); // por si se pulsó Espacio varias veces
        }

        velocidadVerticalActual += gravedad * Time.deltaTime;

        Vector3 movimiento = velocidadHorizontal + Vector3.up * velocidadVerticalActual;
        controlador.Move(movimiento * Time.deltaTime);
    }

    /// <summary>
    /// Frame por el que va la animación de salto, o -1 si el Animator no la está reproduciendo.
    /// </summary>
    private float FrameActualSalto()
    {
        if (animator == null || clipSalto == null)
            return -1f;

        // Durante la transición hacia el salto, la animación de salto es el estado "siguiente".
        bool enTransicion = animator.IsInTransition(0);
        AnimatorStateInfo estado = enTransicion ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        AnimatorClipInfo[] clips = enTransicion ? animator.GetNextAnimatorClipInfo(0) : animator.GetCurrentAnimatorClipInfo(0);

        foreach (AnimatorClipInfo info in clips)
        {
            if (info.clip == clipSalto)
                return estado.normalizedTime * clipSalto.length * clipSalto.frameRate;
        }
        return -1f;
    }

    private void AplicarImpulso()
    {
        velocidadVerticalActual = Mathf.Sqrt(alturaSalto * -2f * gravedad);
        impulsoAplicado = true;
    }

    private void ActualizarAnimator()
    {
        if (animator == null)
            return;

        // Velocidad con signo: positiva hacia delante, negativa hacia atrás.
        // En el Blend Tree: Running atrás -6, Walking atrás -2, Idle 0, Walking 2, Running 6.
        float velocidadConSigno = Vector3.Dot(velocidadHorizontal, transform.forward);
        animator.SetFloat(hashVelocidad, velocidadConSigno, 0.1f, Time.deltaTime);
        // Mientras dura el salto (también antes de despegar) cuenta como "en el aire",
        // así el Animator no sale de la animación de salto antes de tiempo.
        animator.SetBool(hashEnSuelo, controlador.isGrounded && !saltando);
    }
}
