using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gancho del dron: coge paquetes que estén debajo y los suelta.
///   E  coger el paquete más cercano al gancho
///   Q  soltar el último paquete cogido
///
/// Va en el mismo objeto que DroneController.
/// Los paquetes necesitan Rigidbody, Collider y el Tag "Paquete".
///
/// Mientras cuelga, el paquete pasa a ser hijo del PuntoGancho y se le quita su Rigidbody:
/// así su collider forma parte del cuerpo del dron y choca con el suelo y los edificios.
/// Al soltarlo se le vuelve a poner el Rigidbody con los mismos valores.
/// </summary>
[RequireComponent(typeof(DroneController))]
public class GanchoDron : MonoBehaviour
{
    [Header("Gancho")]
    [Tooltip("Objeto vacío hijo del dron, debajo de él. Los paquetes cogidos pasan a ser hijos suyos.")]
    [SerializeField] private Transform puntoGancho;

    [Tooltip("Distancia (m) desde el gancho a la que se puede coger un paquete.")]
    [SerializeField] private float radioAlcance = 1.5f;

    [Tooltip("Tag que tienen que tener los paquetes.")]
    [SerializeField] private string tagPaquete = "Paquete";

    [Header("Capacidad")]
    [Tooltip("Paquetes que puede llevar a la vez. El taller lo sube con SetCapacidad (1, 2 o 3).")]
    [Min(1)]
    [SerializeField] private int capacidad = 1;

    [Tooltip("Separación vertical (m) entre paquetes cuando lleva varios.")]
    [SerializeField] private float separacion = 0.05f;

    [Header("Teclas")]
    [SerializeField] private Key teclaCoger = Key.E;
    [SerializeField] private Key teclaSoltar = Key.Q;

    [Header("Al soltar")]
    [Tooltip("Segundos que el paquete ignora al dron al soltarlo, para que no choquen.")]
    [SerializeField] private float tiempoSinChocarAlSoltar = 0.5f;

    /// <summary>Se lanza al coger un paquete.</summary>
    public event Action<GameObject> AlCogerPaquete;

    /// <summary>Se lanza al soltar o entregar un paquete.</summary>
    public event Action<GameObject> AlSoltarPaquete;

    /// <summary>Paquetes que lleva ahora, del primero al último cogido.</summary>
    public IReadOnlyList<GameObject> Paquetes => paquetes;

    public int Capacidad => capacidad;
    public bool Lleno => paquetes.Count >= capacidad;

    // Valores del Rigidbody de cada paquete, para volver a ponérselo al soltarlo.
    private struct DatosFisica
    {
        public float masa, rozamiento, rozamientoAngular;
        public bool gravedad;
        public RigidbodyInterpolation interpolacion;
        public CollisionDetectionMode deteccion;
        public RigidbodyConstraints restricciones;
        public float alto;
        public Vector3 centroLocal;
    }

    private readonly List<GameObject> paquetes = new List<GameObject>();
    private readonly Dictionary<GameObject, DatosFisica> datos = new Dictionary<GameObject, DatosFisica>();
    private DroneController dron;
    private Rigidbody rbDron;
    private Collider[] collidersDron;
    private readonly Collider[] encontrados = new Collider[16];

    private void Awake()
    {
        dron = GetComponent<DroneController>();
        rbDron = GetComponent<Rigidbody>();
        collidersDron = GetComponentsInChildren<Collider>();

        if (puntoGancho == null)
        {
            Debug.LogWarning("GanchoDron: asigna 'Punto Gancho'. Mientras tanto se usa el propio dron.", this);
            puntoGancho = transform;
        }
    }

    /// <summary>Lo llama el taller: 1, 2 o 3 paquetes.</summary>
    public void SetCapacidad(int nuevaCapacidad)
    {
        capacidad = Mathf.Max(1, nuevaCapacidad);
    }

    private void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null || !dron.PuedeControlarse)
            return;

        if (teclado[teclaCoger].wasPressedThisFrame)
            IntentarCoger();
        else if (teclado[teclaSoltar].wasPressedThisFrame)
            SoltarUltimo();
    }

    /// <summary>Coge el paquete más cercano al gancho, si hay uno al alcance y queda sitio.</summary>
    public bool IntentarCoger()
    {
        if (Lleno)
            return false;

        Rigidbody paquete = BuscarPaqueteCercano();
        if (paquete == null)
            return false;

        Enganchar(paquete);
        return true;
    }

    /// <summary>Suelta el último paquete cogido.</summary>
    public void SoltarUltimo()
    {
        if (paquetes.Count == 0)
            return;

        GameObject paquete = paquetes[paquetes.Count - 1];
        paquetes.RemoveAt(paquetes.Count - 1);
        Soltar(paquete, true);
    }

    /// <summary>Suelta todos los paquetes (por ejemplo, al acabar la ronda).</summary>
    public void SoltarTodos()
    {
        while (paquetes.Count > 0)
            SoltarUltimo();
    }

    /// <summary>
    /// Quita un paquete concreto del gancho (para el punto de entrega). Le devuelve su Rigidbody
    /// pero lo deja quieto (kinematic) para que el punto de entrega haga con él lo que quiera.
    /// Devuelve false si no lo llevaba.
    /// </summary>
    public bool EntregarPaquete(GameObject paquete)
    {
        if (!paquetes.Remove(paquete))
            return false;

        Soltar(paquete, false);
        return true;
    }

    private Rigidbody BuscarPaqueteCercano()
    {
        int cantidad = Physics.OverlapSphereNonAlloc(puntoGancho.position, radioAlcance, encontrados,
                                                      ~0, QueryTriggerInteraction.Ignore);
        Rigidbody mejor = null;
        float mejorDistancia = float.MaxValue;

        for (int i = 0; i < cantidad; i++)
        {
            Rigidbody rb = encontrados[i].attachedRigidbody;
            if (rb == null || rb == rbDron || !rb.CompareTag(tagPaquete))
                continue;

            float distancia = (rb.position - puntoGancho.position).sqrMagnitude;
            if (distancia < mejorDistancia)
            {
                mejorDistancia = distancia;
                mejor = rb;
            }
        }
        return mejor;
    }

    private void Enganchar(Rigidbody rb)
    {
        GameObject paquete = rb.gameObject;

        // Guardar su física y su tamaño antes de quitarle el Rigidbody.
        Collider c = paquete.GetComponentInChildren<Collider>();
        datos[paquete] = new DatosFisica
        {
            masa = rb.mass,
            rozamiento = rb.linearDamping,
            rozamientoAngular = rb.angularDamping,
            gravedad = rb.useGravity,
            interpolacion = rb.interpolation,
            deteccion = rb.collisionDetectionMode,
            restricciones = rb.constraints,
            alto = c != null ? c.bounds.size.y : 0.5f,
            centroLocal = c != null ? paquete.transform.InverseTransformPoint(c.bounds.center) : Vector3.zero,
        };

        // Sin Rigidbody propio, su collider pasa a ser parte del cuerpo del dron y choca con todo.
        Destroy(rb);

        paquetes.Add(paquete);
        RecolocarPaquetes();
        paquete.transform.SetParent(puntoGancho, true);

        AlCogerPaquete?.Invoke(paquete);
    }

    private void Soltar(GameObject paquete, bool conFisica)
    {
        paquete.transform.SetParent(null, true);

        // Volver a ponerle su Rigidbody con los valores que tenía.
        Rigidbody rb = paquete.GetComponent<Rigidbody>();
        if (rb == null)
            rb = paquete.AddComponent<Rigidbody>();

        if (datos.TryGetValue(paquete, out DatosFisica d))
        {
            rb.mass = d.masa;
            rb.linearDamping = d.rozamiento;
            rb.angularDamping = d.rozamientoAngular;
            rb.useGravity = d.gravedad;
            rb.interpolation = d.interpolacion;
            rb.collisionDetectionMode = d.deteccion;
            rb.constraints = d.restricciones;
            datos.Remove(paquete);
        }

        if (conFisica)
        {
            rb.isKinematic = false;
            // Sale con la velocidad que llevaba el dron, para que caiga de forma natural.
            if (rbDron != null)
                rb.linearVelocity = rbDron.linearVelocity;
            IgnorarChoquesConDron(paquete, true);
            StartCoroutine(VolverAChocarConDron(paquete));
        }
        else
        {
            rb.isKinematic = true;
        }

        RecolocarPaquetes();
        AlSoltarPaquete?.Invoke(paquete);
    }

    /// <summary>Cuelga los paquetes uno debajo de otro, el primero pegado al gancho.</summary>
    private void RecolocarPaquetes()
    {
        float bajada = 0f;
        foreach (GameObject paquete in paquetes)
        {
            datos.TryGetValue(paquete, out DatosFisica d);
            float alto = d.alto > 0f ? d.alto : 0.5f;

            Transform t = paquete.transform;
            t.rotation = puntoGancho.rotation;
            Vector3 centroDeseado = puntoGancho.position - puntoGancho.up * (bajada + alto * 0.5f);
            // El pivote del modelo puede no estar en el centro de la caja: lo compensamos.
            t.position = centroDeseado - t.TransformVector(d.centroLocal);

            bajada += alto + separacion;
        }
    }

    private void IgnorarChoquesConDron(GameObject paquete, bool ignorar)
    {
        foreach (Collider colPaquete in paquete.GetComponentsInChildren<Collider>())
            foreach (Collider colDron in collidersDron)
                if (colDron != null && colPaquete != null)
                    Physics.IgnoreCollision(colPaquete, colDron, ignorar);
    }

    private IEnumerator VolverAChocarConDron(GameObject paquete)
    {
        yield return new WaitForSeconds(tiempoSinChocarAlSoltar);
        if (paquete != null && !paquetes.Contains(paquete))
            IgnorarChoquesConDron(paquete, false);
    }

    private void OnDrawGizmosSelected()
    {
        // Esfera amarilla en la vista Scene: zona en la que se pueden coger paquetes.
        Transform punto = puntoGancho != null ? puntoGancho : transform;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(punto.position, radioAlcance);
    }
}
