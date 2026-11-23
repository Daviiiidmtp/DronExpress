using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cámara en tercera persona que sigue al dron desde detrás y un poco por encima.
/// Va en la Main Camera (no dentro del prefab del dron).
///
/// - Sirve para seguir al dron o al personaje (ver SetObjetivo).
/// - Con el ratón se puede girar la cámara alrededor del objetivo.
/// - Si dejas el ratón quieto un momento y el dron se mueve, la cámara vuelve sola detrás del dron.
/// - Si hay un edificio entre el dron y la cámara, la cámara se acerca para no atravesarlo.
/// </summary>
public class DroneCamera : MonoBehaviour
{
    [Header("Objetivo")]
    [Tooltip("El objeto a seguir al empezar (el dron o el personaje).")]
    [SerializeField] private Transform objetivo;

    [Tooltip("Si está marcado, la cámara se coloca sola detrás del objetivo (dron). " +
             "Desmarcado, sólo la gira el ratón (personaje a pie).")]
    [SerializeField] private bool seguirGiroObjetivo = true;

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

    [Header("Zoom con la rueda")]
    [Tooltip("Lo máximo que se puede ACERCAR: 0.4 = la cámara se pone al 40 % de su distancia normal.")]
    [SerializeField] private float zoomMinimo = 0.4f;

    [Tooltip("Lo máximo que se puede ALEJAR: 2 = la cámara se pone al doble de su distancia normal.")]
    [SerializeField] private float zoomMaximo = 2f;

    [Tooltip("Cuánto cambia el zoom por cada paso de la rueda.")]
    [SerializeField] private float pasoZoom = 0.1f;

    [Tooltip("Suavizado del zoom. Más alto = más rápido.")]
    [SerializeField] private float suavizadoZoom = 8f;

    [Header("Vuelta a su sitio")]
    [Tooltip("Velocidad (m/s) a partir de la cual se considera que el objetivo se está moviendo.")]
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

    /// <summary>Segundos sin tocar el ratón antes de que la cámara vuelva detrás del dron.</summary>
    public float EsperaAntesDeVolver
    {
        get => esperaAntesDeVolver;
        set => esperaAntesDeVolver = Mathf.Max(0f, value);
    }

    private Vector3 ultimaPosicionObjetivo;
    private float velocidadObjetivo;
    private Vector3 velocidadSuavizado;
    private float anguloActual;

    // Desplazamiento que añade el ratón sobre la posición normal (detrás del dron).
    private float orbitaHorizontal;
    private float orbitaVertical;

    // Zoom: 1 = distancia normal. zoomDeseado lo cambia la rueda; zoomActual lo sigue suavemente.
    private float zoomDeseado = 1f;
    private float zoomActual = 1f;

    // Tiempo desde la última vez que se movió el ratón.
    private float tiempoSinRaton = float.MaxValue;

    /// <summary>El objeto que sigue ahora la cámara.</summary>
    public Transform Objetivo => objetivo;

    /// <summary>Cambia el objeto a seguir manteniendo la configuración actual.</summary>
    public void SetObjetivo(Transform nuevoObjetivo)
    {
        objetivo = nuevoObjetivo;
        ColocarAlInstante();
    }

    /// <summary>Cambia el objeto a seguir y cómo seguirlo (lo usa CambioControl al pasar del personaje al dron).</summary>
    public void SetObjetivo(Transform nuevoObjetivo, bool seguirGiro, float nuevaDistancia, float nuevaAltura, float nuevaAlturaMirada)
    {
        seguirGiroObjetivo = seguirGiro;
        distancia = nuevaDistancia;
        altura = nuevaAltura;
        alturaMirada = nuevaAlturaMirada;

        // Mantener hacia dónde mira la cámara para que el cambio no dé un salto brusco.
        float anguloVista = anguloActual + orbitaHorizontal;
        objetivo = nuevoObjetivo;
        if (objetivo == null)
            return;

        ultimaPosicionObjetivo = objetivo.position;
        velocidadObjetivo = 0f;
        if (seguirGiroObjetivo)
        {
            anguloActual = objetivo.eulerAngles.y;
            orbitaHorizontal = Mathf.DeltaAngle(anguloActual, anguloVista);
            tiempoSinRaton = 0f; // que vuelva detrás del dron tras la espera
        }
        else
        {
            anguloActual = anguloVista;
            orbitaHorizontal = 0f;
        }
        velocidadSuavizado = Vector3.zero;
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

        ultimaPosicionObjetivo = objetivo.position;
        velocidadObjetivo = 0f;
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
        MedirVelocidadObjetivo();
        bool ratonMovido = LeerRaton();
        LeerRueda();

        tiempoSinRaton = ratonMovido ? 0f : tiempoSinRaton + Time.deltaTime;
        bool volver = seguirGiroObjetivo && tiempoSinRaton >= esperaAntesDeVolver && ObjetivoSeMueve();

        if (volver)
        {
            // Volver poco a poco a la posición normal detrás del dron.
            float t = rapidezVuelta * Time.deltaTime;
            orbitaHorizontal = Mathf.LerpAngle(orbitaHorizontal, 0f, t);
            orbitaVertical = Mathf.Lerp(orbitaVertical, 0f, t);
        }

        // Girar poco a poco hasta quedar detrás del dron.
        if (seguirGiroObjetivo)
        {
            float anguloAnterior = anguloActual;
            anguloActual = Mathf.LerpAngle(anguloActual, objetivo.eulerAngles.y, suavizadoGiro * Time.deltaTime);

            // Mientras el jugador está mirando con el ratón, la vista se queda quieta en el mundo
            // aunque el dron gire (como la cámara libre de GTA).
            if (!volver && !Mathf.Approximately(orbitaHorizontal, 0f))
                orbitaHorizontal -= Mathf.DeltaAngle(anguloAnterior, anguloActual);
        }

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

    private void LeerRueda()
    {
        Mouse raton = Mouse.current;
        if (RatonActivo && raton != null)
        {
            float rueda = raton.scroll.ReadValue().y;
            if (!Mathf.Approximately(rueda, 0f))
            {
                // Rueda hacia delante = acercar; hacia atrás = alejar.
                zoomDeseado -= Mathf.Sign(rueda) * pasoZoom;
                zoomDeseado = Mathf.Clamp(zoomDeseado, zoomMinimo, zoomMaximo);
            }
        }

        zoomActual = Mathf.Lerp(zoomActual, zoomDeseado, suavizadoZoom * Time.deltaTime);
    }

    private void MedirVelocidadObjetivo()
    {
        if (Time.deltaTime > 0f)
            velocidadObjetivo = (objetivo.position - ultimaPosicionObjetivo).magnitude / Time.deltaTime;
        ultimaPosicionObjetivo = objetivo.position;
    }

    private bool ObjetivoSeMueve()
    {
        return velocidadObjetivo > velocidadParaVolver;
    }

    private Vector3 PuntoMirada()
    {
        return objetivo.position + Vector3.up * alturaMirada;
    }

    private Vector3 CalcularPosicion()
    {
        Quaternion giro = Quaternion.Euler(orbitaVertical, anguloActual + orbitaHorizontal, 0f);
        Vector3 deseada = PuntoMirada() + giro * (new Vector3(0f, altura - alturaMirada, -distancia) * zoomActual);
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
