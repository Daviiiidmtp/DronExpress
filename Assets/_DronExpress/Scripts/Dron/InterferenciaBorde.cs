using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra estática en pantalla al acercarse el dron a los colliders que delimitan
/// la zona. Añádelo a la Main Camera y asigna el dron y la raíz BarrerasMapa.
/// </summary>
[DisallowMultipleComponent]
public class InterferenciaBorde : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Dron que debe comprobar la distancia al borde. Si se deja vacío, usa el objetivo de DroneCamera.")]
    [SerializeField] private Transform dron;

    [Tooltip("Raíz que contiene los Box Collider de los límites de esta zona.")]
    [SerializeField] private Transform raizLimites;

    [Header("Intensidad")]
    [Tooltip("Distancia a la que empieza a verse la estática, en metros Unity.")]
    [Min(0.1f)]
    [SerializeField] private float distanciaAviso = 35f;

    [Tooltip("Suavidad con la que aumenta y disminuye la estática.")]
    [Min(0.1f)]
    [SerializeField] private float rapidez = 3f;

    [Tooltip("Frecuencia de cambio del ruido. Un valor menor produce más parpadeo.")]
    [Range(0.02f, 0.2f)]
    [SerializeField] private float frecuenciaRuido = 0.06f;

    private Collider[] limites;
    private RawImage pantalla;
    private Texture2D texturaRuido;
    private Color32[] pixeles;
    private float intensidadActual;
    private float siguienteRuido;

    private const int AnchoRuido = 256;
    private const int AltoRuido = 144;

    private void Awake()
    {
        if (dron == null && TryGetComponent(out DroneCamera camara))
            dron = camara.Objetivo;

        if (raizLimites != null)
        {
            // En el prefab BarrerasMapa también hay un collider llamado "Techo";
            // sólo usamos las paredes para no activar la estática al volar bajo él.
            BoxCollider[] cajas = raizLimites.GetComponentsInChildren<BoxCollider>(true);
            limites = System.Array.FindAll(cajas, caja => caja.name.StartsWith("Barrera"));
        }

        CrearPantalla();
        ActualizarRuido();
    }

    private void Update()
    {
        if (dron == null && TryGetComponent(out DroneCamera camara))
            dron = camara.Objetivo;

        float intensidadObjetivo = CalcularIntensidad();
        intensidadActual = Mathf.MoveTowards(intensidadActual, intensidadObjetivo, rapidez * Time.deltaTime);

        if (pantalla != null)
        {
            pantalla.enabled = intensidadActual > 0.005f;
            Color color = pantalla.color;
            color.a = intensidadActual;
            pantalla.color = color;
        }

        if (intensidadActual > 0.005f && Time.unscaledTime >= siguienteRuido)
            ActualizarRuido();
    }

    private float CalcularIntensidad()
    {
        if (dron == null || limites == null || limites.Length == 0 || distanciaAviso <= 0f)
            return 0f;

        float distanciaMinima = float.PositiveInfinity;
        Vector3 posicion = dron.position;

        foreach (Collider limite in limites)
        {
            if (limite == null || !limite.enabled || !limite.gameObject.activeInHierarchy)
                continue;

            Vector3 puntoCercano = limite.ClosestPoint(posicion);
            distanciaMinima = Mathf.Min(distanciaMinima, Vector3.Distance(posicion, puntoCercano));
        }

        if (float.IsPositiveInfinity(distanciaMinima))
            return 0f;

        // En contacto con el muro (distancia cero) la pantalla queda totalmente cubierta.
        return 1f - Mathf.Clamp01(distanciaMinima / distanciaAviso);
    }

    private void CrearPantalla()
    {
        GameObject canvasObjeto = new GameObject("InterferenciaBorde_Canvas", typeof(RectTransform), typeof(Canvas));
        canvasObjeto.transform.SetParent(transform, false);

        Canvas canvas = canvasObjeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = short.MaxValue;

        GameObject imagenObjeto = new GameObject("Estatica", typeof(RectTransform), typeof(RawImage));
        imagenObjeto.transform.SetParent(canvasObjeto.transform, false);

        RectTransform rect = imagenObjeto.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        pantalla = imagenObjeto.GetComponent<RawImage>();
        pantalla.raycastTarget = false;
        pantalla.color = new Color(1f, 1f, 1f, 0f);
        pantalla.enabled = false;

        texturaRuido = new Texture2D(AnchoRuido, AltoRuido, TextureFormat.RGB24, false)
        {
            name = "RuidoEstatica_Runtime",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        pixeles = new Color32[AnchoRuido * AltoRuido];
        pantalla.texture = texturaRuido;
    }

    private void ActualizarRuido()
    {
        if (texturaRuido == null || pixeles == null)
            return;

        // Ruido blanco con algunas líneas horizontales más oscuras, parecido a una señal perdida.
        for (int y = 0; y < AltoRuido; y++)
        {
            byte valorLinea = Random.value < 0.035f ? (byte)35 : (byte)255;
            for (int x = 0; x < AnchoRuido; x++)
            {
                byte gris = (byte)Random.Range(0, 256);
                if (valorLinea != 255)
                    gris = (byte)(gris * 0.25f);
                pixeles[y * AnchoRuido + x] = new Color32(gris, gris, gris, 255);
            }
        }

        texturaRuido.SetPixels32(pixeles);
        texturaRuido.Apply(false, false);
        siguienteRuido = Time.unscaledTime + frecuenciaRuido;
    }

    private void OnDestroy()
    {
        if (texturaRuido != null)
            Destroy(texturaRuido);
    }
}
