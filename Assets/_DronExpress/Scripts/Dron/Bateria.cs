using System;
using UnityEngine;

/// <summary>
/// Batería del dron.
/// - Se gasta un poco aunque el dron esté quieto y más cuanto más rápido vuela.
/// - Cada choque fuerte quita un trozo.
/// - Al llegar a 0 el dron deja de responder y se avisa al GestorPartida (derrota).
///
/// Va en el objeto raíz del dron, junto a DroneController y GanchoDron.
/// </summary>
[RequireComponent(typeof(DroneController))]
public class Bateria : MonoBehaviour
{
    [Header("Capacidad")]
    [Tooltip("Batería con la mejora a nivel 0. El taller la multiplica (x1.3, x1.6).")]
    [SerializeField] private float capacidadBase = 150f;

    [Header("Consumo (unidades por segundo)")]
    // Con 150 de batería: a tope (0.15 + 0.6 = 0.75/s) aguanta 200 s volando sin parar.
    [Tooltip("Lo que gasta aunque esté quieto en el aire.")]
    [SerializeField] private float consumoParado = 0.15f;

    [Tooltip("Lo que gasta de más volando a la velocidad máxima.")]
    [SerializeField] private float consumoVolando = 0.6f;

    [Header("Choques")]
    [Tooltip("Batería que se pierde en cada choque fuerte.")]
    [SerializeField] private float consumoPorChoque = 5f;

    [Tooltip("Velocidad mínima del golpe (m/s) para que cuente como choque fuerte.")]
    [SerializeField] private float velocidadChoqueFuerte = 3f;

    /// <summary>Batería que queda.</summary>
    public float Actual { get; private set; }

    /// <summary>Batería máxima (con la mejora aplicada).</summary>
    public float Maxima { get; private set; }

    /// <summary>De 0 a 1. Útil para la barra del HUD.</summary>
    public float Porcentaje => Maxima > 0f ? Actual / Maxima : 0f;

    public bool Agotada { get; private set; }

    /// <summary>Si es false, no se gasta (menús, taller, fin de ronda).</summary>
    public bool Consumiendo { get; set; } = true;

    /// <summary>Se lanza una vez cuando la batería llega a 0.</summary>
    public event Action AlAgotarse;

    private DroneController dron;
    private Rigidbody rb;
    private float multiplicadorConsumo = 1f;

    private void Awake()
    {
        dron = GetComponent<DroneController>();
        rb = GetComponent<Rigidbody>();
        Maxima = capacidadBase;
        Actual = Maxima;
    }

    private void OnEnable()
    {
        dron.AlChocar += AlChocar;
    }

    private void OnDisable()
    {
        dron.AlChocar -= AlChocar;
    }

    /// <summary>
    /// Lo llama el GestorPartida al empezar cada ronda.
    /// multCapacidad: mejora del taller (1, 1.3, 1.6). multConsumo: dificultad de la ronda.
    /// </summary>
    public void Configurar(float multCapacidad, float multConsumo)
    {
        Maxima = capacidadBase * Mathf.Max(0.1f, multCapacidad);
        multiplicadorConsumo = Mathf.Max(0f, multConsumo);
        Recargar();
    }

    /// <summary>Llena la batería.</summary>
    public void Recargar()
    {
        Actual = Maxima;
        Agotada = false;
    }

    /// <summary>Suma batería poco a poco (la usa el GestorPartida al estar en el almacén).</summary>
    public void Cargar(float cantidad)
    {
        if (Agotada) return;
        Actual = Mathf.Min(Maxima, Actual + cantidad);
    }

    /// <summary>Vacía la batería de golpe (para probar la pantalla de derrota).</summary>
    public void Vaciar()
    {
        Gastar(Actual);
    }

    private void Update()
    {
        if (!Consumiendo || Agotada)
            return;

        // 0 = quieto, 1 = a la velocidad máxima.
        float velocidad = rb != null ? rb.linearVelocity.magnitude : 0f;
        float esfuerzo = dron.VelocidadMaxima > 0f ? Mathf.Clamp01(velocidad / dron.VelocidadMaxima) : 0f;

        float gasto = (consumoParado + consumoVolando * esfuerzo) * multiplicadorConsumo;
        Gastar(gasto * Time.deltaTime);
    }

    private void AlChocar(Collision choque)
    {
        if (!Consumiendo || Agotada)
            return;

        if (choque.relativeVelocity.magnitude >= velocidadChoqueFuerte)
            Gastar(consumoPorChoque);
    }

    private void Gastar(float cantidad)
    {
        if (Agotada)
            return;

        Actual = Mathf.Max(0f, Actual - cantidad);
        if (Actual <= 0f)
        {
            Agotada = true;
            dron.PuedeControlarse = false;
            AlAgotarse?.Invoke();
        }
    }
}
