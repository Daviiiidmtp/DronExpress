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

    private MenuOpciones opciones;

    private void Awake()
    {
        // Panel de dificultad y paquete + créditos con nuestros nombres (se crean por código).
        opciones = GetComponent<MenuOpciones>();
        if (opciones == null)
            opciones = gameObject.AddComponent<MenuOpciones>();
        opciones.Configurar(this);
    }

    private void Start()
    {
        // En el menú el ratón tiene que verse.
        Cursor.lockState = CursorLockMode.None;
        // Por si venimos de rendirnos con el juego en pausa.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.visible = true;

        if (panelControles != null)
            panelControles.SetActive(false);
    }

    /// <summary>Botón "Jugar": abre el panel para elegir dificultad y paquete.</summary>
    public void Jugar()
    {
        if (opciones != null)
            opciones.Mostrar();
        else
            EmpezarPartida();
    }

    /// <summary>Botón "¡A repartir!" del panel: partida nueva con lo elegido.</summary>
    public void EmpezarPartida()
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
