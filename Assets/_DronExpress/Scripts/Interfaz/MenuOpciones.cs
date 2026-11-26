using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Se crea solo desde MenuPrincipal (no hay que ponerlo a mano). Añade al menú:
///  - Abajo, los créditos con nuestros nombres.
///  - Un panel "Prepara tu reparto" que sale al pulsar Jugar: dificultad y paquete.
/// Los botones copian el estilo de los botones que ya tiene el menú.
/// </summary>
public class MenuOpciones : MonoBehaviour
{
    private const string Creditos =
        "Creado por David Muñoz Torrero Pérez, Jose Nogales Gallardo y José Antonio Ramos Barragán\n" +
        "Imagen Digital · Universidad de Extremadura · 2026-27";

    // Empresas de reparto: texto del botón y parte del nombre de sus prefabs ("" = todas mezcladas).
    private static readonly (string texto, string prefab)[] Paquetes =
    {
        ("Al azar", ""), ("Amazon", "AmazBox"), ("Comida a domicilio", "Paquete_Comida"), ("Correo postal", "Paquete_Correo")
    };

    private static readonly string[] Dificultades = { "Fácil", "Normal", "Difícil" };

    private static readonly string[] Descripciones =
    {
        "Gasta menos batería, una entrega menos por ronda y los choques no te eliminan.",
        "La experiencia normal: un choque fuerte (8 m/s) acaba la partida.",
        "Gasta más batería, una entrega más por ronda y te estrellas con choques de 5 m/s."
    };

    private static readonly Color Amarillo = new Color(0.97f, 0.77f, 0.28f);
    private static readonly Color Oscuro = new Color(0.13f, 0.19f, 0.25f);

    private MenuPrincipal menu;
    private Canvas canvas;
    private Button plantilla;
    private TMP_FontAsset fuente;

    private GameObject panel;
    private TextMeshProUGUI textoDescripcion;
    private readonly List<Button> botonesDificultad = new List<Button>();
    private readonly List<Button> botonesPaquete = new List<Button>();
    private readonly Dictionary<Button, Color> coloresOriginales = new Dictionary<Button, Color>();
    private readonly Dictionary<Button, Color> textosOriginales = new Dictionary<Button, Color>();

    public void Configurar(MenuPrincipal menuPrincipal)
    {
        menu = menuPrincipal;
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("MenuOpciones: no hay Canvas en el menú.");
            return;
        }

        // Un botón del menú sirve de modelo para que todo tenga el mismo estilo.
        plantilla = canvas.GetComponentInChildren<Button>(true);
        TMP_Text cualquierTexto = canvas.GetComponentInChildren<TMP_Text>(true);
        fuente = cualquierTexto != null ? cualquierTexto.font : TMP_Settings.defaultFontAsset;

        CrearCreditos();
        CrearPanel();
        panel.SetActive(false);
    }

    /// <summary>Lo llama el botón Jugar.</summary>
    public void Mostrar()
    {
        if (panel == null)
        {
            menu.EmpezarPartida();
            return;
        }
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        Refrescar();
    }

    // ------------------------------------------------------------------
    // Créditos
    // ------------------------------------------------------------------

    private void CrearCreditos()
    {
        TextMeshProUGUI t = CrearTexto(canvas.transform, "Creditos", Creditos, 24, FontStyles.Normal);
        t.color = new Color(1f, 1f, 1f, 0.85f);
        RectTransform r = t.rectTransform;
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0f, 24f);
        r.sizeDelta = new Vector2(-80f, 70f);
        t.raycastTarget = false;
    }

    // ------------------------------------------------------------------
    // Panel "Prepara tu reparto"
    // ------------------------------------------------------------------

    private void CrearPanel()
    {
        // Fondo oscuro que tapa el menú.
        panel = new GameObject("PanelPreparacion", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        Estirar(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = new Color(0.03f, 0.07f, 0.12f, 0.8f);

        // Tarjeta central.
        GameObject tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        tarjeta.transform.SetParent(panel.transform, false);
        RectTransform rt = tarjeta.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1320f, 760f);
        tarjeta.GetComponent<Image>().color = new Color(0.08f, 0.15f, 0.26f, 0.97f);
        VerticalLayoutGroup v = tarjeta.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(60, 60, 50, 50);
        v.spacing = 22f;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = false;
        v.childForceExpandHeight = false;

        TextMeshProUGUI titulo = CrearTexto(tarjeta.transform, "Titulo", "PREPARA TU REPARTO", 56, FontStyles.Bold);
        titulo.rectTransform.sizeDelta = new Vector2(0f, 80f);

        Etiqueta(tarjeta.transform, "Dificultad");
        Transform filaDif = Fila(tarjeta.transform, "FilaDificultad");
        for (int i = 0; i < Dificultades.Length; i++)
        {
            int indice = i;
            botonesDificultad.Add(CrearBoton(filaDif, Dificultades[i], 300f, () =>
            {
                DatosPartida.Dificultad = (DatosPartida.NivelDificultad)indice;
                Refrescar();
            }));
        }
        textoDescripcion = CrearTexto(tarjeta.transform, "Descripcion", "", 26, FontStyles.Italic);
        textoDescripcion.rectTransform.sizeDelta = new Vector2(0f, 76f);
        textoDescripcion.color = new Color(0.85f, 0.9f, 0.95f);

        Etiqueta(tarjeta.transform, "Empresa de reparto");
        Transform filaPaq = Fila(tarjeta.transform, "FilaPaquete");
        for (int i = 0; i < Paquetes.Length; i++)
        {
            string nombrePrefab = Paquetes[i].prefab;
            botonesPaquete.Add(CrearBoton(filaPaq, Paquetes[i].texto, 260f, () =>
            {
                DatosPartida.PaqueteElegido = nombrePrefab;
                Refrescar();
            }));
        }

        // Separador y botones finales.
        GameObject hueco = new GameObject("Hueco", typeof(RectTransform));
        hueco.transform.SetParent(tarjeta.transform, false);
        hueco.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 10f);

        Transform filaFin = Fila(tarjeta.transform, "FilaBotones");
        Button volver = CrearBoton(filaFin, "Volver", 300f, () => panel.SetActive(false));
        Button empezar = CrearBoton(filaFin, "¡A repartir!", 380f, () => menu.EmpezarPartida());
        PintarBoton(empezar, new Color(0.18f, 0.65f, 0.3f), Color.white);
        coloresOriginales.Remove(empezar);
        coloresOriginales.Remove(volver);
    }

    private void Refrescar()
    {
        for (int i = 0; i < botonesDificultad.Count; i++)
            Seleccionar(botonesDificultad[i], i == (int)DatosPartida.Dificultad);

        for (int i = 0; i < botonesPaquete.Count; i++)
            Seleccionar(botonesPaquete[i], Paquetes[i].prefab == DatosPartida.PaqueteElegido);

        if (textoDescripcion != null)
            textoDescripcion.text = Descripciones[(int)DatosPartida.Dificultad];
    }

    // ------------------------------------------------------------------
    // Ayudas para crear la interfaz
    // ------------------------------------------------------------------

    private void Seleccionar(Button b, bool elegido)
    {
        if (elegido)
            PintarBoton(b, Amarillo, Oscuro);
        else
            PintarBoton(b, coloresOriginales[b], textosOriginales[b]);
    }

    private static void PintarBoton(Button b, Color fondo, Color texto)
    {
        Image img = b.GetComponent<Image>();
        if (img != null) img.color = fondo;
        TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.color = texto;
    }

    private Button CrearBoton(Transform padre, string texto, float ancho, UnityEngine.Events.UnityAction accion)
    {
        GameObject go;
        if (plantilla != null)
        {
            go = Instantiate(plantilla.gameObject, padre, false);
            // Quitamos lo que hiciera el botón original (Jugar, Salir...).
            go.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
            go.SetActive(true);
        }
        else
        {
            go = new GameObject("Boton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            go.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.8f);
            CrearTexto(go.transform, "Texto", texto, 30, FontStyles.Bold);
        }
        go.name = "Boton " + texto;

        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.preferredWidth = ancho;
        le.preferredHeight = 80f;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(ancho, 80f);

        TMP_Text etiqueta = go.GetComponentInChildren<TMP_Text>(true);
        if (etiqueta != null)
        {
            etiqueta.text = texto;
            // Se encoge solo si el nombre no cabe en el botón.
            etiqueta.enableAutoSizing = true;
            etiqueta.fontSizeMin = 18;
            etiqueta.fontSizeMax = 30;
        }

        Button b = go.GetComponent<Button>();
        b.onClick.AddListener(() => GestorAudio.Sonar(GestorAudio.Sonido.Boton));
        b.onClick.AddListener(accion);

        Image img = go.GetComponent<Image>();
        coloresOriginales[b] = img != null ? img.color : Color.white;
        textosOriginales[b] = etiqueta != null ? etiqueta.color : Color.white;
        return b;
    }

    private Transform Fila(Transform padre, string nombre)
    {
        GameObject fila = new GameObject(nombre, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        fila.transform.SetParent(padre, false);
        fila.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 80f);
        HorizontalLayoutGroup h = fila.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 20f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return fila.transform;
    }

    private void Etiqueta(Transform padre, string texto)
    {
        TextMeshProUGUI t = CrearTexto(padre, "Etiqueta " + texto, texto.ToUpper(), 28, FontStyles.Bold);
        t.color = Amarillo;
        t.rectTransform.sizeDelta = new Vector2(0f, 40f);
    }

    private TextMeshProUGUI CrearTexto(Transform padre, string nombre, string texto, float tamano, FontStyles estilo)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = texto;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        Estirar(t.rectTransform);
        return t;
    }

    private static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
