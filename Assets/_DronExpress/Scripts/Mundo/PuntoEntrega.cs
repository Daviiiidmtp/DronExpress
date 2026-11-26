using UnityEngine;

/// <summary>
/// Zona de entrega (la "columna" junto a un cliente).
/// Cuenta como entrega cuando este punto es el destino activo y:
///   a) el dron entra en la columna con un paquete colgando, o
///   b) se suelta un paquete con Q y cae dentro de la columna.
/// Entonces el cliente celebra y se avisa al GestorPartida (monedas y siguiente destino).
///
/// La detección es por distancia (columna de radio "radioEntrega" alrededor de este objeto),
/// así funciona aunque el collider esté mal dimensionado o la física no lance el trigger.
/// </summary>
public class PuntoEntrega : MonoBehaviour
{
    [Header("Datos")]
    [Tooltip("Nombre que sale en el HUD, por ejemplo \"Plaza Mayor\".")]
    [SerializeField] private string nombreDestino = "Cliente";

    [Header("Zona")]
    [Tooltip("Radio (m) de la columna de entrega alrededor de este objeto.")]
    [SerializeField] private float radioEntrega = 6f;

    [Tooltip("Altura (m) de la columna por encima de este objeto.")]
    [SerializeField] private float alturaZona = 60f;

    [Tooltip("Margen (m) por debajo de este objeto (por si el suelo está algo más bajo).")]
    [SerializeField] private float margenAbajo = 5f;

    [Header("Referencias")]
    [Tooltip("El cliente de Mixamo que recibe el paquete (opcional).")]
    [SerializeField] private ClienteEntrega cliente;

    [Tooltip("Columna de luz. Solo se ve cuando es el destino activo. Si se deja vacío, se busca un hijo llamado \"Marcador...\".")]
    [SerializeField] private GameObject marcador;

    [Tooltip("Dónde se deja el paquete entregado (vacío hijo, a los pies del cliente). Si está vacío, el paquete se queda donde cae.")]
    [SerializeField] private Transform puntoDejarPaquete;

    [Tooltip("Tag de los paquetes.")]
    [SerializeField] private string tagPaquete = "Paquete";

    [Header("Paquete entregado")]
    [Tooltip("Segundos que se ve el paquete antes de borrarlo.")]
    [SerializeField] private float segundosVisible = 5f;

    [Header("Pruebas")]
    [Tooltip("Marca esto para probar en tu escena sin GestorPartida: el punto empieza activo.")]
    [SerializeField] private bool activoSinGestor = true;

    /// <summary>True si es el destino actual.</summary>
    public bool Activo { get; private set; }

    public string NombreDestino => nombreDestino;
    public Vector3 Posicion => transform.position;

    private GanchoDron gancho;
    private readonly Collider[] encontrados = new Collider[32];
    private float proximoLog;

    private void Awake()
    {
        // El collider (si lo hay) solo es decorativo: que no empuje al dron.
        Collider c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;

        if (marcador == null)
        {
            foreach (Transform hijo in GetComponentsInChildren<Transform>(true))
                if (hijo != transform && hijo.name.StartsWith("Marcador"))
                {
                    marcador = hijo.gameObject;
                    break;
                }
        }
    }

    private void Start()
    {
        // Si no hay GestorPartida (escena de pruebas), el punto funciona solo.
        if (GestorPartida.Instancia == null)
            Activar(activoSinGestor);
    }

    /// <summary>Lo llama el GestorPartida para encender o apagar este destino.</summary>
    public void Activar(bool activo)
    {
        if (activo != Activo)
            Debug.Log($"PuntoEntrega '{name}' ({nombreDestino}): {(activo ? "ACTIVO (destino)" : "apagado")} en {transform.position}");
        Activo = activo;
        if (marcador != null)
            marcador.SetActive(activo);
    }

    private void Update()
    {
        if (!Activo)
            return;

        if (gancho == null)
            gancho = GestorPartida.Instancia != null ? GestorPartida.Instancia.Gancho : FindFirstObjectByType<GanchoDron>();

        // Diagnóstico cada 2 s en la Console: a qué distancia está el dron de este destino.
        if (gancho != null && Time.time >= proximoLog)
        {
            proximoLog = Time.time + 2f;
            Vector3 d = gancho.transform.position - transform.position;
            float alto = d.y; d.y = 0f;
            Debug.Log($"[Entrega] {nombreDestino}: dron a {d.magnitude:0.0} m en horizontal y {alto:0.0} m de altura · lleva {gancho.Paquetes.Count} paquete(s) · radio {radioEntrega} m");
        }

        // a) El dron dentro de la columna con un paquete colgando.
        if (gancho != null && gancho.Paquetes.Count > 0 && DentroDeLaColumna(gancho.transform.position))
        {
            GameObject paquete = gancho.Paquetes[gancho.Paquetes.Count - 1];
            paquete.tag = "Untagged"; // antes de soltarlo, para que el GestorPartida no lo cuente otra vez
            if (gancho.EntregarPaquete(paquete))
            {
                Entregar(paquete, gancho.transform);
                return;
            }
        }

        // b) Un paquete suelto dentro de la columna.
        Vector3 abajo = transform.position + Vector3.down * margenAbajo;
        Vector3 arriba = transform.position + Vector3.up * alturaZona;
        int n = Physics.OverlapCapsuleNonAlloc(abajo, arriba, radioEntrega, encontrados, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Rigidbody rb = encontrados[i].attachedRigidbody;
            if (rb == null || !rb.CompareTag(tagPaquete) || rb.GetComponent<GanchoDron>() != null)
                continue;

            rb.isKinematic = true;
            Entregar(rb.gameObject, rb.transform);
            return;
        }
    }

    /// <summary>
    /// Lo llama el GestorPartida al soltar un paquete con Q: si cae cerca de este destino, cuenta.
    /// </summary>
    public bool EntregarSiEstaCerca(GameObject paquete, float radioExtra)
    {
        if (!Activo || paquete == null) return false;
        Vector3 d = paquete.transform.position - transform.position;
        d.y = 0f;
        if (d.magnitude > radioEntrega + radioExtra) return false;

        Rigidbody rb = paquete.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        Entregar(paquete, paquete.transform);
        return true;
    }

    private bool DentroDeLaColumna(Vector3 punto)
    {
        Vector3 d = punto - transform.position;
        float alturaRelativa = d.y;
        d.y = 0f;
        return d.magnitude <= radioEntrega && alturaRelativa >= -margenAbajo && alturaRelativa <= alturaZona;
    }

    private void Entregar(GameObject paquete, Transform mirarA)
    {
        Debug.Log($"[Entrega] ¡Paquete entregado en {nombreDestino}!");
        // Ya no se puede volver a coger ni contar dos veces.
        paquete.tag = "Untagged";
        if (puntoDejarPaquete != null)
            paquete.transform.SetPositionAndRotation(puntoDejarPaquete.position, puntoDejarPaquete.rotation);
        Destroy(paquete, segundosVisible);

        if (cliente != null)
            cliente.Celebrar(mirarA);

        if (GestorPartida.Instancia != null)
            GestorPartida.Instancia.RegistrarEntrega(this);
        else
        {
            Debug.Log($"PuntoEntrega: paquete entregado en {nombreDestino} (sin GestorPartida en la escena).");
            Activar(activoSinGestor);
        }
    }

    private void OnDrawGizmos()
    {
        // Columna verde en la vista Scene: zona de entrega.
        Gizmos.color = new Color(0f, 1f, 0.3f, 0.6f);
        Vector3 abajo = transform.position + Vector3.down * margenAbajo;
        Vector3 arriba = transform.position + Vector3.up * alturaZona;
        Gizmos.DrawWireSphere(abajo, radioEntrega);
        Gizmos.DrawWireSphere(arriba, radioEntrega);
        Gizmos.DrawLine(abajo + Vector3.right * radioEntrega, arriba + Vector3.right * radioEntrega);
        Gizmos.DrawLine(abajo - Vector3.right * radioEntrega, arriba - Vector3.right * radioEntrega);
        Gizmos.DrawLine(abajo + Vector3.forward * radioEntrega, arriba + Vector3.forward * radioEntrega);
        Gizmos.DrawLine(abajo - Vector3.forward * radioEntrega, arriba - Vector3.forward * radioEntrega);
    }
}
