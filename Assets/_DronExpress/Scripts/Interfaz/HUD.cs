using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz durante el juego: batería, monedas, entregas, ronda y destino.
/// Va en el panel "HUD" del Canvas. Lee los datos del GestorPartida en cada frame.
/// Todos los campos son opcionales: lo que no se asigne, no se muestra.
/// </summary>
public class HUD : MonoBehaviour
{
    [Header("Batería")]
    [Tooltip("Slider con Min 0 y Max 1 (desmarca Interactable y borra el Handle).")]
    [SerializeField] private Slider barraBateria;

    [Tooltip("La imagen 'Fill' del slider, para cambiarle el color.")]
    [SerializeField] private Image rellenoBateria;

    [SerializeField] private TMP_Text textoBateria;

    [Header("Textos")]
    [SerializeField] private TMP_Text textoMonedas;
    [SerializeField] private TMP_Text textoEntregas;
    [SerializeField] private TMP_Text textoRonda;
    [SerializeField] private TMP_Text textoObjetivo;

    [Header("Colores de la batería")]
    [SerializeField] private Color colorAlto = new Color(0.2f, 0.85f, 0.3f);
    [SerializeField] private Color colorMedio = new Color(1f, 0.8f, 0.1f);
    [SerializeField] private Color colorBajo = new Color(0.95f, 0.2f, 0.2f);

    private void Update()
    {
        GestorPartida gestor = GestorPartida.Instancia;
        if (gestor == null)
            return;

        PintarBateria(gestor.Bateria);

        if (textoMonedas != null)
            textoMonedas.text = $"{DatosPartida.Monedas}";

        if (textoEntregas != null)
            textoEntregas.text = $"Entregas: {gestor.EntregasHechas}/{gestor.EntregasObjetivo}  ·  {DatosPartida.NombreDificultad}";

        if (textoRonda != null)
            textoRonda.text = $"{gestor.RondaActual.nombre}  ({gestor.NumeroRonda}/{gestor.TotalRondas})";

        if (textoObjetivo != null)
            textoObjetivo.text = TextoObjetivo(gestor);
    }

    private void PintarBateria(Bateria bateria)
    {
        if (bateria == null)
            return;

        float p = bateria.Porcentaje;

        if (barraBateria != null)
            barraBateria.value = p;

        if (rellenoBateria != null)
            rellenoBateria.color = p > 0.5f ? colorAlto : (p > 0.2f ? colorMedio : colorBajo);

        if (textoBateria != null)
            textoBateria.text = $"{Mathf.CeilToInt(p * 100f)} %";
    }

    /// <summary>Qué tiene que hacer el jugador ahora y a cuántos metros está.</summary>
    private string TextoObjetivo(GestorPartida gestor)
    {
        if (gestor.Dron == null)
            return "";

        Vector3 dron = gestor.Dron.transform.position;
        bool llevaPaquete = gestor.Gancho != null && gestor.Gancho.Paquetes.Count > 0;

        if (!llevaPaquete)
        {
            if (gestor.Almacen == null)
                return "Coge un paquete (E)";
            float d = Vector3.Distance(dron, gestor.Almacen.Posicion);
            if (gestor.Recargando)
                return "Recargando batería en el almacén · coge un paquete (E)";
            return $"Vuelve al almacén (columna azul) y coge un paquete (E) · {d:0} m";
        }

        if (gestor.Destino == null)
            return "";

        float distancia = Vector3.Distance(dron, gestor.Destino.Posicion);
        return $"Lleva el paquete a la columna verde: {gestor.Destino.NombreDestino} · {distancia:0} m";
    }
}
