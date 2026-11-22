using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cambia entre controlar al personaje y controlar el dron pulsando una tecla (Tab por defecto).
/// Mientras se controla uno, el otro se queda quieto: el personaje de pie y el dron flotando.
/// Va en un objeto vacío de la escena (por ejemplo "GameManager").
/// </summary>
public class CambioControl : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PersonajeController personaje;
    [SerializeField] private DroneController dron;
    [SerializeField] private DroneCamera camara;

    [Header("Tecla")]
    [Tooltip("Tecla para cambiar entre personaje y dron.")]
    [SerializeField] private Key teclaCambio = Key.Tab;

    [Tooltip("Si está marcado, la partida empieza controlando el dron.")]
    [SerializeField] private bool empezarEnDron = false;

    [Header("Aviso en pantalla (opcional)")]
    [Tooltip("Texto de la UI que indica la tecla. Se actualiza solo según a quién controlas.")]
    [SerializeField] private TMP_Text textoAviso;

    [Tooltip("Texto mientras controlas al personaje. {0} se cambia por la tecla.")]
    [SerializeField] private string textoIrAlDron = "[{0}]  Controlar dron";

    [Tooltip("Texto mientras controlas el dron. {0} se cambia por la tecla.")]
    [SerializeField] private string textoIrAlPersonaje = "[{0}]  Volver al personaje";

    [Header("Cámara siguiendo al personaje")]
    [SerializeField] private float distanciaPersonaje = 4f;
    [SerializeField] private float alturaPersonaje = 2f;
    [SerializeField] private float alturaMiradaPersonaje = 1.5f;

    [Header("Cámara siguiendo al dron")]
    [SerializeField] private float distanciaDron = 8f;
    [SerializeField] private float alturaDron = 3f;
    [SerializeField] private float alturaMiradaDron = 1f;

    /// <summary>True si ahora se está controlando el dron.</summary>
    public bool ControlandoDron { get; private set; }

    /// <summary>Si es false, la tecla de cambio no hace nada (por ejemplo, en menús).</summary>
    public bool CambioPermitido { get; set; } = true;

    private void Start()
    {
        Activar(empezarEnDron);
    }

    private void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (CambioPermitido && teclado != null && teclado[teclaCambio].wasPressedThisFrame)
            Activar(!ControlandoDron);
    }

    /// <summary>Pasa el control al dron (true) o al personaje (false).</summary>
    public void Activar(bool controlarDron)
    {
        ControlandoDron = controlarDron;

        if (dron != null)
            dron.PuedeControlarse = controlarDron;
        if (personaje != null)
            personaje.PuedeControlarse = !controlarDron;

        if (textoAviso != null)
        {
            string nombreTecla = teclaCambio.ToString().ToUpper();
            textoAviso.text = string.Format(controlarDron ? textoIrAlPersonaje : textoIrAlDron, nombreTecla);
        }

        if (camara == null)
            return;

        if (controlarDron && dron != null)
            camara.SetObjetivo(dron.transform, true, distanciaDron, alturaDron, alturaMiradaDron);
        else if (!controlarDron && personaje != null)
            // Con el modo "como el dron", la cámara se comporta exactamente igual que con el dron:
            // se queda detrás, el ratón la gira y vuelve sola al moverse.
            camara.SetObjetivo(personaje.transform, personaje.ControlComoElDron,
                               distanciaPersonaje, alturaPersonaje, alturaMiradaPersonaje);
    }
}
