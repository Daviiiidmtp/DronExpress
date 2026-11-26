#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Herramientas de editor del proyecto (menú "DronExpress" arriba en Unity).
///   1. Completar escena Menu      → script, botones conectados, panel de controles y Build Profiles.
///   2. Crear prefab Interfaz       → Canvas con HUD, Taller, Victoria, Derrota + Flecha + GestorAudio.
///   3. Preparar prueba en Test_UI  → suelo, dron de prueba, almacén, punto de entrega, gestor e Interfaz.
/// Se puede ejecutar varias veces: rehace lo que crea sin tocar lo demás.
/// Solo funciona en el editor; no va en el juego final.
/// </summary>
public static class ConstructorDronExpress
{
    private const string Raiz = "Assets/_DronExpress";
    private const string EscenaMenu = Raiz + "/Escenas/Menu.unity";
    private const string EscenaMain = Raiz + "/Escenas/Main.unity";
    private const string EscenaTestUI = Raiz + "/Escenas/Test_UI.unity";
    private const string PrefabInterfaz = Raiz + "/Prefabs/Interfaz.prefab";
    private const string MaterialFlecha = Raiz + "/Materiales/Flecha.mat";

    private static readonly Color Azul = new Color(0.13f, 0.47f, 0.85f);
    private static readonly Color Verde = new Color(0.18f, 0.65f, 0.32f);
    private static readonly Color Gris = new Color(0.3f, 0.32f, 0.36f);
    private static readonly Color Dorado = new Color(1f, 0.82f, 0.25f);

    private const string TextoControles =
        "<b>CONTROLES</b>\n\n" +
        "W / S  ·  avanzar / retroceder\n" +
        "A / D  ·  girar\n" +
        "Espacio / Shift  ·  subir / bajar\n" +
        "E  ·  coger paquete     Q  ·  soltarlo\n" +
        "Ratón  ·  mirar alrededor     Rueda  ·  zoom\n" +
        "Escape  ·  liberar el ratón\n\n" +
        "Coge paquetes en el almacén y llévalos a la columna verde\nantes de que se acabe la batería.";

    // =====================================================================
    // 1. MENÚ
    // =====================================================================
    [MenuItem("DronExpress/1. Completar escena Menu", false, 1)]
    public static void CompletarMenu()
    {
        if (!AbrirEscena(EscenaMenu)) return;

        GameObject canvasGO = BuscarEnEscena("Canvas");
        if (canvasGO == null)
        {
            EditorUtility.DisplayDialog("DronExpress", "No encuentro el objeto 'Canvas' en la escena Menu.", "Vale");
            return;
        }
        Transform canvas = canvasGO.transform;
        AsegurarEventSystem();

        MenuPrincipal menu = canvasGO.GetComponent<MenuPrincipal>();
        if (menu == null) menu = canvasGO.AddComponent<MenuPrincipal>();

        // Panel de controles con su texto y botón Volver.
        Transform panel = BuscarHijo(canvas, "PanelControles");
        if (panel == null)
        {
            panel = Panel(canvas, "PanelControles", new Color(0f, 0f, 0f, 0.85f)).transform;
        }
        Transform textoCtrl = BuscarHijo(panel, "TextoControles");
        if (textoCtrl == null)
        {
            TextMeshProUGUI t = Texto(panel, "TextoControles", TextoControles, 36, TextAlignmentOptions.Center);
            Colocar(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1100, 650));
        }
        Button volver = BuscarBoton(panel, "BotonVolver");
        if (volver == null)
            volver = Boton(panel, "BotonVolver", "Volver", Gris, new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(360, 90));

        Asignar(menu, "panelControles", panel.gameObject);
        AsignarTexto(menu, "escenaJuego", "Main");

        // Botones del menú (acepta los nombres que ya tenías).
        Button jugar = BuscarBoton(canvas, "BotonJugar") ?? BuscarBoton(canvas, "Buttonjugar") ?? BuscarBoton(canvas, "ButtonJugar");
        Button controles = BuscarBoton(canvas, "BotonControles");
        Button salir = BuscarBoton(canvas, "BotonSalir");
        if (jugar != null) jugar.gameObject.name = "BotonJugar";

        Conectar(jugar, menu.Jugar);
        Conectar(controles, menu.AbrirControles);
        Conectar(salir, menu.Salir);
        Conectar(volver, menu.CerrarControles);

        // Música del menú (los clips se ponen a mano en el Inspector).
        if (Object.FindFirstObjectByType<GestorAudio>() == null)
            new GameObject("GestorAudio", typeof(GestorAudio));

        panel.gameObject.SetActive(false);
        GuardarEscenaActual();
        ConfigurarBuildProfiles();

        string faltan = (jugar == null ? "BotonJugar " : "") + (controles == null ? "BotonControles " : "") + (salir == null ? "BotonSalir" : "");
        Debug.Log("DronExpress: escena Menu completada." + (faltan.Length > 0 ? " No encontré: " + faltan : ""));
        EditorUtility.DisplayDialog("DronExpress",
            "Escena Menu completada.\n\n• MenuPrincipal en el Canvas\n• Botones conectados\n• Panel de controles con texto y Volver\n• Build Profiles: Menu, Main y las escenas de las rondas" +
            (faltan.Length > 0 ? "\n\nNo encontré: " + faltan : ""), "Vale");
    }

    [MenuItem("DronExpress/6. Dar estilo al Menu", false, 6)]
    public static void EstiloMenu()
    {
        if (!AbrirEscena(EscenaMenu)) return;
        GameObject canvasGO = BuscarEnEscena("Canvas");
        if (canvasGO == null) return;
        Transform canvas = canvasGO.transform;

        // Escalado como el resto de la interfaz.
        CanvasScaler escalador = canvasGO.GetComponent<CanvasScaler>();
        if (escalador != null)
        {
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920, 1080);
            escalador.matchWidthOrHeight = 0.5f;
        }

        // Fondo azul oscuro a pantalla completa.
        Transform fondo = BuscarHijo(canvas, "Fondo");
        if (fondo != null)
        {
            Estirar((RectTransform)fondo);
            fondo.GetComponent<Image>().color = new Color(0.06f, 0.12f, 0.22f, 1f);
            fondo.SetAsFirstSibling();
        }

        // Título y subtítulo.
        Transform titulo = BuscarHijo(canvas, "Titulo");
        if (titulo != null)
        {
            TextMeshProUGUI t = titulo.GetComponent<TextMeshProUGUI>();
            t.text = "DRONEXPRESS";
            t.fontSize = 130; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            Colocar(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1600, 170), new Vector2(0.5f, 1));
        }
        if (BuscarHijo(canvas, "Subtitulo") == null)
        {
            TextMeshProUGUI s = Texto(canvas, "Subtitulo", "Reparte paquetes con tu dron por Cáceres antes de que se agote la batería", 36, TextAlignmentOptions.Center);
            s.color = new Color(0.75f, 0.85f, 1f);
            Colocar(s.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(1600, 60), new Vector2(0.5f, 1));
            s.transform.SetSiblingIndex(2);
        }

        // Botones: etiqueta, color y posición en columna.
        string[] nombres = { "BotonJugar", "BotonControles", "BotonSalir" };
        string[] textos = { "Jugar", "Controles", "Salir" };
        Color[] colores = { Verde, Azul, Gris };
        for (int i = 0; i < 3; i++)
        {
            Button b = BuscarBoton(canvas, nombres[i]);
            if (b == null) continue;
            Image img = b.GetComponent<Image>();
            img.sprite = SpriteUI(); img.type = Image.Type.Sliced; img.color = colores[i];
            Colocar((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 20 - i * 140), new Vector2(480, 110));
            TextMeshProUGUI etiqueta = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (etiqueta != null)
            {
                etiqueta.text = textos[i]; etiqueta.fontSize = 44; etiqueta.fontStyle = FontStyles.Bold;
                etiqueta.color = Color.white; etiqueta.alignment = TextAlignmentOptions.Center;
                Estirar(etiqueta.rectTransform);
            }
        }

        // Panel de controles por encima de todo.
        Transform panel = BuscarHijo(canvas, "PanelControles");
        if (panel != null)
        {
            Estirar((RectTransform)panel);
            Image ip = panel.GetComponent<Image>();
            if (ip != null) ip.color = new Color(0.02f, 0.05f, 0.1f, 0.95f);
            panel.SetAsLastSibling();
        }

        GuardarEscenaActual();
        EditorUtility.DisplayDialog("DronExpress", "Menu con estilo: fondo azul, título, subtítulo y botones Jugar / Controles / Salir.", "Vale");
    }

    // =====================================================================
    // 7. MEJORAS DE JUGABILIDAD (batería, entregas, baliza del almacén, flecha)
    // =====================================================================
    [MenuItem("DronExpress/7. Mejoras de jugabilidad", false, 7)]
    public static void MejorasJugabilidad()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string informe = "";

        // 1) Batería más generosa en el dron.
        informe += EditarPrefab(Raiz + "/Prefabs/Dron.prefab", raiz =>
        {
            Bateria b = raiz.GetComponentInChildren<Bateria>(true);
            if (b == null) return "Dron: sin Bateria";
            SerializedObject so = new SerializedObject(b);
            so.FindProperty("capacidadBase").floatValue = 150f;
            so.FindProperty("consumoParado").floatValue = 0.15f;
            so.FindProperty("consumoVolando").floatValue = 0.6f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return "Batería: 150, consumo 0.15 + 0.6";
        });

        // 2) Zonas de entrega más grandes (columna de 6 x 50 m).
        foreach (string ruta in new[] { Raiz + "/Prefabs/Mapas/ObjetosMundos/Entregas.prefab", Raiz + "/Prefabs/Entrega.prefab" })
        {
            informe += EditarPrefab(ruta, raiz =>
            {
                int n = 0;
                foreach (PuntoEntrega p in raiz.GetComponentsInChildren<PuntoEntrega>(true))
                {
                    BoxCollider c = p.GetComponent<BoxCollider>();
                    if (c == null) continue;
                    Vector3 s = p.transform.lossyScale;
                    Vector3 tam = new Vector3(6f / Mathf.Max(0.01f, s.x), 50f / Mathf.Max(0.01f, s.y), 6f / Mathf.Max(0.01f, s.z));
                    c.isTrigger = true;
                    c.size = tam;
                    c.center = new Vector3(0, tam.y * 0.5f - 2f / Mathf.Max(0.01f, s.y), 0);
                    n++;
                }
                return $"{Path.GetFileNameWithoutExtension(ruta)}: {n} zona(s) ampliada(s)";
            });
        }

        // 3) Baliza azul sobre el almacén para encontrarlo desde lejos.
        informe += EditarPrefab(Raiz + "/Prefabs/Mapas/ObjetosMundos/Almacen.prefab", raiz =>
        {
            Transform vieja = raiz.transform.Find("Baliza");
            if (vieja != null) Object.DestroyImmediate(vieja.gameObject);

            Vector3 centro = Vector3.zero;
            Transform suelo = raiz.transform.Find("SueloAlmacen");
            if (suelo != null) centro = suelo.localPosition;

            GameObject baliza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baliza.name = "Baliza";
            Object.DestroyImmediate(baliza.GetComponent<Collider>());
            baliza.transform.SetParent(raiz.transform, false);
            Vector3 s = raiz.transform.lossyScale;
            baliza.transform.localScale = new Vector3(4f / s.x, 30f / s.y, 4f / s.z);   // 4 m de ancho, 60 m de alto
            baliza.transform.localPosition = new Vector3(centro.x, 30f / s.y, centro.z);
            baliza.GetComponent<MeshRenderer>().sharedMaterial = MaterialTransparente(Raiz + "/Materiales/Baliza.mat", new Color(0.1f, 0.55f, 1f, 0.55f));
            baliza.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return "Almacén: baliza azul de 60 m";
        });

        // 4) Flecha más grande y texto inferior por encima del logo de Cesium.
        informe += EditarPrefab(PrefabInterfaz, raiz =>
        {
            FlechaDestino flecha = raiz.GetComponentInChildren<FlechaDestino>(true);
            if (flecha != null)
            {
                Transform modelo = flecha.transform.Find("Modelo");
                if (modelo != null) modelo.localScale = Vector3.one * 1.5f;
                SerializedObject so = new SerializedObject(flecha);
                so.FindProperty("alturaSobreDron").floatValue = 2.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Transform barra = BuscarHijo(raiz.transform, "BarraInferior");
            if (barra != null) ((RectTransform)barra).anchoredPosition = new Vector2(0, 60);
            return "Interfaz: flecha x1.5 y texto inferior subido";
        });

        AssetDatabase.SaveAssets();
        Debug.Log("DronExpress: " + informe.Replace("\n", " | "));
        EditorUtility.DisplayDialog("DronExpress", "Mejoras aplicadas:\n\n" + informe, "Vale");
    }

    private static string EditarPrefab(string ruta, System.Func<GameObject, string> cambio)
    {
        if (!File.Exists(ruta)) return $"• No existe {ruta}\n";
        GameObject raiz = PrefabUtility.LoadPrefabContents(ruta);
        string r;
        try { r = cambio(raiz); PrefabUtility.SaveAsPrefabAsset(raiz, ruta); }
        finally { PrefabUtility.UnloadPrefabContents(raiz); }
        return "• " + r + "\n";
    }

    private static Material MaterialTransparente(string ruta, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, ruta);
        }
        mat.SetFloat("_Surface", 1f);      // Transparent
        mat.SetFloat("_Blend", 0f);        // Alpha
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", color);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * 1.5f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    [MenuItem("DronExpress/Configurar Build Profiles", false, 20)]
    public static void ConfigurarBuildProfiles()
    {
        var lista = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(EscenaMenu, true),
            new EditorBuildSettingsScene(EscenaMain, true),
        };
        // Escenas de las rondas 2 y 3 (si ya se han montado).
        foreach (var m in MapasPorRonda)
        {
            string ruta = RutaEscena(m.escenaJuego);
            if (ruta != EscenaMain && File.Exists(ruta))
                lista.Add(new EditorBuildSettingsScene(ruta, true));
        }
        EditorBuildSettings.scenes = lista.ToArray();
        Debug.Log("DronExpress: Build Profiles = " + string.Join(", ", lista.ConvertAll(e => Path.GetFileNameWithoutExtension(e.path))));
    }

    // =====================================================================
    // 2. PREFAB INTERFAZ
    // =====================================================================
    [MenuItem("DronExpress/2. Crear prefab Interfaz", false, 2)]
    public static void CrearInterfaz()
    {
        if (!AbrirEscena(EscenaTestUI)) return;

        // Si ya había una Interfaz en la escena, se rehace.
        GameObject vieja = BuscarEnEscena("Interfaz");
        if (vieja != null) Object.DestroyImmediate(vieja);

        GameObject raiz = new GameObject("Interfaz");

        // ---------- Canvas ----------
        GameObject canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(raiz.transform, false);
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler escalador = canvasGO.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasGO.transform;

        // ---------- EventSystem ----------
        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.transform.SetParent(raiz.transform, false);

        // ---------- GestorAudio ----------
        GameObject audioGO = new GameObject("GestorAudio", typeof(GestorAudio));
        audioGO.transform.SetParent(raiz.transform, false);
        GestorAudio audio = audioGO.GetComponent<GestorAudio>();

        PanelesPartida paneles = canvasGO.AddComponent<PanelesPartida>();

        GameObject hud = CrearHUD(canvas);
        GameObject taller = CrearTaller(canvas, audio);
        TextMeshProUGUI textoVictoria, textoDerrota;
        GameObject victoria = CrearPantallaFinal(canvas, "PanelVictoria", "¡REPARTO COMPLETADO!", new Color(0.05f, 0.25f, 0.1f, 0.92f), paneles, audio, out textoVictoria);
        GameObject derrota = CrearPantallaFinal(canvas, "PanelDerrota", "PARTIDA PERDIDA", new Color(0.3f, 0.05f, 0.05f, 0.92f), paneles, audio, out textoDerrota);

        Asignar(paneles, "panelHUD", hud);
        Asignar(paneles, "panelTaller", taller);
        Asignar(paneles, "panelVictoria", victoria);
        Asignar(paneles, "panelDerrota", derrota);
        Asignar(paneles, "textoVictoria", textoVictoria);
        Asignar(paneles, "textoDerrota", textoDerrota);
        AsignarTexto(paneles, "escenaMenu", "Menu");

        taller.SetActive(false);
        victoria.SetActive(false);
        derrota.SetActive(false);

        // ---------- Flecha ----------
        CrearFlecha(raiz.transform);

        // ---------- Guardar prefab ----------
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabInterfaz));
        PrefabUtility.SaveAsPrefabAssetAndConnect(raiz, PrefabInterfaz, InteractionMode.AutomatedAction);
        GuardarEscenaActual();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabInterfaz);

        Debug.Log("DronExpress: prefab Interfaz creado en " + PrefabInterfaz);
        EditorUtility.DisplayDialog("DronExpress",
            "Prefab Interfaz creado en Prefabs/Interfaz.prefab y colocado en Test_UI.\n\n" +
            "Falta solo poner los sonidos: selecciona Interfaz/GestorAudio y arrastra los clips.\n\n" +
            "Para probarlo usa '3. Preparar prueba en Test_UI'.", "Vale");
    }

    private static GameObject CrearHUD(Transform canvas)
    {
        GameObject hud = Panel(canvas, "PanelHUD", new Color(0, 0, 0, 0));
        hud.GetComponent<Image>().raycastTarget = false;
        HUD script = hud.AddComponent<HUD>();

        // Barra superior
        Image barraSup = Panel(hud.transform, "BarraSuperior", new Color(0, 0, 0, 0.45f)).GetComponent<Image>();
        RectTransform rs = barraSup.rectTransform;
        rs.anchorMin = new Vector2(0, 1); rs.anchorMax = new Vector2(1, 1); rs.pivot = new Vector2(0.5f, 1);
        rs.sizeDelta = new Vector2(0, 120); rs.anchoredPosition = Vector2.zero;
        barraSup.raycastTarget = false;

        TextMeshProUGUI etiqueta = Texto(hud.transform, "EtiquetaBateria", "BATERÍA", 26, TextAlignmentOptions.Left);
        Colocar(etiqueta.rectTransform, new Vector2(0, 1), new Vector2(40, -18), new Vector2(300, 36), new Vector2(0, 1));

        Slider barra = CrearBarra(hud.transform);
        Colocar((RectTransform)barra.transform, new Vector2(0, 1), new Vector2(40, -62), new Vector2(380, 32), new Vector2(0, 1));

        TextMeshProUGUI tBateria = Texto(hud.transform, "TextoBateria", "100 %", 32, TextAlignmentOptions.Left);
        Colocar(tBateria.rectTransform, new Vector2(0, 1), new Vector2(435, -56), new Vector2(160, 44), new Vector2(0, 1));

        TextMeshProUGUI tRonda = Texto(hud.transform, "TextoRonda", "Ronda 1  (1/2)", 40, TextAlignmentOptions.Center, true);
        Colocar(tRonda.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(800, 50), new Vector2(0.5f, 1));

        TextMeshProUGUI tEntregas = Texto(hud.transform, "TextoEntregas", "Entregas: 0/3", 32, TextAlignmentOptions.Center);
        Colocar(tEntregas.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(800, 42), new Vector2(0.5f, 1));

        TextMeshProUGUI tMonedas = Texto(hud.transform, "TextoMonedas", "Monedas: 0", 42, TextAlignmentOptions.Right, true);
        tMonedas.color = Dorado;
        Colocar(tMonedas.rectTransform, new Vector2(1, 1), new Vector2(-40, -34), new Vector2(450, 54), new Vector2(1, 1));

        // Barra inferior con el objetivo
        Image barraInf = Panel(hud.transform, "BarraInferior", new Color(0, 0, 0, 0.45f)).GetComponent<Image>();
        RectTransform ri = barraInf.rectTransform;
        ri.anchorMin = new Vector2(0, 0); ri.anchorMax = new Vector2(1, 0); ri.pivot = new Vector2(0.5f, 0);
        ri.sizeDelta = new Vector2(0, 80); ri.anchoredPosition = Vector2.zero;
        barraInf.raycastTarget = false;

        TextMeshProUGUI tObjetivo = Texto(barraInf.transform, "TextoObjetivo", "Ve al almacén y coge un paquete (E)", 34, TextAlignmentOptions.Center);
        Estirar(tObjetivo.rectTransform);

        Asignar(script, "barraBateria", barra);
        Asignar(script, "rellenoBateria", barra.fillRect.GetComponent<Image>());
        Asignar(script, "textoBateria", tBateria);
        Asignar(script, "textoMonedas", tMonedas);
        Asignar(script, "textoEntregas", tEntregas);
        Asignar(script, "textoRonda", tRonda);
        Asignar(script, "textoObjetivo", tObjetivo);
        return hud;
    }

    private static GameObject CrearTaller(Transform canvas, GestorAudio audio)
    {
        GameObject panel = Panel(canvas, "PanelTaller", new Color(0.05f, 0.07f, 0.12f, 0.92f));
        Taller taller = panel.AddComponent<Taller>();

        TextMeshProUGUI titulo = Texto(panel.transform, "Titulo", "TALLER", 90, TextAlignmentOptions.Center, true);
        Colocar(titulo.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(1000, 110), new Vector2(0.5f, 1));
        TextMeshProUGUI sub = Texto(panel.transform, "Subtitulo", "Mejora tu dron antes de la siguiente ronda", 34, TextAlignmentOptions.Center);
        Colocar(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -175), new Vector2(1200, 50), new Vector2(0.5f, 1));
        TextMeshProUGUI monedas = Texto(panel.transform, "TextoMonedas", "Monedas: 0", 46, TextAlignmentOptions.Center, true);
        monedas.color = Dorado;
        Colocar(monedas.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -240), new Vector2(800, 60), new Vector2(0.5f, 1));

        string[] nombres = { "Velocidad", "Bateria", "Capacidad" };
        UnityAction[] acciones = { taller.ComprarVelocidad, taller.ComprarBateria, taller.ComprarCapacidad };
        for (int i = 0; i < 3; i++)
        {
            float y = 110 - i * 140;
            Image fila = Panel(panel.transform, "Fila" + nombres[i], new Color(1, 1, 1, 0.06f)).GetComponent<Image>();
            Colocar(fila.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(1200, 120));

            TextMeshProUGUI t = Texto(fila.transform, "Texto" + nombres[i], nombres[i], 32, TextAlignmentOptions.Left);
            Colocar(t.rectTransform, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(820, 110), new Vector2(0, 0.5f));

            Button b = Boton(fila.transform, "Boton" + nombres[i], "Mejorar", Azul, new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(280, 84), new Vector2(1, 0.5f));
            Conectar(b, acciones[i]);
            Conectar(b, audio.SonarBoton);

            Asignar(taller, "texto" + nombres[i], t);
            Asignar(taller, "boton" + nombres[i], b);
        }

        Button continuar = Boton(panel.transform, "BotonContinuar", "Siguiente ronda  ►", Verde, new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(520, 110), new Vector2(0.5f, 0));
        Conectar(continuar, taller.Continuar);
        Conectar(continuar, audio.SonarBoton);

        Asignar(taller, "textoMonedas", monedas);
        return panel;
    }

    private static GameObject CrearPantallaFinal(Transform canvas, string nombre, string titulo, Color fondo,
                                                 PanelesPartida paneles, GestorAudio audio, out TextMeshProUGUI texto)
    {
        GameObject panel = Panel(canvas, nombre, fondo);

        TextMeshProUGUI t = Texto(panel.transform, "Titulo", titulo, 96, TextAlignmentOptions.Center, true);
        Colocar(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1600, 130));

        texto = Texto(panel.transform, "Texto", "", 42, TextAlignmentOptions.Center);
        Colocar(texto.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1400, 160));

        Button reintentar = Boton(panel.transform, "BotonReintentar", "Reintentar", Verde, new Vector2(0.5f, 0.5f), new Vector2(-240, -170), new Vector2(420, 110));
        Button menu = Boton(panel.transform, "BotonMenu", "Menú principal", Gris, new Vector2(0.5f, 0.5f), new Vector2(240, -170), new Vector2(420, 110));
        Conectar(reintentar, audio.SonarBoton);
        Conectar(reintentar, paneles.Reintentar);
        Conectar(menu, audio.SonarBoton);
        Conectar(menu, paneles.IrAlMenu);
        return panel;
    }

    private static void CrearFlecha(Transform raiz)
    {
        GameObject flecha = new GameObject("Flecha");
        flecha.transform.SetParent(raiz, false);
        FlechaDestino script = flecha.AddComponent<FlechaDestino>();

        GameObject modelo = new GameObject("Modelo");
        modelo.transform.SetParent(flecha.transform, false);

        Material mat = MaterialRojo();
        Cubo("Cuerpo", modelo.transform, new Vector3(0, 0, -0.1f), Vector3.zero, new Vector3(0.15f, 0.15f, 1.2f), mat);
        Cubo("Punta", modelo.transform, new Vector3(0, 0, 0.55f), new Vector3(0, 45, 0), new Vector3(0.5f, 0.15f, 0.5f), mat);

        Asignar(script, "modelo", modelo);
    }

    // =====================================================================
    // 3. PRUEBA EN Test_UI
    // =====================================================================
    [MenuItem("DronExpress/3. Preparar prueba en Test_UI", false, 3)]
    public static void PrepararPrueba()
    {
        if (!AbrirEscena(EscenaTestUI)) return;

        GameObject vieja = BuscarEnEscena("PRUEBA (no va a Main)");
        if (vieja != null) Object.DestroyImmediate(vieja);
        GameObject prueba = new GameObject("PRUEBA (no va a Main)");

        // Suelo
        GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.transform.SetParent(prueba.transform, false);
        suelo.transform.localScale = new Vector3(20, 1, 20);

        // Dron de prueba (B hará el prefab bueno)
        GameObject dron = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dron.name = "DronPrueba";
        dron.transform.SetParent(prueba.transform, false);
        dron.transform.position = new Vector3(0, 2, 0);
        dron.transform.localScale = new Vector3(1f, 0.3f, 1f);
        dron.AddComponent<Rigidbody>();
        dron.AddComponent<DroneController>();
        GanchoDron gancho = dron.AddComponent<GanchoDron>();
        dron.AddComponent<Bateria>();
        GameObject puntoGancho = new GameObject("PuntoGancho");
        puntoGancho.transform.SetParent(dron.transform, false);
        puntoGancho.transform.localPosition = new Vector3(0, -2f, 0);
        Asignar(gancho, "puntoGancho", puntoGancho.transform);

        // Salida
        GameObject salida = new GameObject("PuntoSalida", typeof(PuntoSalida));
        salida.transform.SetParent(prueba.transform, false);
        salida.transform.position = new Vector3(0, 2, 0);

        // Almacén con las cajas de Amazon
        GameObject almacen = new GameObject("Almacen");
        almacen.transform.SetParent(prueba.transform, false);
        almacen.transform.position = new Vector3(0, 0, 6);
        GameObject aparicion = new GameObject("Aparicion_1");
        aparicion.transform.SetParent(almacen.transform, false);
        aparicion.transform.localPosition = new Vector3(0, 0.3f, 0);
        GeneradorPaquetes generador = almacen.AddComponent<GeneradorPaquetes>();
        string[] cajas = AssetDatabase.FindAssets("t:Prefab", new[] { Raiz + "/Prefabs/Boxes" });
        SerializedObject so = new SerializedObject(generador);
        SerializedProperty lista = so.FindProperty("prefabsPaquete");
        lista.arraySize = cajas.Length;
        for (int i = 0; i < cajas.Length; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(cajas[i]));
        so.ApplyModifiedPropertiesWithoutUndo();

        // Dos puntos de entrega
        CrearEntregaPrueba(prueba.transform, "Entrega_A", new Vector3(30, 0, 30));
        CrearEntregaPrueba(prueba.transform, "Entrega_B", new Vector3(-35, 0, 45));

        // Gestor
        GameObject gestor = new GameObject("GestorPartida", typeof(GestorPartida));
        gestor.transform.SetParent(prueba.transform, false);

        // Cámara con DroneCamera
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGO.tag = "MainCamera";
            cam = camGO.GetComponent<Camera>();
        }
        if (cam.GetComponent<DroneCamera>() == null)
            cam.gameObject.AddComponent<DroneCamera>();

        // Interfaz
        if (BuscarEnEscena("Interfaz") == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabInterfaz);
            if (prefab != null) PrefabUtility.InstantiatePrefab(prefab);
        }

        GuardarEscenaActual();
        EditorUtility.DisplayDialog("DronExpress",
            "Prueba preparada en Test_UI.\n\nDale a Play y usa:\n• E para coger la caja del almacén\n• F2 entrega instantánea\n• F3 vaciar batería (derrota)\n• F4 +100 monedas\n• F5 salir del taller\n\nEl objeto 'PRUEBA (no va a Main)' es solo para esta escena.", "Vale");
    }

    // =====================================================================
    // 4. SONIDOS
    // =====================================================================
    private static readonly string[,] Clips =
    {
        { "coger", "coger" }, { "soltar", "soltar" }, { "entrega", "entrega" }, { "choque", "choque" },
        { "mejora", "mejora" }, { "victoria", "victoria" }, { "derrota", "derrota" }, { "boton", "boton" },
        { "musica", "musica_fondo_loop" }, { "motor", "motor_dron_loop" },
    };

    [MenuItem("DronExpress/4. Asignar sonidos", false, 4)]
    public static void AsignarSonidos()
    {
        // Prefab Interfaz: todos los sonidos.
        GameObject raiz = PrefabUtility.LoadPrefabContents(PrefabInterfaz);
        GestorAudio audio = raiz.GetComponentInChildren<GestorAudio>(true);
        int puestos = audio != null ? PonerClips(audio, false) : 0;
        PrefabUtility.SaveAsPrefabAsset(raiz, PrefabInterfaz);
        PrefabUtility.UnloadPrefabContents(raiz);

        // Escena Menu: solo música y botón.
        if (AbrirEscena(EscenaMenu))
        {
            GestorAudio audioMenu = Object.FindFirstObjectByType<GestorAudio>();
            if (audioMenu != null)
            {
                PonerClips(audioMenu, true);
                Canvas canvas = Object.FindFirstObjectByType<Canvas>();
                if (canvas != null)
                    foreach (Button b in canvas.GetComponentsInChildren<Button>(true))
                        Conectar(b, audioMenu.SonarBoton);
                GuardarEscenaActual();
            }
        }

        EditorUtility.DisplayDialog("DronExpress", $"Sonidos asignados: {puestos} de {Clips.GetLength(0)} en la Interfaz, y música + clic en el Menu.", "Vale");
    }

    private static int PonerClips(GestorAudio audio, bool soloMenu)
    {
        SerializedObject so = new SerializedObject(audio);
        int puestos = 0;
        for (int i = 0; i < Clips.GetLength(0); i++)
        {
            string campo = Clips[i, 0];
            if (soloMenu && campo != "musica" && campo != "boton") continue;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Sonidos/{Clips[i, 1]}.wav");
            SerializedProperty p = so.FindProperty(campo);
            if (clip != null && p != null)
            {
                p.objectReferenceValue = clip;
                puestos++;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return puestos;
    }

    // =====================================================================
    // 5. ESCENAS DE JUEGO (una por ronda, cada una con un mapa)
    // =====================================================================
    private const string NombreRaizJuego = "JUEGO";

    /// <summary>Ronda → mapa. La escena de prueba es la de Jose Nogales; la de juego se genera.</summary>
    private static readonly (string nombre, string escenaPrueba, string escenaJuego, int entregas, float consumo, int monedas)[] MapasPorRonda =
    {
        ("Ronda 1 · Casco Antiguo", "Test_CascoAntiguo", "Main",        3, 1f,    20),
        ("Ronda 2 · Campus",        "Test_Campus",       "Main_Campus", 4, 1.25f, 25),
        ("Ronda 3 · La Cruz",       "Test_Cruz",         "Main_Cruz",   5, 1.5f,  30),
    };

    private static string RutaEscena(string nombre) => Raiz + "/Escenas/" + nombre + ".unity";

    [MenuItem("DronExpress/5. Montar escenas de juego (un mapa por ronda)", false, 5)]
    public static void MontarEscenasJuego()
    {
        foreach (var m in MapasPorRonda)
            if (!File.Exists(RutaEscena(m.escenaPrueba)))
            {
                EditorUtility.DisplayDialog("DronExpress", "Falta la escena " + RutaEscena(m.escenaPrueba), "Vale");
                return;
            }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ConfigurarRondas();

        string resumen = "";
        foreach (var m in MapasPorRonda)
            resumen += MontarEscena(m.escenaPrueba, m.escenaJuego, m.nombre) + "\n";

        ConfigurarBuildProfiles();
        EditorSceneManager.OpenScene(EscenaMain, OpenSceneMode.Single);

        Debug.Log("DronExpress: escenas de juego montadas. " + resumen.Replace("\n", " "));
        EditorUtility.DisplayDialog("DronExpress", "Escenas de juego montadas:\n\n" + resumen +
            "\nBuild Profiles: Menu, Main, Main_Campus, Main_Cruz.\nJuega desde Menu.", "Vale");
    }

    /// <summary>Pone 3 rondas en el GameManager (una por mapa) sin tocar los números ya ajustados.</summary>
    private static void ConfigurarRondas()
    {
        string ruta = Raiz + "/Prefabs/GameManager.prefab";
        GameObject raiz = PrefabUtility.LoadPrefabContents(ruta);
        GestorPartida gestor = raiz.GetComponentInChildren<GestorPartida>(true);
        if (gestor != null)
        {
            SerializedObject so = new SerializedObject(gestor);
            SerializedProperty lista = so.FindProperty("rondas");
            int antes = lista.arraySize;
            lista.arraySize = MapasPorRonda.Length;
            for (int i = 0; i < MapasPorRonda.Length; i++)
            {
                var m = MapasPorRonda[i];
                SerializedProperty r = lista.GetArrayElementAtIndex(i);
                r.FindPropertyRelative("nombre").stringValue = m.nombre;
                r.FindPropertyRelative("escena").stringValue = m.escenaJuego;
                if (i >= antes) // ronda nueva: valores por defecto (las que ya existían conservan lo que ajustó José Antonio)
                {
                    r.FindPropertyRelative("entregasObjetivo").intValue = m.entregas;
                    r.FindPropertyRelative("multiplicadorConsumo").floatValue = m.consumo;
                    r.FindPropertyRelative("monedasPorEntrega").intValue = m.monedas;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        }
        else Debug.LogWarning("DronExpress: GameManager.prefab no tiene GestorPartida.");
        PrefabUtility.UnloadPrefabContents(raiz);
    }

    /// <summary>Crea (o rehace desde cero) una escena de juego copiando el mapa de su escena de prueba.</summary>
    private static string MontarEscena(string nombrePrueba, string nombreJuego, string titulo)
    {
        string rutaPrueba = RutaEscena(nombrePrueba);
        string rutaJuego = RutaEscena(nombreJuego);

        // Escena vacía nueva: así al repetirlo no se duplica nada.
        var juego = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var mapa = EditorSceneManager.OpenScene(rutaPrueba, OpenSceneMode.Additive);

        Vector3 salidaPos = new Vector3(0, 2, 0);
        Quaternion salidaRot = Quaternion.identity;
        float lejania = 5000f;
        int copiados = 0;

        foreach (GameObject g in mapa.GetRootGameObjects())
        {
            // El dron de prueba marca dónde empieza el jugador.
            DroneController dronPrueba = g.GetComponentInChildren<DroneController>(true);
            if (dronPrueba != null)
            {
                salidaPos = dronPrueba.transform.position;
                salidaRot = Quaternion.Euler(0, dronPrueba.transform.eulerAngles.y, 0);
                continue;
            }
            Camera cam = g.GetComponent<Camera>();
            if (cam != null) { lejania = cam.farClipPlane; continue; }
            if (g.GetComponentInChildren<Canvas>(true) != null || g.GetComponentInChildren<EventSystem>(true) != null) continue;
            if (g.GetComponentInChildren<GestorPartida>(true) != null) continue;

            GameObject copia;
            GameObject fuente = PrefabUtility.GetCorrespondingObjectFromSource(g);
            bool prefabSinAnadidos = fuente != null && PrefabUtility.IsOutermostPrefabInstanceRoot(g)
                && PrefabUtility.GetAddedGameObjects(g).Count == 0
                && PrefabUtility.GetAddedComponents(g).Count == 0
                && PrefabUtility.GetRemovedComponents(g).Count == 0
                && PrefabUtility.GetRemovedGameObjects(g).Count == 0;
            if (prefabSinAnadidos)
            {
                // Prefab tal cual + los cambios de la escena (posiciones, nombres...).
                copia = (GameObject)PrefabUtility.InstantiatePrefab(fuente, juego);
                PrefabUtility.SetPropertyModifications(copia, PrefabUtility.GetPropertyModifications(g));
            }
            else
            {
                // Tiene objetos añadidos (p. ej. puntos de entrega duplicados): copia exacta.
                copia = Object.Instantiate(g);
                copia.name = g.name;
                EditorSceneManager.MoveGameObjectToScene(copia, juego);
            }
            copia.transform.SetPositionAndRotation(g.transform.position, g.transform.rotation);
            copia.transform.localScale = g.transform.localScale;
            copiados++;
        }
        EditorSceneManager.CloseScene(mapa, true);
        EditorSceneManager.SetActiveScene(juego);

        if (Object.FindFirstObjectByType<Light>() == null)
        {
            Light sol = new GameObject("Directional Light", typeof(Light)).GetComponent<Light>();
            sol.type = LightType.Directional;
            sol.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        GameObject salida = new GameObject("PuntoSalida", typeof(PuntoSalida));
        salida.transform.SetPositionAndRotation(salidaPos, salidaRot);

        GameObject dron = Instanciar(Raiz + "/Prefabs/Dron.prefab");
        if (dron != null) dron.transform.SetPositionAndRotation(salidaPos, salidaRot);
        Instanciar(Raiz + "/Prefabs/GameManager.prefab");
        Instanciar(Raiz + "/Prefabs/Interfaz.prefab");
        AsegurarEventSystem();

        GameObject camGO = Instanciar(Raiz + "/Prefabs/Main Camera.prefab");
        if (camGO == null)
        {
            camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DroneCamera));
            camGO.tag = "MainCamera";
        }
        camGO.transform.SetPositionAndRotation(salidaPos + new Vector3(0, 3, -8), salidaRot);
        Camera camara = camGO.GetComponent<Camera>();
        if (camara != null) camara.farClipPlane = Mathf.Max(lejania, 5000f);

        // Estática en los bordes del mapa (script de Jose Nogales).
        Transform barreras = null;
        foreach (GameObject g in juego.GetRootGameObjects())
        {
            barreras = g.name.StartsWith("BarrerasMapa") ? g.transform : BuscarHijoQueEmpieza(g.transform, "BarrerasMapa");
            if (barreras != null) break;
        }
        InterferenciaBorde interferencia = camGO.GetComponent<InterferenciaBorde>();
        if (interferencia == null && barreras != null) interferencia = camGO.AddComponent<InterferenciaBorde>();
        if (interferencia != null)
        {
            Asignar(interferencia, "raizLimites", barreras);
            if (dron != null) Asignar(interferencia, "dron", dron.transform);
        }

        EditorSceneManager.SaveScene(juego, rutaJuego);
        AssetDatabase.SaveAssets();

        int entregas = Object.FindObjectsByType<PuntoEntrega>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        bool almacen = Object.FindFirstObjectByType<GeneradorPaquetes>(FindObjectsInactive.Include) != null;
        return $"• {nombreJuego} ({titulo}): {entregas} entregas, almacén {(almacen ? "sí" : "NO")}, barreras {(barreras != null ? "sí" : "no")}" +
               (entregas < 3 ? "  ⚠ faltan puntos" : "");
    }

    private static GameObject Instanciar(string ruta)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (prefab == null) { Debug.LogWarning("DronExpress: no existe " + ruta); return null; }
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    }

    private static Transform BuscarHijoQueEmpieza(Transform padre, string inicio)
    {
        foreach (Transform hijo in padre)
        {
            if (hijo.name.StartsWith(inicio)) return hijo;
            Transform t = BuscarHijoQueEmpieza(hijo, inicio);
            if (t != null) return t;
        }
        return null;
    }

    private static void CrearEntregaPrueba(Transform padre, string nombre, Vector3 posicion)
    {
        GameObject entrega = new GameObject(nombre);
        entrega.transform.SetParent(padre, false);
        entrega.transform.position = posicion;
        BoxCollider zona = entrega.AddComponent<BoxCollider>();
        zona.isTrigger = true;
        zona.size = new Vector3(5, 12, 5);
        zona.center = new Vector3(0, 6, 0);
        PuntoEntrega punto = entrega.AddComponent<PuntoEntrega>();
        AsignarTexto(punto, "nombreDestino", nombre.Replace('_', ' '));

        GameObject marcador = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marcador.name = "Marcador";
        Object.DestroyImmediate(marcador.GetComponent<Collider>());
        marcador.transform.SetParent(entrega.transform, false);
        marcador.transform.localPosition = new Vector3(0, 15, 0);
        marcador.transform.localScale = new Vector3(4, 15, 4);
        Asignar(punto, "marcador", marcador);
    }

    // =====================================================================
    // Ayudantes
    // =====================================================================
    private static bool AbrirEscena(string ruta)
    {
        if (!File.Exists(ruta))
        {
            EditorUtility.DisplayDialog("DronExpress", "No existe la escena " + ruta, "Vale");
            return false;
        }
        if (EditorSceneManager.GetActiveScene().path == ruta) return true;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        return true;
    }

    private static void GuardarEscenaActual()
    {
        var escena = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
    }

    private static GameObject BuscarEnEscena(string nombre)
    {
        foreach (GameObject raiz in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (raiz.name == nombre) return raiz;
            Transform t = BuscarHijo(raiz.transform, nombre);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    /// <summary>Busca un hijo por nombre a cualquier profundidad (también si está desactivado).</summary>
    private static Transform BuscarHijo(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre)
        {
            if (hijo.name == nombre) return hijo;
            Transform t = BuscarHijo(hijo, nombre);
            if (t != null) return t;
        }
        return null;
    }

    private static Button BuscarBoton(Transform padre, string nombre)
    {
        Transform t = BuscarHijo(padre, nombre);
        if (t == null) return null;
        Button b = t.GetComponent<Button>();
        return b != null ? b : null; // evita el "null falso" de Unity en el editor
    }

    private static void AsegurarEventSystem()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
            es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

        StandaloneInputModule viejo = es.GetComponent<StandaloneInputModule>();
        if (viejo != null) Object.DestroyImmediate(viejo);
        if (es.GetComponent<InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    /// <summary>Quita lo que tuviera el On Click con ese mismo método y lo añade una vez.</summary>
    private static void Conectar(Button boton, UnityAction accion)
    {
        if (boton == null) return;
        for (int i = boton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            if (boton.onClick.GetPersistentMethodName(i) == accion.Method.Name &&
                boton.onClick.GetPersistentTarget(i) == (Object)accion.Target)
                UnityEventTools.RemovePersistentListener(boton.onClick, i);
        }
        UnityEventTools.AddPersistentListener(boton.onClick, accion);
        EditorUtility.SetDirty(boton);
    }

    private static void Asignar(Object componente, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(componente);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogWarning($"DronExpress: el campo '{campo}' no existe en {componente.GetType().Name}"); return; }
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AsignarTexto(Object componente, string campo, string valor)
    {
        SerializedObject so = new SerializedObject(componente);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) return;
        p.stringValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Sprite SpriteUI()
    {
        return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }

    private static GameObject Panel(Transform padre, string nombre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        Estirar((RectTransform)go.transform);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TextMeshProUGUI Texto(Transform padre, string nombre, string texto, float tam, TextAlignmentOptions alineacion, bool negrita = false)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = texto;
        t.fontSize = tam;
        t.alignment = alineacion;
        t.color = Color.white;
        t.raycastTarget = false;
        if (negrita) t.fontStyle = FontStyles.Bold;
        return t;
    }

    private static Button Boton(Transform padre, string nombre, string etiqueta, Color color,
                                Vector2 ancla, Vector2 posicion, Vector2 tam, Vector2? pivote = null)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(padre, false);
        Image img = go.GetComponent<Image>();
        img.sprite = SpriteUI();
        img.type = Image.Type.Sliced;
        img.color = color;
        Colocar((RectTransform)go.transform, ancla, posicion, tam, pivote);

        TextMeshProUGUI t = Texto(go.transform, "Texto", etiqueta, 36, TextAlignmentOptions.Center, true);
        Estirar(t.rectTransform);
        return go.GetComponent<Button>();
    }

    private static Slider CrearBarra(Transform padre)
    {
        DefaultControls.Resources recursos = new DefaultControls.Resources
        {
            standard = SpriteUI(),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        };
        GameObject go = DefaultControls.CreateSlider(recursos);
        go.name = "BarraBateria";
        go.transform.SetParent(padre, false);

        Slider s = go.GetComponent<Slider>();
        Transform asa = go.transform.Find("Handle Slide Area");
        if (asa != null) Object.DestroyImmediate(asa.gameObject);
        s.handleRect = null;
        s.interactable = false;
        s.transition = Selectable.Transition.None;
        s.minValue = 0; s.maxValue = 1; s.value = 1;

        // Que el relleno llegue hasta el borde (sin hueco para el asa).
        RectTransform zonaRelleno = (RectTransform)go.transform.Find("Fill Area");
        zonaRelleno.offsetMin = new Vector2(3, 3);
        zonaRelleno.offsetMax = new Vector2(-3, -3);
        zonaRelleno.anchorMin = Vector2.zero; zonaRelleno.anchorMax = Vector2.one;
        s.fillRect.offsetMin = Vector2.zero; s.fillRect.offsetMax = Vector2.zero;
        s.fillRect.GetComponent<Image>().color = new Color(0.2f, 0.85f, 0.3f);
        go.transform.Find("Background").GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        return s;
    }

    private static void Colocar(RectTransform rt, Vector2 ancla, Vector2 posicion, Vector2 tam, Vector2? pivote = null)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = pivote ?? new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tam;
        rt.anchoredPosition = posicion;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static GameObject Cubo(string nombre, Transform padre, Vector3 pos, Vector3 rot, Vector3 escala, Material mat)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = nombre;
        Object.DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(padre, false);
        c.transform.localPosition = pos;
        c.transform.localEulerAngles = rot;
        c.transform.localScale = escala;
        if (mat != null) c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return c;
    }

    private static Material MaterialRojo()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFlecha);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return null;
        mat = new Material(shader);
        Color rojo = new Color(0.95f, 0.15f, 0.1f);
        mat.SetColor("_BaseColor", rojo);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", rojo * 1.5f);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        Directory.CreateDirectory(Path.GetDirectoryName(MaterialFlecha));
        AssetDatabase.CreateAsset(mat, MaterialFlecha);
        return mat;
    }
}
#endif
