using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cámara en tercera persona que sigue al dron desde detrás y un poco por encima.
/// Va en la Main Camera (no dentro del prefab del dron).
///
/// - Con el ratón se puede girar la cámara alrededor del dron.
/// - Si dejas el ratón quieto un momento y el dron se mueve, la cámara vuelve sola detrás del dron.
/// - Si hay un edificio entre el dron y la cámara, la cámara se acerca para no atravesarlo.
/// </summary>
public class DroneCamera : MonoBehaviour
{
    [Header("Objetivo")]
    [Tooltip("El objeto raíz del dron (el que tiene DroneController y Rigidbody).")]
    [SerializeField] private Transform objetivo;

    [Header("Posición")]
    [Tooltip("Distancia detrás del dron.")]
    [SerializeField] private float distancia = 8f;

    [Tooltip("Altura sobre el dron.")]
    [SerializeField] private float altura = 3f;

    [Tooltip("Punto al que mira la cámara, medido sobre el dron.")]
    [SerializeField] private float alturaMirada = 1f;

    [Header("Suavizado")]
    [Tooltip("Tiempo aproximado (s) que tarda la cámara en alcanzar su posición. Más bajo = más pegada.")]
    [SerializeField] private float suavizadoPosicion = 0.15f;

    [Tooltip("Velocidad con la que la cámara gira para quedarse detrás del dron.")]
    [SerializeField] private float suavizadoGiro = 5f;

    [Header("Ratón")]
    [Tooltip("Sensibilidad del ratón (grados por píxel).")]
    [SerializeField] private float sensibilidadRaton = 0.15f;

    [Tooltip("Si está marcado, sólo gira la cámara mientras se mantiene pulsado el botón derecho.")]
    [SerializeField] private bool requiereClicDerecho = false;

    [Tooltip("Invierte el movimiento vertical del ratón.")]
    [SerializeField] private bool invertirY = false;

    [Tooltip("Ángulo mínimo y máximo (grados) que se puede subir/bajar la cámara con el ratón.")]
    [SerializeField] private Vector2 limitesVertical = new Vector2(-25f, 60f);

    [Tooltip("Oculta y bloquea el cursor al jugar. Escape lo libera; clic en la ventana lo vuelve a bloquear.")]
    [SerializeField] private bool bloquearCursor = true;

    [Header("Vuelta a su sitio")]
    [Tooltip("Velocidad (m/s) a partir de la cual se considera que el dron se está moviendo.")]
    [SerializeField] private float velocidadParaVolver = 0.5f;

    [Tooltip("Segundos sin tocar el ratón antes de que la cámara empiece a volver (como en GTA).")]
    [SerializeField] private float esperaAntesDeVolver = 1.5f;

    [Tooltip("Rapidez con la que la cámara vuelve detrás del dron cuando éste se mueve.")]
    [SerializeField] private float rapidezVuelta = 3f;

    [Header("Colisión con edificios")]
    [Tooltip("Capas contra las que choca la cámara. Quita la capa del dron.")]
    [SerializeField] private LayerMask capasObstaculo = ~0;

    [Tooltip("Radio de la esfera que se usa para detectar obstáculos.")]
    [SerializeField] private float radioColision = 0.3f;

    [Tooltip("Distancia mínima al dron aunque haya un obstáculo.")]
    [SerializeField] private float distanciaMinima = 1.5f;

    /// <summary>Si es false, el ratón no mueve la cámara (por ejemplo, con un menú abierto).</summary>
    public bool RatonActivo { get; set; } = true;

    private Rigidbody rbObjetivo;
    private Vector3 velocidadSuavizado;
    private float anguloActual;

    // Desplazamiento que añade el ratón sobre la posición normal (detrás del dron).
    private float orbitaHorizontal;
    private float orbitaVertical;

    // Tiempo desde la última vez que se movió el ratón.
    private float tiempoSinRaton = float.MaxValue;

    /// <summary>Cambia el dron a seguir (por ejemplo, al cambiar de modelo en el taller).</summary>
    public void SetObjetivo(Transform nuevoObjetivo)
    {
        objetivo = nuevoObjetivo;
        ColocarAlInstante();
    }

    private void Start()
    {
        ColocarAlInstante();
        if (bloquearCursor)
            BloquearCursor(true);
    }

    /// <summary>Pone la cámara detrás del dron sin suavizado (inicio de ronda, teletransporte...).</summary>
    public void ColocarAlInstante()
    {
        if (objetivo == null)
            return;

        rbObjetivo = objetivo.GetComponent<Rigidbody>();
        orbitaHorizontal = orbitaVertical = 0f;
        tiempoSinRaton = float.MaxValue;
        anguloActual = objetivo.eulerAngles.y;
        transform.position = CalcularPosicion();
        velocidadSuavizado = Vector3.zero;
        transform.LookAt(PuntoMirada());
    }

    /// <summary>Bloquea u oculta el cursor. La interfaz puede llamarlo con false al abrir un menú.</summary>
    public void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    private void LateUpdate()
    {
        if (objetivo == null)
            return;

        GestionarCursor();
        bool ratonMovido = LeerRaton();

        tiempoSinRaton = ratonMovido ? 0f : tiempoSinRaton + Time.deltaTime;
        bool volver = tiempoSinRaton >= esperaAntesDeVolver && DronSeMueve();

        if (volver)
        {
            // Volver poco a poco a la posición normal detrás del dron.
            float t = rapidezVuelta * Time.deltaTime;
            orbitaHorizontal = Mathf.LerpAngle(orbitaHorizontal, 0f, t);
            orbitaVertical = Mathf.Lerp(orbitaVertical, 0f, t);
        }

        // Girar poco a poco hasta quedar detrás del dron.
        float anguloAnterior = anguloActual;
        anguloActual = Mathf.LerpAngle(anguloActual, objetivo.eulerAngles.y, suavizadoGiro * Time.deltaTime);

        // Mientras el jugador está mirando con el ratón, la vista se queda quieta en el mundo
        // aunque el dron gire (como la cámara libre de GTA).
        if (!volver && !Mathf.Approximately(orbitaHorizontal, 0f))
            orbitaHorizontal -= Mathf.DeltaAngle(anguloAnterior, anguloActual);

        Vector3 deseada = CalcularPosicion();
        transform.position = Vector3.SmoothDamp(transform.position, deseada, ref velocidadSuavizado, suavizadoPosicion);

        // Si al suavizar la cámara ha quedado dentro de un edificio, la recolocamos.
        transform.position = EvitarObstaculos(transform.position);

        transform.LookAt(PuntoMirada());
    }

    private void GestionarCursor()
    {
        if (!bloquearCursor)
            return;

        Keyboard teclado = Keyboard.current;
        Mouse raton = Mouse.current;

        if (teclado != null && teclado.escapeKey.wasPressedThisFrame)
            BloquearCursor(false);
        else if (RatonActivo && raton != null && raton.leftButton.wasPressedThisFrame
                 && Cursor.lockState != CursorLockMode.Locked)
            BloquearCursor(true);
    }

    /// <summary>Aplica el movimiento del ratón. Devuelve true si el ratón ha movido la cámara este frame.</summary>
    private bool LeerRaton()
    {
        Mouse raton = Mouse.current;
        if (!RatonActivo || raton == null)
            return false;

        if (requiereClicDerecho && !raton.rightButton.isPressed)
            return false;

        // Con el cursor bloqueado sólo giramos si está bloqueado de verdad (evita girar al usar menús).
        if (bloquearCursor && !requiereClicDerecho && Cursor.lockState != CursorLockMode.Locked)
            return false;

        Vector2 delta = raton.delta.ReadValue();
        if (delta.sqrMagnitude < 0.01f)
            return false;

        orbitaHorizontal += delta.x * sensibilidadRaton;
        orbitaVertical += (invertirY ? delta.y : -delta.y) * sensibilidadRaton;
        orbitaVertical = Mathf.Clamp(orbitaVertical, limitesVertical.x, limitesVertical.y);
        return true;
    }

    private bool DronSeMueve()
    {
        if (rbObjetivo != null)
            return rbObjetivo.linearVelocity.sqrMagnitude > velocidadParaVolver * velocidadParaVolver;
        return false;
    }

    private Vector3 PuntoMirada()
    {
        return objetivo.position + Vector3.up * alturaMirada;
    }

    private Vector3 CalcularPosicion()
    {
        Quaternion giro = Quaternion.Euler(orbitaVertical, anguloActual + orbitaHorizontal, 0f);
        Vector3 deseada = PuntoMirada() + giro * new Vector3(0f, altura - alturaMirada, -distancia);
        return EvitarObstaculos(deseada);
    }

    private Vector3 EvitarObstaculos(Vector3 posicion)
    {
        Vector3 origen = PuntoMirada();
        Vector3 hacia = posicion - origen;
        float longitud = hacia.magnitude;
        if (longitud < 0.001f)
            return posicion;

        Vector3 direccion = hacia / longitud;
        if (Physics.SphereCast(origen, radioColision, direccion, out RaycastHit golpe, longitud,
                               capasObstaculo, QueryTriggerInteraction.Ignore))
        {
            float distanciaSegura = Mathf.Max(golpe.distance, distanciaMinima);
            return origen + direccion * distanciaSegura;
        }

        return posicion;
    }
}
