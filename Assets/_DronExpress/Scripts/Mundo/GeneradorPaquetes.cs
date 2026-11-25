using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Almacén de paquetes. En cada punto de aparición hay un paquete esperando.
/// Un punto vacío se repone salvo que el dron esté dentro de 'Radio Dron' llevando algún paquete
/// (así no aparece otro justo debajo del que acaba de coger).
///
/// Va en un objeto vacío "Almacen". Sus hijos vacíos son los puntos de aparición.
/// Los prefabs de paquete necesitan Rigidbody, Collider y el Tag "Paquete".
/// </summary>
public class GeneradorPaquetes : MonoBehaviour
{
    [Tooltip("Prefabs de paquete (las cajas de Amazon). Se elige uno al azar cada vez.")]
    [SerializeField] private GameObject[] prefabsPaquete;

    [Tooltip("Puntos donde aparecen los paquetes. Si se deja vacío, se usan los hijos de este objeto.")]
    [SerializeField] private Transform[] puntosAparicion;

    [Tooltip("Radio (m) en el que se comprueba si ya hay un paquete en cada punto.")]
    [SerializeField] private float radioComprobacion = 1f;

    [Tooltip("Cada cuántos segundos se revisa si hay que reponer.")]
    [SerializeField] private float intervaloRevision = 1f;

    [Tooltip("Si el dron está a menos de esto (m) del punto y lleva un paquete, no se repone.")]
    [SerializeField] private float radioDron = 3f;

    [SerializeField] private string tagPaquete = "Paquete";

    private readonly List<GameObject> creados = new List<GameObject>();
    private float proximaRevision;

    /// <summary>Posición del almacén (para la flecha y el HUD).</summary>
    public Vector3 Posicion => transform.position;

    private void Awake()
    {
        if (puntosAparicion == null || puntosAparicion.Length == 0)
        {
            puntosAparicion = new Transform[transform.childCount];
            for (int i = 0; i < transform.childCount; i++)
                puntosAparicion[i] = transform.GetChild(i);
        }

        if (prefabsPaquete == null || prefabsPaquete.Length == 0)
            Debug.LogWarning("GeneradorPaquetes: asigna al menos un prefab de paquete.", this);
    }

    private void Update()
    {
        if (Time.time < proximaRevision)
            return;

        proximaRevision = Time.time + intervaloRevision;
        Reponer();
    }

    /// <summary>
    /// Crea un paquete en cada punto vacío, salvo que el dron esté cerca con un paquete enganchado.
    /// </summary>
    public void Reponer()
    {
        if (prefabsPaquete == null || prefabsPaquete.Length == 0)
            return;

        for (int i = 0; i < puntosAparicion.Length; i++)
        {
            Transform punto = puntosAparicion[i];
            if (punto == null)
                continue;

            if (HayPaquete(punto.position) || HayDronConPaquete(punto.position))
                continue;

            Crear(punto);
        }
    }

    /// <summary>Borra todos los paquetes creados (lo usa el GestorPartida al empezar ronda).</summary>
    public void BorrarTodos()
    {
        foreach (GameObject paquete in creados)
            if (paquete != null)
                Destroy(paquete);

        creados.Clear();
        // Destroy tarda un frame: esperamos un poco antes de reponer.
        proximaRevision = Time.time + 0.2f;
    }

    private bool HayPaquete(Vector3 posicion)
    {
        Collider[] cercanos = Physics.OverlapSphere(posicion, radioComprobacion, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider c in cercanos)
        {
            // Un paquete suelto tiene su propio Rigidbody con el tag (los que cuelgan del dron no).
            Rigidbody rb = c.attachedRigidbody;
            if (rb != null && rb.CompareTag(tagPaquete))
                return true;
        }
        return false;
    }

    /// <summary>
    /// ¿Hay un dron cerca del punto que lleve algún paquete enganchado?
    /// El paquete que cuelga cuenta como parte del dron (pierde su Rigidbody al engancharlo).
    /// </summary>
    private bool HayDronConPaquete(Vector3 posicion)
    {
        Collider[] cercanos = Physics.OverlapSphere(posicion, radioDron, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider c in cercanos)
        {
            Rigidbody rb = c.attachedRigidbody;
            if (rb == null)
                continue;
            GanchoDron gancho = rb.GetComponent<GanchoDron>();
            if (gancho != null && gancho.Paquetes.Count > 0)
                return true;
        }
        return false;
    }

    private void Crear(Transform punto)
    {
        GameObject prefab = prefabsPaquete[Random.Range(0, prefabsPaquete.Length)];
        if (prefab == null)
            return;

        GameObject paquete = Instantiate(prefab, punto.position, punto.rotation);
        paquete.tag = tagPaquete;
        creados.RemoveAll(p => p == null);
        creados.Add(paquete);
    }

    private void OnDrawGizmos()
    {
        // Esferas naranjas en la vista Scene: dónde aparecen los paquetes.
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        if (puntosAparicion != null && puntosAparicion.Length > 0)
        {
            foreach (Transform p in puntosAparicion)
                if (p != null) Gizmos.DrawWireSphere(p.position, radioComprobacion);
        }
        else
        {
            foreach (Transform hijo in transform)
                Gizmos.DrawWireSphere(hijo.position, radioComprobacion);
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Esferas azules (al seleccionar el almacén): zona de la que tiene que salir el dron.
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.6f);
        if (puntosAparicion != null && puntosAparicion.Length > 0)
        {
            foreach (Transform p in puntosAparicion)
                if (p != null) Gizmos.DrawWireSphere(p.position, radioDron);
        }
        else
        {
            foreach (Transform hijo in transform)
                Gizmos.DrawWireSphere(hijo.position, radioDron);
        }
    }
}
