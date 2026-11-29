using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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

    [Tooltip("Escena (mapa) de esta ronda. Vacío = se juega en la misma escena.")]
    public string escena = "";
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
        new ConfigRonda { nombre = "Ronda 1 · Casco Antiguo", entregasObjetivo = 3, multiplicadorConsumo = 1f,    monedasPorEntrega = 20, escena = "Main" },
        new ConfigRonda { nombre = "Ronda 2 · Campus",        entregasObjetivo = 4, multiplicadorConsumo = 1.25f, monedasPorEntrega = 25, escena = "Main_Campus" },
        new ConfigRonda { nombre = "Ronda 3 · La Cruz",       entregasObjetivo = 5, multiplicadorConsumo = 1.5f,  monedasPorEntrega = 30, escena = "Main_Cruz" },
    };

    [Header("Recarga en el almacén")]
    [Tooltip("Distancia (m) al almacén a la que el dron se recarga.")]
    [SerializeField] private float radioRecarga = 15f;

    [Tooltip("Batería que recupera por segundo dentro del almacén.")]
    [SerializeField] private float velocidadRecarga = 30f;

    [Header("Choques y límites del mapa")]
    [Tooltip("Velocidad del golpe (m/s) a partir de la cual el dron se estrella y se pierde la partida.")]
    [SerializeField] private float velocidadChoqueMortal = 8f;

    [Tooltip("Segundos al empezar la ronda en los que los choques no cuentan (por si aparece tocando algo).")]
    [SerializeField] private float segundosSinChoques = 2f;

    [Tooltip("Margen (m) fuera de las barreras antes de dar la partida por perdida.")]
    [SerializeField] private float margenFueraMapa = 5f;

    [Tooltip("Segundos que se ve la pantalla de partida perdida antes de volver al menú.")]
    [SerializeField] private float segundosAntesDelMenu = 4f;

    [SerializeField] private string escenaMenu = "Menu";

    [Header("Atajos de prueba (solo funcionan en el editor)")]
    [Tooltip("F2 = entrega instantánea · F3 = vaciar batería · F4 = +100 monedas · F5 = salir del taller · F6 = teletransporte (almacén / destino)")]
    [SerializeField] private bool atajosDePrueba = true;

    public Estado EstadoActual { get; private set; } = Estado.Jugando;
    public int EntregasHechas { get; private set; }
    public ConfigRonda RondaActual => rondas[Mathf.Clamp(DatosPartida.Ronda, 0, rondas.Length - 1)];
    public int NumeroRonda => DatosPartida.Ronda + 1;
    public int TotalRondas => rondas.Length;

    /// <summary>Escena de la ronda 1 (la usa "Reintentar").</summary>
    public string EscenaPrimeraRonda => rondas.Length > 0 ? rondas[0].escena : "";

    /// <summary>Punto de entrega al que hay que llevar el paquete ahora.</summary>
    public PuntoEntrega Destino { get; private set; }

    public DroneController Dron => dron;
    public Bateria Bateria => bateria;
    public GanchoDron Gancho => gancho;
    public GeneradorPaquetes Almacen => almacen;

    /// <summary>True mientras el dron se está recargando en el almacén.</summary>
    public bool Recargando { get; private set; }

    /// <summary>Por qué se ha perdido ("Te has quedado sin batería", "¡Te has estrellado!"...).</summary>
    public string MotivoDerrota { get; private set; } = "";

    /// <summary>Entregas que pide esta ronda, ya ajustadas a la dificultad.</summary>
    public int EntregasObjetivo { get; private set; } = 1;

    /// <summary>Segundos que faltan para volver al menú (-1 si no se va a volver solo).</summary>
    public float SegundosParaMenu { get; private set; } = -1f;

    private Bounds limitesMapa;
    private bool hayLimites;
    private float inicioRonda;

    /// <summary>Se lanza al cambiar de estado (Jugando, Taller, Victoria, Derrota).</summary>
    public event Action<Estado> AlCambiarEstado;

    /// <summary>Se lanza en cada entrega con las monedas ganadas.</summary>
    public event Action<int> AlEntregar;

    private void Awake()
    {
        Instancia = this;
        // Menú de pausa con el botón "Rendirse" (Esc durante la partida).
        if (GetComponent<MenuPausa>() == null)
            gameObject.AddComponent<MenuPausa>();
        DetectarRonda();
        BuscarReferencias();
    }

    private void OnDestroy()
    {
        if (bateria != null)
            bateria.AlAgotarse -= PerderPorBateria;
        if (gancho != null)
            gancho.AlSoltarPaquete -= AlSoltarPaquete;
        if (dron != null)
            dron.AlChocar -= AlChocarDron;
        if (Instancia == this)
            Instancia = null;
    }

    private void Start()
    {
        if (bateria != null)
            bateria.AlAgotarse += PerderPorBateria;
        if (gancho != null)
            gancho.AlSoltarPaquete += AlSoltarPaquete;
        if (dron != null)
            dron.AlChocar += AlChocarDron;

        CalcularLimitesMapa();
        EmpezarRonda();
    }

    // Si la partida no venía de otra ronda (p. ej. Play directo en Main_Campus desde el editor),
    // la ronda es la que corresponde a esta escena.
    private void DetectarRonda()
    {
        if (DatosPartida.EnCurso)
            return;
        string actual = SceneManager.GetActiveScene().name;
        for (int i = 0; i < rondas.Length; i++)
            if (rondas[i].escena == actual)
            {
                DatosPartida.Ronda = i;
                break;
            }
        DatosPartida.EnCurso = true;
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

        // Quitar huecos vacíos de la lista; si no queda ninguno válido, buscarlos en la escena.
        if (puntosEntrega != null)
            puntosEntrega = System.Array.FindAll(puntosEntrega, p => p != null && p.gameObject.scene.IsValid());
        if (puntosEntrega == null || puntosEntrega.Length == 0)
            puntosEntrega = FindObjectsByType<PuntoEntrega>(FindObjectsSortMode.None);

        // Avisos en la consola si falta algo importante.
        if (dron == null) Debug.LogError("GestorPartida: no hay ningún dron (DroneController) en la escena.", this);
        if (dron != null && bateria == null) Debug.LogWarning("GestorPartida: al dron le falta el componente Bateria.", this);
        if (dron != null && gancho == null) Debug.LogWarning("GestorPartida: al dron le falta el componente GanchoDron.", this);
        if (puntoSalida == null) Debug.LogWarning("GestorPartida: no hay PuntoSalida; el dron empezará donde esté.", this);
        if (puntosEntrega.Length == 0) Debug.LogWarning("GestorPartida: no hay ningún PuntoEntrega en la escena.", this);
        else Debug.Log($"GestorPartida: {puntosEntrega.Length} punto(s) de entrega encontrados.");
    }

    private void Update()
    {
        RecargarEnAlmacen();
        ComprobarFueraDelMapa();

        if (SegundosParaMenu >= 0f)
        {
            SegundosParaMenu -= Time.unscaledDeltaTime;
            if (SegundosParaMenu <= 0f)
            {
                SegundosParaMenu = -1f;
                SceneManager.LoadScene(escenaMenu);
            }
        }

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
        if (teclado.f6Key.wasPressedThisFrame && dron != null)
        {
            // Teletransporte para probar: sin paquete → al almacén; con paquete → encima del destino.
            bool lleva = gancho != null && gancho.Paquetes.Count > 0;
            Vector3? sitio = lleva ? (Destino != null ? Destino.Posicion : (Vector3?)null)
                                   : (almacen != null ? almacen.Posicion : (Vector3?)null);
            if (sitio.HasValue)
            {
                ColocarDron(sitio.Value + Vector3.up * 8f, dron.transform.rotation);
                dron.Detener();
            }
        }
    }

    // Al soltar con Q cerca del destino (hasta 10 m más que el radio de la columna), cuenta como entrega.
    private void AlSoltarPaquete(GameObject paquete)
    {
        if (EstadoActual != Estado.Jugando || Destino == null || paquete == null)
            return;
        if (!paquete.CompareTag("Paquete"))
            return; // ya entregado
        Destino.EntregarSiEstaCerca(paquete, 10f);
    }

    // ---------- Choques y límites del mapa ----------

    // Caja que encierra todas las barreras (paredes "Barrera..." dentro de BarrerasMapa).
    private void CalcularLimitesMapa()
    {
        hayLimites = false;
        foreach (Collider c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (!EsBarrera(c.transform) || !c.name.StartsWith("Barrera"))
                continue;
            if (!hayLimites) { limitesMapa = c.bounds; hayLimites = true; }
            else limitesMapa.Encapsulate(c.bounds);
        }
        if (!hayLimites)
            Debug.LogWarning("GestorPartida: no hay BarrerasMapa; no se comprobará si el dron sale del mapa.", this);
    }

    private static bool EsBarrera(Transform t)
    {
        for (; t != null; t = t.parent)
            if (t.name.StartsWith("BarrerasMapa"))
                return true;
        return false;
    }

    private void ComprobarFueraDelMapa()
    {
        if (!hayLimites || EstadoActual != Estado.Jugando || dron == null)
            return;

        Vector3 p = dron.transform.position;
        bool fuera = p.x < limitesMapa.min.x - margenFueraMapa || p.x > limitesMapa.max.x + margenFueraMapa
                  || p.z < limitesMapa.min.z - margenFueraMapa || p.z > limitesMapa.max.z + margenFueraMapa
                  || p.y < limitesMapa.min.y - 50f; // se ha caído por debajo de la ciudad
        if (fuera)
            Perder("Te has salido del mapa", true);
    }

    private void AlChocarDron(Collision choque)
    {
        if (EstadoActual != Estado.Jugando || Time.time - inicioRonda < segundosSinChoques)
            return;

        // Tocar la barrera del borde = salirse del mapa.
        if (EsBarrera(choque.transform))
        {
            Perder("Te has salido del mapa", true);
            return;
        }

        // Los paquetes no cuentan como choque.
        if (choque.gameObject.CompareTag("Paquete"))
            return;

        if (choque.relativeVelocity.magnitude >= DatosPartida.ChoqueMortal(velocidadChoqueMortal))
            Perder("¡Te has estrellado!", true);
    }

    private void RecargarEnAlmacen()
    {
        Recargando = false;
        if (EstadoActual != Estado.Jugando || bateria == null || almacen == null || dron == null || bateria.Agotada)
            return;

        if (Vector3.Distance(dron.transform.position, almacen.Posicion) <= radioRecarga && bateria.Porcentaje < 1f)
        {
            bateria.Cargar(velocidadRecarga * Time.deltaTime);
            Recargando = true;
        }
    }

    /// <summary>Prepara y empieza la ronda actual (DatosPartida.Ronda).</summary>
    public void EmpezarRonda()
    {
        EntregasHechas = 0;
        ConfigRonda ronda = RondaActual;
        inicioRonda = Time.time;
        // La dificultad elegida en el menú suma o resta entregas (mínimo 1).
        EntregasObjetivo = Mathf.Max(1, ronda.entregasObjetivo + DatosPartida.EntregasExtraDificultad);
        MotivoDerrota = "";
        SegundosParaMenu = -1f;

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
            bateria.Configurar(DatosPartida.MultiplicadorBateria, ronda.multiplicadorConsumo * DatosPartida.MultConsumoDificultad);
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
        Debug.Log($"GestorPartida: empieza {ronda.nombre} ({DatosPartida.NombreDificultad}). Objetivo: {EntregasObjetivo} entregas.");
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
        Debug.Log($"GestorPartida: entrega {EntregasHechas}/{EntregasObjetivo} (+{premio} monedas).");

        if (EntregasHechas >= EntregasObjetivo)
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

        // Cada ronda tiene su mapa: si es otra escena, se carga y su GestorPartida empieza la ronda.
        string escena = RondaActual.escena;
        if (!string.IsNullOrEmpty(escena) && escena != SceneManager.GetActiveScene().name)
        {
            if (Application.CanStreamedLevelBeLoaded(escena))
            {
                SceneManager.LoadScene(escena);
                return;
            }
            Debug.LogWarning($"GestorPartida: la escena '{escena}' no está en Build Profiles; la ronda se juega aquí.");
        }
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
        Perder("Te has quedado sin batería", false);
    }

    /// <summary>Partida perdida. Si volverAlMenu es true, a los pocos segundos vuelve al menú principal.</summary>
    private void Perder(string motivo, bool volverAlMenu)
    {
        if (EstadoActual != Estado.Jugando)
            return;

        MotivoDerrota = motivo;
        Parar();
        if (gancho != null)
            gancho.SoltarTodos();
        SegundosParaMenu = volverAlMenu ? segundosAntesDelMenu : -1f;
        CambiarEstado(Estado.Derrota);
        Debug.Log($"GestorPartida: partida perdida ({motivo}).");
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
