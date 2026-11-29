using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa con el botón "Rendirse". Lo añade solo el GestorPartida (no hay que ponerlo a mano).
/// Durante la partida, Esc abre el panel: "Seguir" vuelve al juego y "Rendirse" acaba la partida
/// y vuelve al menú principal. Toda la interfaz se crea por código.
/// </summary>
public class MenuPausa : MonoBehaviour
{
    [SerializeField] private string escenaMenu = "Menu";

    private GestorPartida gestor;
    private DroneCamera camara;
    private DroneController dron;
    private GameObject panel;
    private TextMeshProUGUI aviso;
    private bool pausado;

    private void Start()
    {
        gestor = GestorPartida.Instancia;
        camara = FindFirstObjectByType<DroneCamera>();
        dron = FindFirstObjectByType<DroneController>();
        CrearInterfaz();
    }

    private void Update()
    {
        bool jugando = gestor != null && gestor.EstadoActual == GestorPartida.Estado.Jugando;
        if (aviso != null)
            aviso.gameObject.SetActive(jugando && !pausado);

        Keyboard teclado = Keyboard.current;
        if (teclado == null || !teclado.escapeKey.wasPressedThisFrame)
            return;

        if (pausado)
            Seguir();
        else if (jugando)
            Pausar();
    }

    private void Pausar()
    {
        pausado = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (dron != null) dron.PuedeControlarse = false;
        // La cámara se para para que el clic en los botones no vuelva a bloquear el ratón.
        if (camara != null)
        {
            camara.BloquearCursor(false);
            camara.enabled = false;
        }
        panel.SetActive(true);
    }

    public void Seguir()
    {
        pausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        panel.SetActive(false);
        if (dron != null) dron.PuedeControlarse = true;
        if (camara != null)
        {
            camara.enabled = true;
            camara.BloquearCursor(true);
        }
    }

    /// <summary>Botón "Rendirse": partida perdida y vuelta al menú principal.</summary>
    public void Rendirse()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        DatosPartida.Reiniciar();
        SceneManager.LoadScene(escenaMenu);
    }

    private void OnDestroy()
    {
        // Por si se cambia de escena con el juego en pausa.
        if (pausado)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }

    // ------------------------------------------------------------------
    // Interfaz
    // ------------------------------------------------------------------

    private void CrearInterfaz()
    {
        // Canvas propio por encima del HUD.
        GameObject go = new GameObject("MenuPausa_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        // Estilo: copiamos la fuente y un botón de la interfaz del juego.
        HUD hud = FindFirstObjectByType<HUD>(FindObjectsInactive.Include);
        Transform interfaz = hud != null ? hud.transform.root : null;
        Button plantilla = interfaz != null ? interfaz.GetComponentInChildren<Button>(true) : null;
        TMP_Text texto = interfaz != null ? interfaz.GetComponentInChildren<TMP_Text>(true) : null;
        TMP_FontAsset fuente = texto != null ? texto.font : TMP_Settings.defaultFontAsset;

        // Aviso pequeño arriba a la derecha.
        aviso = Texto(go.transform, "AvisoPausa", "Esc · Pausa / Rendirse", 24, fuente);
        aviso.alignment = TextAlignmentOptions.Right;
        aviso.color = new Color(1f, 1f, 1f, 0.8f);
        RectTransform ra = aviso.rectTransform;
        ra.anchorMin = ra.anchorMax = ra.pivot = new Vector2(1f, 1f);
        ra.anchoredPosition = new Vector2(-40f, -140f);
        ra.sizeDelta = new Vector2(500f, 40f);

        // Panel de pausa.
        panel = new GameObject("PanelPausa", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(go.transform, false);
        Estirar(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = new Color(0.03f, 0.07f, 0.12f, 0.75f);

        GameObject tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
        tarjeta.transform.SetParent(panel.transform, false);
        tarjeta.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 470f);
        tarjeta.GetComponent<Image>().color = new Color(0.08f, 0.15f, 0.26f, 0.97f);

        TextMeshProUGUI titulo = Texto(tarjeta.transform, "Titulo", "PAUSA", 64, fuente);
        titulo.fontStyle = FontStyles.Bold;
        Colocar(titulo.rectTransform, 155f, new Vector2(640f, 90f));

        TextMeshProUGUI sub = Texto(tarjeta.transform, "Subtitulo", "Si te rindes, la partida se pierde.", 28, fuente);
        sub.color = new Color(0.85f, 0.9f, 0.95f);
        Colocar(sub.rectTransform, 80f, new Vector2(640f, 50f));

        Button seguir = Boton(tarjeta.transform, plantilla, "Seguir", fuente, Seguir);
        Colocar(seguir.GetComponent<RectTransform>(), -30f, new Vector2(420f, 90f));
        Button rendirse = Boton(tarjeta.transform, plantilla, "Rendirse", fuente, Rendirse);
        Colocar(rendirse.GetComponent<RectTransform>(), -145f, new Vector2(420f, 90f));
        Image img = rendirse.GetComponent<Image>();
        if (img != null) img.color = new Color(0.78f, 0.2f, 0.2f);

        panel.SetActive(false);
    }

    private Button Boton(Transform padre, Button plantilla, string texto, TMP_FontAsset fuente, UnityEngine.Events.UnityAction accion)
    {
        GameObject go;
        if (plantilla != null)
        {
            go = Instantiate(plantilla.gameObject, padre, false);
            go.GetComponent<Button>().onClick = new Button.ButtonClickedEvent(); // quita lo que hacía el original
            go.SetActive(true);
        }
        else
        {
            go = new GameObject("Boton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            go.GetComponent<Image>().color = new Color(0.18f, 0.65f, 0.3f);
            Estirar(Texto(go.transform, "Texto", texto, 34, fuente).rectTransform);
        }
        go.name = "Boton " + texto;

        TMP_Text etiqueta = go.GetComponentInChildren<TMP_Text>(true);
        if (etiqueta != null)
        {
            etiqueta.text = texto;
            etiqueta.enableAutoSizing = false;
            etiqueta.fontSize = 34;
        }

        Button b = go.GetComponent<Button>();
        b.onClick.AddListener(() => GestorAudio.Sonar(GestorAudio.Sonido.Boton));
        b.onClick.AddListener(accion);
        return b;
    }

    private static TextMeshProUGUI Texto(Transform padre, string nombre, string texto, float tamano, TMP_FontAsset fuente)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = texto;
        t.fontSize = tamano;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    private static void Colocar(RectTransform r, float y, Vector2 tamano)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0f, y);
        r.sizeDelta = tamano;
    }

    private static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
