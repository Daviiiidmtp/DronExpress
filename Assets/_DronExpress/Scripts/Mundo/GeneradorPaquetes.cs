using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Almacén de paquetes. En cada punto de aparición siempre hay un paquete esperando:
/// cuando el dron se lo lleva, aparece otro al momento.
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

    /// <summary>Crea un paquete en cada punto que esté vacío.</summary>
    public void Reponer()
    {
        if (prefabsPaquete == null || prefabsPaquete.Length == 0)
            return;

        foreach (Transform punto in puntosAparicion)
            if (punto != null && !HayPaquete(punto.position))
                Crear(punto);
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
            Rigidbody rb = c.attachedRigidbody;

            // Si el dron está aquí con paquetes colgando del gancho, esperar a que se vaya.
            // (Sin paquetes, el dron no cuenta y se repone normal.)
            GanchoDron gancho = rb != null ? rb.GetComponent<GanchoDron>() : null;
            if (gancho != null && gancho.Paquetes.Count > 0)
                return true;

            // Un paquete suelto tiene su propio Rigidbody con el tag.
            if (rb != null && rb.CompareTag(tagPaquete))
                return true;
        }
        return false;
    }

    private void Crear(Transform punto)
    {
        GameObject prefab = ElegirPrefab();
        if (prefab == null)
            return;

        GameObject paquete = Instantiate(prefab, punto.position, punto.rotation);
        paquete.tag = tagPaquete;
        creados.RemoveAll(p => p == null);
        creados.Add(paquete);
    }

    // Cajas de otras empresas (Cigüeña Post, Rayo Exprés, DronExpress): están en Resources/Paquetes.
    private static GameObject[] paquetesEmpresas;

    /// <summary>
    /// Caja de la empresa elegida en el menú (DatosPartida.PaqueteElegido: parte del nombre del prefab,
    /// p. ej. "AmazBox" o "RayoExpres"). Si no se eligió ninguna, una al azar de todas las empresas.
    /// </summary>
    private GameObject ElegirPrefab()
    {
        if (paquetesEmpresas == null)
            paquetesEmpresas = Resources.LoadAll<GameObject>("Paquetes");

        List<GameObject> todos = new List<GameObject>();
        foreach (GameObject p in prefabsPaquete)
            if (p != null) todos.Add(p);
        todos.AddRange(paquetesEmpresas);

        string elegido = DatosPartida.PaqueteElegido;
        List<GameObject> opciones = string.IsNullOrEmpty(elegido)
            ? todos
            : todos.FindAll(p => p.name.Contains(elegido));
        if (opciones.Count == 0)
            opciones = todos;

        return opciones.Count == 0 ? null : opciones[Random.Range(0, opciones.Count)];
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
}
