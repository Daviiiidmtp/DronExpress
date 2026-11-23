using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimiento del dron con teclado.
///   W / S  (o flechas arriba/abajo)    avanzar / retroceder
///   A / D  (o flechas izquierda/dcha)  girar
///   Espacio                            subir
///   Shift izquierdo / Ctrl izquierdo   bajar
///
/// Va en el objeto raíz del dron, junto a un Rigidbody y un Collider.
/// El dron flota (sin gravedad) y choca contra los edificios gracias a la física.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Header("Velocidad")]
    [Tooltip("Velocidad horizontal máxima en m/s con la mejora de velocidad a nivel 1.")]
    [SerializeField] private float velocidadBase = 12f;

    [Tooltip("Velocidad vertical máxima (subir/bajar) en m/s.")]
    [SerializeField] private float velocidadVertical = 6f;

    [Tooltip("Multiplicador de las mejoras del taller: 1 = normal, 1.25 = +25 %, 1.5 = +50 %.")]
    [SerializeField] private float multiplicadorVelocidad = 1f;

    [Tooltip("Lo rápido que el dron alcanza la velocidad deseada (m/s²).")]
    [SerializeField] private float aceleracion = 20f;

    [Tooltip("Lo rápido que el dron frena al soltar las teclas (m/s²).")]
    [SerializeField] private float frenado = 25f;

    [Header("Giro")]
    [Tooltip("Grados por segundo al girar con A/D.")]
    [SerializeField] private float velocidadGiro = 90f;

    [Header("Altura")]
    [Tooltip("Altura máxima (Y del mundo) a la que puede subir el dron.")]
    [SerializeField] private float alturaMaxima = 300f;

    [Header("Inclinación visual (opcional)")]
    [Tooltip("Hijo con el modelo del dron. Si se asigna, se inclina al moverse. Déjalo vacío para no inclinar.")]
    [SerializeField] private Transform modelo;

    [Tooltip("Grados máximos de inclinación hacia delante/atrás.")]
    [SerializeField] private float inclinacionAvance = 15f;

    [Tooltip("Grados máximos de inclinación lateral al girar.")]
    [SerializeField] private float inclinacionGiro = 10f;

    [Tooltip("Suavizado de la inclinación.")]
    [SerializeField] private float suavizadoInclinacion = 5f;

    /// <summary>Si es false, el dron no responde al teclado (por ejemplo, batería agotada o menú abierto).</summary>
    public bool PuedeControlarse { get; set; } = true;

    /// <summary>Multiplicador de velocidad de las mejoras. El taller lo cambia con SetMultiplicadorVelocidad.</summary>
    public float MultiplicadorVelocidad => multiplicadorVelocidad;

    /// <summary>Hijo con el modelo que se inclina al volar (puede ser null).</summary>
    public Transform Modelo => modelo;

    /// <summary>Velocidad horizontal máxima actual (base × multiplicador).</summary>
    public float VelocidadMaxima => velocidadBase * multiplicadorVelocidad;

    /// <summary>Se lanza cuando el dron choca con algo (útil para sonido o para restar batería).</summary>
    public event Action<Collision> AlChocar;

    private Rigidbody rb;
    private Quaternion rotacionInicialModelo;

    // Entrada leída en Update y aplicada en FixedUpdate.
    private float entradaAvance;
    private float entradaGiro;
    private float entradaVertical;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // La física no debe hacer volcar al dron: la rotación la controla este script.
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        if (modelo != null)
            rotacionInicialModelo = modelo.localRotation;
    }

    /// <summary>Lo llama el taller: 1f, 1.25f o 1.5f.</summary>
    public void SetMultiplicadorVelocidad(float multiplicador)
    {
        multiplicadorVelocidad = Mathf.Max(0f, multiplicador);
    }

    /// <summary>Para el dron en seco (por ejemplo, al empezar o terminar una ronda).</summary>
    public void Detener()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        entradaAvance = entradaGiro = entradaVertical = 0f;
    }

    private void Update()
    {
        LeerEntrada();
        InclinarModelo();
    }

    private void FixedUpdate()
    {
        Girar();
        Mover();
    }

    private void LeerEntrada()
    {
        entradaAvance = entradaGiro = entradaVertical = 0f;

        Keyboard teclado = Keyboard.current;
        if (!PuedeControlarse || teclado == null)
            return;

        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) entradaAvance += 1f;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) entradaAvance -= 1f;

        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) entradaGiro += 1f;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) entradaGiro -= 1f;

        if (teclado.spaceKey.isPressed) entradaVertical += 1f;
        if (teclado.leftShiftKey.isPressed || teclado.leftCtrlKey.isPressed) entradaVertical -= 1f;
    }

    private void Girar()
    {
        if (Mathf.Approximately(entradaGiro, 0f))
            return;

        Quaternion giro = Quaternion.Euler(0f, entradaGiro * velocidadGiro * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * giro);
    }

    private void Mover()
    {
        // Dirección "adelante" sólo en horizontal, aunque el modelo esté inclinado.
        Vector3 adelante = transform.forward;
        adelante.y = 0f;
        adelante.Normalize();

        Vector3 velocidadDeseada = adelante * (entradaAvance * VelocidadMaxima)
                                 + Vector3.up * (entradaVertical * velocidadVertical);

        // No pasar de la altura máxima.
        if (rb.position.y >= alturaMaxima && velocidadDeseada.y > 0f)
            velocidadDeseada.y = 0f;

        bool hayEntrada = !Mathf.Approximately(entradaAvance, 0f) || !Mathf.Approximately(entradaVertical, 0f);
        float cambioMaximo = (hayEntrada ? aceleracion : frenado) * Time.fixedDeltaTime;

        rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, velocidadDeseada, cambioMaximo);
    }

    private void InclinarModelo()
    {
        if (modelo == null)
            return;

        // Inclinación según la velocidad real, así al chocar se endereza solo.
        Vector3 velocidadLocal = transform.InverseTransformDirection(rb.linearVelocity);
        float avance = VelocidadMaxima > 0f ? Mathf.Clamp(velocidadLocal.z / VelocidadMaxima, -1f, 1f) : 0f;

        Quaternion inclinacion = Quaternion.Euler(avance * inclinacionAvance, 0f, -entradaGiro * inclinacionGiro);
        Quaternion objetivo = inclinacion * rotacionInicialModelo;

        modelo.localRotation = Quaternion.Slerp(modelo.localRotation, objetivo, suavizadoInclinacion * Time.deltaTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        AlChocar?.Invoke(collision);
    }
}
