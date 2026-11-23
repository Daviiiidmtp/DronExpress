using UnityEngine;

/// <summary>
/// Todos los sonidos del juego en un solo sitio.
/// - Efectos: coger, soltar, entrega, choque, mejora, victoria, derrota y botón.
/// - Música de fondo en bucle.
/// - Motor del dron en bucle: suena más agudo y más fuerte cuanto más rápido va.
///
/// Va en un objeto vacío "GestorAudio" (en Main y, si quieres, también en Menu).
/// Escucha él solo los eventos del GestorPartida, del dron y del gancho:
/// los demás scripts no tienen que llamarlo.
/// Otros scripts pueden lanzar un sonido con: GestorAudio.Sonar(GestorAudio.Sonido.Mejora);
/// </summary>
public class GestorAudio : MonoBehaviour
{
    public enum Sonido { Coger, Soltar, Entrega, Choque, Mejora, Victoria, Derrota, Boton }

    private static GestorAudio instancia;

    [Header("Efectos")]
    [SerializeField] private AudioClip coger;
    [SerializeField] private AudioClip soltar;
    [SerializeField] private AudioClip entrega;
    [SerializeField] private AudioClip choque;
    [SerializeField] private AudioClip mejora;
    [SerializeField] private AudioClip victoria;
    [SerializeField] private AudioClip derrota;
    [SerializeField] private AudioClip boton;
    [Range(0f, 1f)] [SerializeField] private float volumenEfectos = 0.8f;

    [Header("Música")]
    [SerializeField] private AudioClip musica;
    [Range(0f, 1f)] [SerializeField] private float volumenMusica = 0.3f;

    [Header("Motor del dron")]
    [SerializeField] private AudioClip motor;
    [SerializeField] private float tonoParado = 0.8f;
    [SerializeField] private float tonoMaximo = 1.4f;
    [Range(0f, 1f)] [SerializeField] private float volumenMotorParado = 0.15f;
    [Range(0f, 1f)] [SerializeField] private float volumenMotorMaximo = 0.5f;

    [Header("Choques")]
    [Tooltip("Velocidad mínima del golpe (m/s) para que suene.")]
    [SerializeField] private float velocidadChoque = 3f;

    private AudioSource fuenteEfectos;
    private AudioSource fuenteMusica;
    private AudioSource fuenteMotor;

    private GestorPartida gestor;
    private Rigidbody rbDron;
    private bool suscrito;

    private void Awake()
    {
        instancia = this;

        fuenteEfectos = CrearFuente(false, 1f); // el volumen de cada efecto se da en PlayOneShot
        fuenteMusica = CrearFuente(true, volumenMusica);
        fuenteMotor = CrearFuente(true, 0f);
    }

    private void Start()
    {
        if (musica != null)
        {
            fuenteMusica.clip = musica;
            fuenteMusica.Play();
        }
        if (motor != null)
        {
            fuenteMotor.clip = motor;
            fuenteMotor.Play();
        }
    }

    private void OnDestroy()
    {
        Desuscribir();
        if (instancia == this)
            instancia = null;
    }

    private void Update()
    {
        // El GestorPartida puede aparecer después que este objeto: lo buscamos hasta encontrarlo.
        if (!suscrito)
            Suscribir();

        ActualizarMotor();
    }

    /// <summary>Lanza un efecto desde cualquier script. Si no hay GestorAudio en la escena, no hace nada.</summary>
    public static void Sonar(Sonido sonido)
    {
        if (instancia != null)
            instancia.Reproducir(sonido);
    }

    /// <summary>Para el On Click de los botones de la interfaz.</summary>
    public void SonarBoton()
    {
        Reproducir(Sonido.Boton);
    }

    private void Reproducir(Sonido sonido)
    {
        AudioClip clip = null;
        switch (sonido)
        {
            case Sonido.Coger: clip = coger; break;
            case Sonido.Soltar: clip = soltar; break;
            case Sonido.Entrega: clip = entrega; break;
            case Sonido.Choque: clip = choque; break;
            case Sonido.Mejora: clip = mejora; break;
            case Sonido.Victoria: clip = victoria; break;
            case Sonido.Derrota: clip = derrota; break;
            case Sonido.Boton: clip = boton; break;
        }

        if (clip != null)
            fuenteEfectos.PlayOneShot(clip, volumenEfectos);
    }

    private void ActualizarMotor()
    {
        if (motor == null)
            return;

        bool jugando = gestor != null && gestor.EstadoActual == GestorPartida.Estado.Jugando;
        if (!jugando || rbDron == null || gestor.Dron == null)
        {
            fuenteMotor.volume = Mathf.MoveTowards(fuenteMotor.volume, 0f, Time.deltaTime);
            return;
        }

        float maxima = gestor.Dron.VelocidadMaxima;
        float t = maxima > 0f ? Mathf.Clamp01(rbDron.linearVelocity.magnitude / maxima) : 0f;
        fuenteMotor.pitch = Mathf.Lerp(tonoParado, tonoMaximo, t);
        fuenteMotor.volume = Mathf.Lerp(volumenMotorParado, volumenMotorMaximo, t);
    }

    // ---------- Eventos ----------

    private void Suscribir()
    {
        gestor = GestorPartida.Instancia;
        if (gestor == null)
            return;

        gestor.AlEntregar += AlEntregar;
        gestor.AlCambiarEstado += AlCambiarEstado;

        if (gestor.Dron != null)
        {
            rbDron = gestor.Dron.GetComponent<Rigidbody>();
            gestor.Dron.AlChocar += AlChocar;
        }
        if (gestor.Gancho != null)
        {
            gestor.Gancho.AlCogerPaquete += AlCoger;
            gestor.Gancho.AlSoltarPaquete += AlSoltar;
        }
        suscrito = true;
    }

    private void Desuscribir()
    {
        if (!suscrito || gestor == null)
            return;

        gestor.AlEntregar -= AlEntregar;
        gestor.AlCambiarEstado -= AlCambiarEstado;
        if (gestor.Dron != null) gestor.Dron.AlChocar -= AlChocar;
        if (gestor.Gancho != null)
        {
            gestor.Gancho.AlCogerPaquete -= AlCoger;
            gestor.Gancho.AlSoltarPaquete -= AlSoltar;
        }
        suscrito = false;
    }

    private void AlEntregar(int monedas) => Reproducir(Sonido.Entrega);
    private void AlCoger(GameObject paquete) => Reproducir(Sonido.Coger);
    private void AlSoltar(GameObject paquete) => Reproducir(Sonido.Soltar);

    private void AlCambiarEstado(GestorPartida.Estado estado)
    {
        if (estado == GestorPartida.Estado.Victoria) Reproducir(Sonido.Victoria);
        else if (estado == GestorPartida.Estado.Derrota) Reproducir(Sonido.Derrota);
    }

    private void AlChocar(Collision c)
    {
        if (c.relativeVelocity.magnitude >= velocidadChoque)
            Reproducir(Sonido.Choque);
    }

    private AudioSource CrearFuente(bool bucle, float volumen)
    {
        AudioSource fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = bucle;
        fuente.volume = volumen;
        fuente.spatialBlend = 0f; // sonido 2D: se oye igual en toda la ciudad
        return fuente;
    }
}
