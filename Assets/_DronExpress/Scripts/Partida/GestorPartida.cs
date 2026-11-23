using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Configuración de una ronda (se rellena en el Inspector del GestorPartida).</summary>
[Serializable]
public class ConfigRonda
{
    public string nombre = "Ronda";

    [Tooltip("Entregas que hay que hacer para pasar la ronda.")]
    [Min(1)] public int entregasObjetivo = 3;

    [Tooltip("1 = normal. 1.5 = la batería se gasta un 50 % más rápido.")]
    [Min(0f)] public float multiplicadorConsumo = 1f;

    [Tooltip("Monedas que da cada entrega.")]
    [Min(0)] public int monedasPorEntrega = 20;
}

/// <summary>
/// "Cerebro" de la partida. Va en un objeto vacío llamado GestorPartida en la escena Main.
///
/// - Al empezar cada ronda: aplica las mejoras, recarga la batería, coloca el dron en el PuntoSalida
///   y elige un punto de entrega como destino.
/// - Cuando el dron entrega un paquete (lo avisa PuntoEntrega): suma monedas y elige otro destino.
/// - Al completar las entregas: abre el taller (o victoria si era la última ronda).
/// - Si la batería llega a 0: derrota.
///
/// Las referencias se buscan solas en la escena si se dejan vacías.
/// La interfaz (HUD, taller, pantallas) lee de aquí con GestorPartida.Instancia.
/// </summary>
public class GestorPartida : MonoBehaviour
{
    public enum Estado { Jugando, Taller, Victoria, Derrota }

    /// <summary>Acceso desde cualquier script: GestorPartida.Instancia.</summary>
    public static GestorPartida Instancia { get; private set; }

    [Header("Referencias (si se dejan vacías, se buscan solas)")]
    [SerializeField] private DroneController dron;
    [SerializeField] private Bateria bateria;
    [SerializeField] private GanchoDron gancho;
    [SerializeField] private DroneCamera camara;
    [SerializeField] private GeneradorPaquetes almacen;
    [SerializeField] private Transform puntoSalida;
    [SerializeField] private PuntoEntrega[] puntosEntrega;

    [Header("Rondas (de más fácil a más difícil)")]
    [SerializeField] private ConfigRonda[] rondas =
    {
        new ConfigRonda { nombre = "Ronda 1", entregasObjetivo = 3, multiplicadorConsumo = 1f,   monedasPorEntrega = 20 },
        new ConfigRonda { nombre = "Ronda 2", entregasObjetivo = 4, multiplicadorConsumo = 1.25f, monedasPorEntrega = 25 },
    };

    [Header("Atajos de prueba (solo funcionan en el editor)")]
    [Tooltip("F2 = entrega instantánea · F3 = vaciar batería · F4 = +100 monedas · F5 = salir del taller")]
    [SerializeField] private bool atajosDePrueba = true;

    public Estado EstadoActual { get; private set; } = Estado.Jugando;
    public int EntregasHechas { get; private set; }
    public ConfigRonda RondaActual => rondas[Mathf.Clamp(DatosPartida.Ronda, 0, rondas.Length - 1)];
    public int NumeroRonda => DatosPartida.Ronda + 1;
    public int TotalRondas => rondas.Length;

    /// <summary>Punto de entrega al que hay que llevar el paquete ahora.</summary>
    public PuntoEntrega Destino { get; private set; }

    public DroneController Dron => dron;
    public Bateria Bateria => bateria;
    public GanchoDron Gancho => gancho;
    public GeneradorPaquetes Almacen => almacen;

    /// <summary>Se lanza al cambiar de estado (Jugando, Taller, Victoria, Derrota).</summary>
    public event Action<Estado> AlCambiarEstado;

    /// <summary>Se lanza en cada entrega con las monedas ganadas.</summary>
    public event Action<int> AlEntregar;

    private void Awake()
    {
        Instancia = this;
        BuscarReferencias();
    }

    private void OnDestroy()
    {
        if (bateria != null)
            bateria.AlAgotarse -= PerderPorBateria;
        if (Instancia == this)
            Instancia = null;
    }

    private void Start()
    {
        if (bateria != null)
            bateria.AlAgotarse += PerderPorBateria;

        EmpezarRonda();
    }

    private void BuscarReferencias()
    {
        if (dron == null)
            dron = FindFirstObjectByType<DroneController>();

        if (dron != null)
        {
            if (bateria == null) bateria = dron.GetComponent<Bateria>();
            if (gancho == null) gancho = dron.GetComponent<GanchoDron>();
        }

        if (camara == null) camara = FindFirstObjectByType<DroneCamera>();
        if (almacen == null) almacen = FindFirstObjectByType<GeneradorPaquetes>();

        if (puntoSalida == null)
        {
            PuntoSalida salida = FindFirstObjectByType<PuntoSalida>();
            if (salida != null) puntoSalida = salida.transform;
        }

        if (puntosEntrega == null || puntosEntrega.Length == 0)
            puntosEntrega = FindObjectsByType<PuntoEntrega>(FindObjectsSortMode.None);

        // Avisos en la consola si falta algo importante.
        if (dron == null) Debug.LogError("GestorPartida: no hay ningún dron (DroneController) en la escena.", this);
        if (dron != null && bateria == null) Debug.LogWarning("GestorPartida: al dron le falta el componente Bateria.", this);
        if (dron != null && gancho == null) Debug.LogWarning("GestorPartida: al dron le falta el componente GanchoDron.", this);
        if (puntoSalida == null) Debug.LogWarning("GestorPartida: no hay PuntoSalida; el dron empezará donde esté.", this);
        if (puntosEntrega.Length == 0) Debug.LogWarning("GestorPartida: no hay ningún PuntoEntrega en la escena.", this);
    }

    private void Update()
    {
        if (!atajosDePrueba || !Application.isEditor)
            return;

        Keyboard teclado = Keyboard.current;
        if (teclado == null)
            return;

        if (teclado.f2Key.wasPressedThisFrame && EstadoActual == Estado.Jugando)
            RegistrarEntrega(Destino);
        if (teclado.f3Key.wasPressedThisFrame && bateria != null)
            bateria.Vaciar();
        if (teclado.f4Key.wasPressedThisFrame)
            DatosPartida.Monedas += 100;
        if (teclado.f5Key.wasPressedThisFrame)
            SiguienteRonda();
    }

    /// <summary>Prepara y empieza la ronda actual (DatosPartida.Ronda).</summary>
    public void EmpezarRonda()
    {
        EntregasHechas = 0;
        ConfigRonda ronda = RondaActual;

        // Quitar paquetes de la ronda anterior y aplicar la mejora de capacidad.
        if (gancho != null)
        {
            gancho.SoltarTodos();
            gancho.SetCapacidad(DatosPartida.CapacidadPaquetes);
        }
        if (almacen != null)
            almacen.BorrarTodos();

        // Dron: mejora de velocidad y posición de salida.
        if (dron != null)
        {
            dron.SetMultiplicadorVelocidad(DatosPartida.MultiplicadorVelocidad);
            if (puntoSalida != null)
                ColocarDron(puntoSalida.position, puntoSalida.rotation);
            dron.Detener();
            dron.PuedeControlarse = true;
        }

        // Batería: mejora de capacidad y consumo de la ronda.
        if (bateria != null)
        {
            bateria.Configurar(DatosPartida.MultiplicadorBateria, ronda.multiplicadorConsumo);
            bateria.Consumiendo = true;
        }

        // Cámara detrás del dron y ratón bloqueado para jugar.
        if (camara != null && dron != null)
        {
            camara.SetObjetivo(dron.transform);
            camara.RatonActivo = true;
            camara.BloquearCursor(true);
        }

        foreach (PuntoEntrega punto in puntosEntrega)
            if (punto != null) punto.Activar(false);

        Destino = null;
        ElegirSiguienteDestino();

        CambiarEstado(Estado.Jugando);
        Debug.Log($"GestorPartida: empieza {ronda.nombre}. Objetivo: {ronda.entregasObjetivo} entregas.");
    }

    /// <summary>Lo llama PuntoEntrega cuando el dron le deja un paquete.</summary>
    public void RegistrarEntrega(PuntoEntrega punto)
    {
        if (EstadoActual != Estado.Jugando)
            return;

        EntregasHechas++;
        int premio = RondaActual.monedasPorEntrega;
        DatosPartida.Monedas += premio;

        if (punto != null)
            punto.Activar(false);

        AlEntregar?.Invoke(premio);
        Debug.Log($"GestorPartida: entrega {EntregasHechas}/{RondaActual.entregasObjetivo} (+{premio} monedas).");

        if (EntregasHechas >= RondaActual.entregasObjetivo)
            TerminarRonda();
        else
            ElegirSiguienteDestino();
    }

    /// <summary>Lo llama el botón "Siguiente ronda" del taller.</summary>
    public void SiguienteRonda()
    {
        if (EstadoActual != Estado.Taller)
            return;

        DatosPartida.Ronda++;
        EmpezarRonda();
    }

    private void TerminarRonda()
    {
        Parar();
        bool eraLaUltima = DatosPartida.Ronda >= rondas.Length - 1;
        CambiarEstado(eraLaUltima ? Estado.Victoria : Estado.Taller);
    }

    private void PerderPorBateria()
    {
        if (EstadoActual != Estado.Jugando)
            return;

        Parar();
        CambiarEstado(Estado.Derrota);
    }

    /// <summary>Congela el juego para mostrar un menú: dron quieto, batería parada y ratón libre.</summary>
    private void Parar()
    {
        if (dron != null)
        {
            dron.PuedeControlarse = false;
            dron.Detener();
        }
        if (bateria != null)
            bateria.Consumiendo = false;
        if (camara != null)
        {
            camara.RatonActivo = false;
            camara.BloquearCursor(false);
        }
        if (Destino != null)
            Destino.Activar(false);
    }

    private void ElegirSiguienteDestino()
    {
        // Un punto al azar distinto del anterior.
        PuntoEntrega anterior = Destino;
        List<PuntoEntrega> candidatos = new List<PuntoEntrega>();
        foreach (PuntoEntrega punto in puntosEntrega)
            if (punto != null && punto != anterior)
                candidatos.Add(punto);

        if (candidatos.Count == 0 && anterior != null)
            candidatos.Add(anterior);

        if (candidatos.Count == 0)
        {
            Destino = null;
            return;
        }

        Destino = candidatos[UnityEngine.Random.Range(0, candidatos.Count)];
        Destino.Activar(true);
    }

    private void ColocarDron(Vector3 posicion, Quaternion rotacion)
    {
        dron.transform.SetPositionAndRotation(posicion, rotacion);
        Rigidbody rb = dron.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = posicion;
            rb.rotation = rotacion;
        }
        Physics.SyncTransforms();
    }

    private void CambiarEstado(Estado nuevo)
    {
        EstadoActual = nuevo;
        AlCambiarEstado?.Invoke(nuevo);
        Debug.Log($"GestorPartida: estado = {nuevo}");
    }
}
