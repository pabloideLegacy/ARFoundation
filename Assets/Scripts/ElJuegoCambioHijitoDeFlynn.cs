using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gestor principal de la mecánica de disparo y puntuación del juego AR.
/// Genera proyectiles desde la posición de la cámara, maneja su física
/// y sincroniza la puntuación con la UI.
/// </summary>
public class ElJuegoCambioHijitoDeFlynn : MonoBehaviour
{
    #region Configuración

    [Header("Objeto Lanzable")]
    /// <summary>Prefab del proyectil que se instancia y lanza hacia el objetivo.</summary>
    public GameObject prefabLanzable;
    
    /// <summary>Desplazamiento local desde la cámara donde aparece el proyectil (actualmente sin usar).</summary>
    public Vector3 spawnOffset = new Vector3(0f, 0f, -0.4f);

    /// <summary>Magnitud de la velocidad inicial del proyectil (m/s).</summary>
    public float bulletForce = 10f;

    /// <summary>Referencia al elemento de texto que muestra la puntuación acumulada.</summary>
    public TextMeshProUGUI Counter;

    #endregion

    #region Estado Interno

    /// <summary>Referencia caché de la cámara AR principal para optimizar raycasts.</summary>
    private Camera arCamera;
    
    /// <summary>Referencia al proyectil actualmente activo en la escena.</summary>
    private GameObject actualLanzable;
    
    /// <summary>Acumulador de puntuación total desde el inicio de la ronda.</summary>
    private int currentCount = 0;

    #endregion

    /// <summary>
    /// Cachea la referencia a la cámara principal durante la inicialización.
    /// </summary>
    void Start()
    {
        arCamera = Camera.main;
    }

    /// <summary>
    /// Crea una nueva instancia del proyectil desde el centro de la pantalla
    /// con velocidad inicial dirigida en la dirección de visión de la cámara.
    /// Destruye cualquier proyectil anterior antes de crear uno nuevo.
    /// </summary>
    public void SpawnThrowable()
    {
        // Limpiar proyectil anterior si aún existe
        if (actualLanzable != null)
        {
            Destroy(actualLanzable);
        }

        // Generar rayo desde el centro de la pantalla (viewport: 0.5 = centro)
        Ray ray = arCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, -0.5f));

        // Usar el origen del rayo como punto de aparición del proyectil
        Vector3 spawnPosition = ray.origin;
        Debug.Log("Spawn Position: " + spawnPosition);

        // Instanciar el prefab sin rotación inicial
        actualLanzable = Instantiate(prefabLanzable, spawnPosition, Quaternion.identity);

        // Aplicar velocidad inicial en la dirección del rayo
        Rigidbody rb = actualLanzable.GetComponent<Rigidbody>();
        rb.linearVelocity = ray.direction * bulletForce;
    }

    /// <summary>
    /// Alias para crear un nuevo proyectil. Permite reutilizar el mismo proyectil
    /// múltiples veces durante una partida sin necesidad de resetear.
    /// </summary>
    public void RespawnThrowable()
    {
        SpawnThrowable();
    }

    /// <summary>
    /// Elimina el proyectil actual de la escena y limpia la referencia.
    /// Se utiliza cuando se resetea la escena o se destruyen todos los objetos.
    /// </summary>
    public void DestroyThrowable()
    {
        if (actualLanzable != null)
        {
            Destroy(actualLanzable);
            actualLanzable = null;
        }
    }

    /// <summary>
    /// Suma puntos a la puntuación total y actualiza el texto de UI.
    /// Se llama desde las dianas cuando detectan impactos válidos.
    /// </summary>
    /// <param name="puntos">Cantidad de puntos a sumar al contador.</param>
    public void IncrementarPuntos(int puntos)
    {
        currentCount += puntos;
        Counter.text = "Puntos: " + currentCount;
    }
}
