using UnityEngine;

/// <summary>
/// Cliente de Mixamo que espera su paquete.
/// Al recibirlo se gira hacia el dron y lanza la animación de celebración.
///
/// Va en el objeto raíz del personaje (el que tiene el Animator o lo tiene en un hijo).
/// El Animator Controller necesita un parámetro Trigger llamado "Celebrar".
/// </summary>
public class ClienteEntrega : MonoBehaviour
{
    [Tooltip("Animator del personaje. Si se deja vacío, se busca en los hijos.")]
    [SerializeField] private Animator animator;

    [Tooltip("Nombre del parámetro Trigger del Animator.")]
    [SerializeField] private string triggerCelebrar = "Celebrar";

    [Tooltip("Segundos que el cliente se queda mirando al dron.")]
    [SerializeField] private float segundosMirando = 3f;

    [Tooltip("Rapidez del giro hacia el dron.")]
    [SerializeField] private float velocidadGiro = 5f;

    private Transform mirarA;
    private float tiempoRestante;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator == null)
            Debug.LogWarning("ClienteEntrega: no hay Animator en el cliente.", this);
    }

    /// <summary>Lo llama PuntoEntrega al recibir el paquete.</summary>
    public void Celebrar(Transform dron)
    {
        if (animator != null)
            animator.SetTrigger(triggerCelebrar);

        mirarA = dron;
        tiempoRestante = segundosMirando;
    }

    private void Update()
    {
        if (mirarA == null || tiempoRestante <= 0f)
            return;

        tiempoRestante -= Time.deltaTime;

        // Girar solo en horizontal hacia el dron.
        Vector3 direccion = mirarA.position - transform.position;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.01f)
            return;

        Quaternion objetivo = Quaternion.LookRotation(direccion);
        transform.rotation = Quaternion.Slerp(transform.rotation, objetivo, velocidadGiro * Time.deltaTime);
    }
}
