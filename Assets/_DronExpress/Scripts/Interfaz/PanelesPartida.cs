using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Enseña el panel que toca según el estado de la partida:
///   Jugando → HUD · Taller → Taller · Victoria → Victoria · Derrota → Derrota
/// También tiene las funciones de los botones "Reintentar" y "Menú".
///
/// Va en el objeto raíz del Canvas de la escena Main.
/// </summary>
public class PanelesPartida : MonoBehaviour
{
    [Header("Paneles (hijos del Canvas)")]
    [SerializeField] private GameObject panelHUD;
    [SerializeField] private GameObject panelTaller;
    [SerializeField] private GameObject panelVictoria;
    [SerializeField] private GameObject panelDerrota;

    [Header("Textos de las pantallas finales (opcionales)")]
    [SerializeField] private TMP_Text textoVictoria;
    [SerializeField] private TMP_Text textoDerrota;

    [Header("Escenas")]
    [SerializeField] private string escenaMenu = "Menu";

    private void Update()
    {
        GestorPartida gestor = GestorPartida.Instancia;
        if (gestor == null)
            return;

        GestorPartida.Estado estado = gestor.EstadoActual;
        Mostrar(panelHUD, estado == GestorPartida.Estado.Jugando);
        Mostrar(panelTaller, estado == GestorPartida.Estado.Taller);
        Mostrar(panelVictoria, estado == GestorPartida.Estado.Victoria);
        Mostrar(panelDerrota, estado == GestorPartida.Estado.Derrota);

        if (estado == GestorPartida.Estado.Victoria && textoVictoria != null)
            textoVictoria.text = $"¡Todas las entregas completadas!\nMonedas: {DatosPartida.Monedas}";

        if (estado == GestorPartida.Estado.Derrota && textoDerrota != null)
        {
            string motivo = string.IsNullOrEmpty(gestor.MotivoDerrota) ? "Te has quedado sin batería" : gestor.MotivoDerrota;
            string texto = $"{motivo}\n{gestor.RondaActual.nombre}: " +
                           $"{gestor.EntregasHechas}/{gestor.RondaActual.entregasObjetivo} entregas";
            if (gestor.SegundosParaMenu >= 0f)
                texto += $"\n\nVolviendo al menú en {Mathf.CeilToInt(gestor.SegundosParaMenu)}…";
            textoDerrota.text = texto;
        }
    }

    private static void Mostrar(GameObject panel, bool visible)
    {
        if (panel != null && panel.activeSelf != visible)
            panel.SetActive(visible);
    }

    /// <summary>Botón "Reintentar": partida nueva desde la ronda 1.</summary>
    public void Reintentar()
    {
        // Se vuelve al mapa de la ronda 1, aunque se haya perdido en otro.
        string primera = GestorPartida.Instancia != null ? GestorPartida.Instancia.EscenaPrimeraRonda : "";
        DatosPartida.Reiniciar();
        if (!string.IsNullOrEmpty(primera) && Application.CanStreamedLevelBeLoaded(primera))
            SceneManager.LoadScene(primera);
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Botón "Menú principal".</summary>
    public void IrAlMenu()
    {
        SceneManager.LoadScene(escenaMenu);
    }
}
