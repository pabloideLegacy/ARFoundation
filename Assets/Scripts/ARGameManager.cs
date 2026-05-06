using UnityEngine;

/// <summary>
/// Administrador principal del juego de realidad aumentada.
///
/// Se encarga de crear, destruir y manejar los objetos lanzables durante el juego.
/// Cuando el jugador golpea el objetivo, este manager crea un nuevo objeto para que
/// siga jugando.
/// </summary>
/// <remarks>
/// Este script actúa como intermediario entre el sistema de AR, los objetos lanzables
/// y el objetivo que hay que golpear.
/// </remarks>
public class ARGameManager : MonoBehaviour
{
    #region Configuración pública

    /// <summary>
    /// El modelo 3D que será instanciado (creado) como objeto lanzable.
    ///
    /// Este es un prefab, es decir, una plantilla que se puede copiar
    /// tantas veces como sea necesario durante el juego.
    /// </summary>
    [Header("Objeto Lanzable")]
    public GameObject prefabLanzable;

    /// <summary>
    /// Ajuste de posición para crear el objeto lanzable en la ubicación correcta.
    ///
    /// El valor predeterminado (0, 0, -0.4) significa:
    /// - 0 píxeles a la izquierda o derecha
    /// - 0 píxeles arriba o abajo
    /// - 0.4 unidades hacia atrás (para que salga frente a la cámara, no dentro de ella)
    /// </summary>
    /// <remarks>
    /// Si el objeto aparece en el lugar equivocado, ajusta estos valores.
    /// Números negativos en Z ponen el objeto MÁS lejos de la cámara.
    /// </remarks>
    public Vector3 spawnOffset = new Vector3(0f, 0f, -0.4f);

    #endregion

    #region Referencias privadas

    /// <summary>
    /// La cámara del dispositivo que muestra la realidad aumentada.
    ///
    /// La usamos para saber de dónde crear los nuevos objetos lanzables
    /// (siempre aparecen frente a la cámara).
    /// </summary>
    private Camera arCamera;

    /// <summary>
    /// Referencia al objeto lanzable que está actualmente en la escena.
    ///
    /// Cuando creamos uno nuevo, primero eliminamos el anterior si existe.
    /// </summary>
    private GameObject actualLanzable;

    #endregion

    /// <summary>
    /// Se ejecuta una sola vez cuando el juego comienza.
    ///
    /// Obtiene una referencia a la cámara principal del dispositivo.
    /// </summary>
    /// <remarks>
    /// Camera.main es una forma especial de decir "obtén la cámara que está etiquetada como la principal".
    /// </remarks>
    void Start()
    {
        // Obtener la cámara principal (la que muestra la realidad aumentada)
        arCamera = Camera.main;
    }

    /// <summary>
    /// Se ejecuta cada frame.
    ///
    /// Actualmente no hace nada, pero está disponible si necesitamos
    /// lógica que deba ejecutarse constantemente.
    /// </summary>
    void Update()
    {
        // Por ahora, este método está vacío.
        // Se puede llenar en el futuro si necesitamos lógica continua.
    }

    /// <summary>
    /// Crea un nuevo objeto lanzable en la escena.
    ///
    /// Si ya existe un objeto lanzable anterior, lo elimina primero.
    /// El nuevo objeto aparece frente a la cámara y está listo para ser lanzado.
    /// </summary>
    /// <remarks>
    /// Este método es llamado:
    /// - Cuando el usuario coloca el modelo principal (para crear el primer objeto)
    /// - Después de cada vez que el jugador golpea el objetivo
    /// </remarks>
    /// <example>
    /// Uso típico:
    /// gameManager.SpawnThrowable();
    /// </example>
    public void SpawnThrowable()
    {
        // Si ya existe un objeto lanzable anterior
        if (actualLanzable != null)
        {
            // Eliminarlo de la escena para evitar desorden
            // y ahorrar recursos de memoria
            Destroy(actualLanzable);
        }

        // Calcular la posición donde aparecerá el nuevo objeto
        // Partimos de la posición de la cámara
        // y sumamos el offset para desplazarlo frente a ella
        Vector3 spawnPosition = arCamera.transform.position
                                + arCamera.transform.TransformDirection(spawnOffset);

        // Crear una copia (instancia) del prefab en esa posición
        // Quaternion.identity significa "sin rotación" (rotación por defecto)
        // El último parámetro (arCamera.transform) hace que el objeto sea "hijo" de la cámara
        // Esto significa que se moverá junto con la cámara
        actualLanzable = Instantiate(prefabLanzable, spawnPosition, Quaternion.identity, arCamera.transform);
    }

    /// <summary>
    /// Crea un nuevo objeto lanzable (es un atajo para SpawnThrowable).
    ///
    /// Se usa cuando el objetivo es golpeado y queremos que el jugador
    /// pueda lanzar otro objeto inmediatamente.
    /// </summary>
    /// <remarks>
    /// Este método simplemente llama a SpawnThrowable().
    /// Existe porque algunos sistemas (como el Objetivo) lo llaman específicamente.
    /// </remarks>
    public void RespawnThrowable()
    {
        // Crear un nuevo objeto lanzable
        SpawnThrowable();
    }

    /// <summary>
    /// Elimina el objeto lanzable actual de la escena.
    ///
    /// Se usa cuando el usuario quiere reiniciar el juego o resetear la escena.
    /// Después de esto, no hay objeto para lanzar hasta que se cree uno nuevo.
    /// </summary>
    /// <remarks>
    /// Este método es seguro: verifica que el objeto exista antes de intentar eliminarlo.
    /// Después de eliminarlo, establece la variable a null para marcar que no hay objeto.
    /// </remarks>
    public void DestroyThrowable()
    {
        // Si existe un objeto lanzable actualmente
        if (actualLanzable != null)
        {
            // Eliminarlo de la escena
            Destroy(actualLanzable);

            // Marcar que ya no hay objeto (establecer a null)
            // Esto evita errores si alguien intenta eliminar el mismo objeto dos veces
            actualLanzable = null;
        }
    }
}
