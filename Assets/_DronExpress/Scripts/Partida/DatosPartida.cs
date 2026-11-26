using UnityEngine;

/// <summary>
/// Datos que duran toda la partida (entre rondas y al cambiar de escena):
/// monedas, ronda actual y nivel de cada mejora del taller.
///
/// Es una clase ESTÁTICA: no se pone en ningún objeto. Cualquier script la usa así:
///   DatosPartida.Monedas += 20;
///   DatosPartida.Comprar(DatosPartida.Mejora.Velocidad);
/// </summary>
public static class DatosPartida
{
    /// <summary>Las tres mejoras del taller.</summary>
    public enum Mejora { Velocidad = 0, Bateria = 1, Capacidad = 2 }

    /// <summary>Cada mejora tiene los niveles 0, 1 y 2.</summary>
    public const int NivelMaximo = 2;

    // Monedas que cuesta pasar al nivel 1 y al nivel 2.
    private static readonly int[] costes = { 30, 60 };

    // Efecto de cada nivel (posición 0 = sin mejorar).
    private static readonly float[] multVelocidad = { 1f, 1.25f, 1.5f };   // +25 % y +50 %
    private static readonly float[] multBateria = { 1f, 1.3f, 1.6f };      // +30 % y +60 %
    private static readonly int[] capacidad = { 1, 2, 3 };                 // paquetes a la vez

    private static readonly int[] niveles = new int[3];

    /// <summary>Monedas que tiene el jugador.</summary>
    public static int Monedas { get; set; }

    /// <summary>Ronda actual: 0 = primera ronda, 1 = segunda...</summary>
    public static int Ronda { get; set; }

    /// <summary>True cuando ya hay una partida empezada (para no perder la ronda al cambiar de escena).</summary>
    public static bool EnCurso { get; set; }

    public static int Nivel(Mejora m) => niveles[(int)m];
    public static bool EsMaximo(Mejora m) => niveles[(int)m] >= NivelMaximo;

    /// <summary>Monedas que cuesta el siguiente nivel (0 si ya está al máximo).</summary>
    public static int Coste(Mejora m) => EsMaximo(m) ? 0 : costes[niveles[(int)m]];

    public static bool PuedeComprar(Mejora m) => !EsMaximo(m) && Monedas >= Coste(m);

    /// <summary>Compra un nivel de la mejora. Devuelve false si no hay monedas o ya está al máximo.</summary>
    public static bool Comprar(Mejora m)
    {
        if (!PuedeComprar(m))
            return false;

        Monedas -= Coste(m);
        niveles[(int)m]++;
        return true;
    }

    public static float MultiplicadorVelocidad => multVelocidad[Nivel(Mejora.Velocidad)];
    public static float MultiplicadorBateria => multBateria[Nivel(Mejora.Bateria)];
    public static int CapacidadPaquetes => capacidad[Nivel(Mejora.Capacidad)];

    /// <summary>Deja todo como al empezar una partida nueva.</summary>
    public static void Reiniciar()
    {
        Monedas = 0;
        Ronda = 0;
        EnCurso = false;
        for (int i = 0; i < niveles.Length; i++)
            niveles[i] = 0;
    }

    // Unity lo llama solo al darle a Play: así cada prueba empieza de cero.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void AlArrancar()
    {
        Reiniciar();
    }
}
