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
            textoDerrota.text = $"Te has quedado sin batería\n{gestor.RondaActual.nombre}: " +
                                $"{gestor.EntregasHechas}/{gestor.RondaActual.entregasObjetivo} entregas";
    }

    private static void Mostrar(GameObject panel, bool visible)
    {
        if (panel != null && panel.activeSelf != visible)
            panel.SetActive(visible);
    }

    /// <summary>Botón "Reintentar": partida nueva desde la ronda 1.</summary>
    public void Reintentar()
    {
        DatosPartida.Reiniciar();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Botón "Menú principal".</summary>
    public void IrAlMenu()
    {
        SceneManager.LoadScene(escenaMenu);
    }
}
