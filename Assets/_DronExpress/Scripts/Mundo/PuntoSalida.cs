using UnityEngine;

/// <summary>
/// Marca dónde aparece el dron al empezar cada ronda (normalmente junto al almacén).
/// Va en un objeto vacío. La flecha azul (eje Z) indica hacia dónde mira el dron al salir.
/// </summary>
public class PuntoSalida : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.6f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 2f);
    }
}
