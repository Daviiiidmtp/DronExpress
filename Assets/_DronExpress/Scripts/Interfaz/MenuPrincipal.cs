using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú principal (escena "Menu"). Botones: Jugar, Controles y Salir.
/// Va en el Canvas de la escena Menu.
/// </summary>
public class MenuPrincipal : MonoBehaviour
{
    [Tooltip("Nombre exacto de la escena del juego.")]
    [SerializeField] private string escenaJuego = "Main";

    [Tooltip("Panel con la explicación de los controles (opcional).")]
    [SerializeField] private GameObject panelControles;

    private void Start()
    {
        // En el menú el ratón tiene que verse.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (panelControles != null)
            panelControles.SetActive(false);
    }

    /// <summary>Botón "Jugar": partida nueva.</summary>
    public void Jugar()
    {
        DatosPartida.Reiniciar();
        SceneManager.LoadScene(escenaJuego);
    }

    public void AbrirControles()
    {
        if (panelControles != null) panelControles.SetActive(true);
    }

    public void CerrarControles()
    {
        if (panelControles != null) panelControles.SetActive(false);
    }

    /// <summary>Botón "Salir". En el editor para el Play; en el .exe cierra el juego.</summary>
    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
