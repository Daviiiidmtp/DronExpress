using UnityEngine;

/// <summary>
/// Zona de entrega (la "columna de luz" junto a un cliente).
/// Cuando el dron entra con un paquete colgando y este punto es el destino activo:
///   1. Se le quita el paquete al gancho y se deja a los pies del cliente.
///   2. El cliente celebra.
///   3. Se avisa al GestorPartida (monedas y siguiente destino).
///
/// Necesita un Collider marcado como "Is Trigger" (por ejemplo un Box Collider alto).
/// </summary>
[RequireComponent(typeof(Collider))]
public class PuntoEntrega : MonoBehaviour
{
    [Header("Datos")]
    [Tooltip("Nombre que sale en el HUD, por ejemplo \"Plaza Mayor\".")]
    [SerializeField] private string nombreDestino = "Cliente";

    [Header("Referencias")]
    [Tooltip("El cliente de Mixamo que recibe el paquete (opcional).")]
    [SerializeField] private ClienteEntrega cliente;

    [Tooltip("Objeto visual que marca el destino (columna de luz). Solo se ve cuando es el destino activo.")]
    [SerializeField] private GameObject marcador;

    [Tooltip("Dónde se deja el paquete entregado (vacío hijo, a los pies del cliente). Si está vacío, el paquete desaparece.")]
    [SerializeField] private Transform puntoDejarPaquete;

    [Header("Paquete entregado")]
    [Tooltip("Segundos que se ve el paquete en el suelo antes de borrarlo.")]
    [SerializeField] private float segundosVisible = 5f;

    [Header("Pruebas")]
    [Tooltip("Marca esto para probar en tu escena sin GestorPartida: el punto empieza activo.")]
    [SerializeField] private bool activoSinGestor = true;

    /// <summary>True si es el destino actual.</summary>
    public bool Activo { get; private set; }

    public string NombreDestino => nombreDestino;
    public Vector3 Posicion => transform.position;

    private void Reset()
    {
        // Al añadir el script, el collider se marca como trigger automáticamente.
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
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
        Activo = activo;
        if (marcador != null)
            marcador.SetActive(activo);
    }

    private void OnTriggerStay(Collider otro)
    {
        if (!Activo)
            return;

        // El collider puede ser del dron o del paquete que cuelga: los dos pertenecen al Rigidbody del dron.
        Rigidbody rb = otro.attachedRigidbody;
        if (rb == null)
            return;

        GanchoDron gancho = rb.GetComponent<GanchoDron>();
        if (gancho == null || gancho.Paquetes.Count == 0)
            return;

        GameObject paquete = gancho.Paquetes[gancho.Paquetes.Count - 1];
        if (!gancho.EntregarPaquete(paquete))
            return;

        DejarPaquete(paquete);

        if (cliente != null)
            cliente.Celebrar(rb.transform);

        if (GestorPartida.Instancia != null)
            GestorPartida.Instancia.RegistrarEntrega(this);
        else
            Debug.Log($"PuntoEntrega: paquete entregado en {nombreDestino} (sin GestorPartida en la escena).");
    }

    private void DejarPaquete(GameObject paquete)
    {
        // Ya no se puede volver a coger.
        paquete.tag = "Untagged";

        if (puntoDejarPaquete == null)
        {
            Destroy(paquete);
            return;
        }

        paquete.transform.SetPositionAndRotation(puntoDejarPaquete.position, puntoDejarPaquete.rotation);
        Destroy(paquete, segundosVisible);
    }

    private void OnDrawGizmos()
    {
        // Caja verde en la vista Scene para ver la zona aunque el marcador esté apagado.
        Collider zona = GetComponent<Collider>();
        if (zona == null)
            return;

        Gizmos.color = new Color(0f, 1f, 0.3f, 0.25f);
        Gizmos.DrawCube(zona.bounds.center, zona.bounds.size);
    }
}
