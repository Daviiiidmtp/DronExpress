using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel del taller entre rondas: gastar monedas en mejoras y pasar a la siguiente ronda.
/// Va en el panel "Taller" del Canvas. Cada botón llama a una de las funciones públicas.
/// La capacidad es opcional: si no asignas su botón y su texto, no aparece.
/// </summary>
public class Taller : MonoBehaviour
{
    [Header("Monedas")]
    [SerializeField] private TMP_Text textoMonedas;

    [Header("Velocidad")]
    [SerializeField] private TMP_Text textoVelocidad;
    [SerializeField] private Button botonVelocidad;

    [Header("Batería")]
    [SerializeField] private TMP_Text textoBateria;
    [SerializeField] private Button botonBateria;

    [Header("Capacidad (opcional)")]
    [SerializeField] private TMP_Text textoCapacidad;
    [SerializeField] private Button botonCapacidad;

    private void Update()
    {
        if (textoMonedas != null)
            textoMonedas.text = $"Monedas: {DatosPartida.Monedas}";

        Pintar(DatosPartida.Mejora.Velocidad, "Velocidad", "+25 % por nivel", textoVelocidad, botonVelocidad);
        Pintar(DatosPartida.Mejora.Bateria, "Batería", "+30 % por nivel", textoBateria, botonBateria);
        Pintar(DatosPartida.Mejora.Capacidad, "Capacidad", "+1 paquete por nivel", textoCapacidad, botonCapacidad);
    }

    private void Pintar(DatosPartida.Mejora mejora, string nombre, string efecto, TMP_Text texto, Button boton)
    {
        int nivel = DatosPartida.Nivel(mejora);

        if (texto != null)
        {
            texto.text = DatosPartida.EsMaximo(mejora)
                ? $"{nombre}  ·  nivel {nivel}/{DatosPartida.NivelMaximo}  (MÁXIMO)"
                : $"{nombre}  ·  nivel {nivel}/{DatosPartida.NivelMaximo}\n{efecto}  ·  Coste: {DatosPartida.Coste(mejora)} monedas";
        }

        if (boton != null)
            boton.interactable = DatosPartida.PuedeComprar(mejora);
    }

    // ---- Funciones para los botones (On Click) ----

    public void ComprarVelocidad() => Comprar(DatosPartida.Mejora.Velocidad);
    public void ComprarBateria() => Comprar(DatosPartida.Mejora.Bateria);
    public void ComprarCapacidad() => Comprar(DatosPartida.Mejora.Capacidad);

    /// <summary>Botón "Siguiente ronda".</summary>
    public void Continuar()
    {
        if (GestorPartida.Instancia != null)
            GestorPartida.Instancia.SiguienteRonda();
    }

    private void Comprar(DatosPartida.Mejora mejora)
    {
        if (DatosPartida.Comprar(mejora))
            GestorAudio.Sonar(GestorAudio.Sonido.Mejora);
    }
}
