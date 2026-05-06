using UnityEngine;

/// <summary>
/// Sistema de detección de impacto para las dianas del juego de AR.
/// Maneja la lógica de puntuación cuando un objeto lanzable toca el trigger,
/// y destruye el proyectil después de registrar los puntos.
/// </summary>
public class DIANE : MonoBehaviour
{
    /// <summary>
    /// Valor de puntos que otorga esta diana al ser golpeada.
    /// </summary>
    public int Puntos = 0;

    /// <summary>
    /// Detecta colisiones de trigger con objetos etiquetados como "Lanzable".
    /// Sincroniza la puntuación con el gestor de juego y destruye el proyectil.
    /// </summary>
    /// <param name="other">Collider del objeto que entra en contacto con el trigger.</param>
    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Lanzable"))
        {
            // Buscar el gestor del juego y registrar los puntos
            ElJuegoCambioHijitoDeFlynn juego = FindObjectOfType<ElJuegoCambioHijitoDeFlynn>();
            if (juego != null)
            {
                juego.IncrementarPuntos(Puntos);
            }
            
            // Limpiar el objeto después de procesar el impacto
            Destroy(other.gameObject);
        }
    }
}
