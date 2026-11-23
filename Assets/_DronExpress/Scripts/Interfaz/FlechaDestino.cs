using UnityEngine;

/// <summary>
/// Flecha 3D que flota encima del dron y apunta a donde hay que ir:
///   - sin paquete → al almacén
///   - con paquete → al punto de entrega activo
///
/// Va en un objeto vacío "Flecha" en la escena (NO dentro del dron).
/// El modelo de la flecha es un hijo, que apunta hacia su eje Z (azul).
/// </summary>
public class FlechaDestino : MonoBehaviour
{
    [Tooltip("Hijo con el modelo de la flecha (se oculta cuando no hay a dónde apuntar).")]
    [SerializeField] private GameObject modelo;

    [Tooltip("Altura sobre el dron.")]
    [SerializeField] private float alturaSobreDron = 2f;

    [Tooltip("Suavizado del giro.")]
    [SerializeField] private float suavizado = 8f;

    private void LateUpdate()
    {
        GestorPartida gestor = GestorPartida.Instancia;
        bool hayObjetivo = gestor != null && gestor.Dron != null
                           && gestor.EstadoActual == GestorPartida.Estado.Jugando;

        Vector3 objetivo = Vector3.zero;
        if (hayObjetivo)
            hayObjetivo = BuscarObjetivo(gestor, out objetivo);

        if (modelo != null && modelo.activeSelf != hayObjetivo)
            modelo.SetActive(hayObjetivo);

        if (!hayObjetivo)
            return;

        // Seguir al dron.
        transform.position = gestor.Dron.transform.position + Vector3.up * alturaSobreDron;

        // Apuntar al objetivo solo en horizontal.
        Vector3 direccion = objetivo - transform.position;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.01f)
            return;

        Quaternion giro = Quaternion.LookRotation(direccion);
        transform.rotation = Quaternion.Slerp(transform.rotation, giro, suavizado * Time.deltaTime);
    }

    private static bool BuscarObjetivo(GestorPartida gestor, out Vector3 objetivo)
    {
        bool llevaPaquete = gestor.Gancho != null && gestor.Gancho.Paquetes.Count > 0;

        if (llevaPaquete && gestor.Destino != null)
        {
            objetivo = gestor.Destino.Posicion;
            return true;
        }
        if (!llevaPaquete && gestor.Almacen != null)
        {
            objetivo = gestor.Almacen.Posicion;
            return true;
        }

        objetivo = Vector3.zero;
        return false;
    }
}
