using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

/// <summary>
/// Gestor de colocación de objetos 3D en AR (Realidad Aumentada).
///
/// Esta clase controla toda la lógica para detectar superficies planas (como pisos o mesas)
/// a través de la cámara del dispositivo, mostrar un indicador visual en los lugares donde
/// el usuario puede colocar un modelo 3D, y manejar la instanciación del objeto cuando
/// el usuario lo requiera.
/// </summary>
/// <remarks>
/// Funciona como intermediario entre el sistema de AR Foundation y el resto del juego.
/// Requiere que el dispositivo tenga habilitada la detección de planos para funcionar correctamente.
/// </remarks>
public class ARPlacementObject : MonoBehaviour
{
    #region Campos públicos - Componentes AR

    /// <summary>
    /// Gestor de raycasts de AR. Se utiliza para detectar dónde en el mundo real
    /// el usuario está apuntando con la cámara del dispositivo.
    /// </summary>
    /// <remarks>
    /// Un raycast es un "rayo invisible" que lanza desde la cámara para detectar
    /// objetos o superficies en la escena.
    /// </remarks>
    [Header("Componentes AR")]
    public ARRaycastManager raycastManager;

    /// <summary>
    /// Gestor de detección de planos en AR. Detecta automáticamente superficies planas
    /// en el mundo real (como pisos, paredes, mesas) y crea representaciones virtuales de ellas.
    /// </summary>
    public ARPlaneManager planeManager;

    #endregion

    #region Campos públicos - Indicador visual

    /// <summary>
    /// Prefab del indicador visual que muestra dónde se colocará el modelo 3D.
    /// Se instancia una única vez al iniciar el script y se activa/desactiva según sea necesario.
    /// </summary>
    /// <remarks>
    /// Un prefab es una plantilla reutilizable de un GameObject que puede contener
    /// componentes, scripts y configuraciones predefinidas.
    /// </remarks>
    [Header("Indicador visual")]
    public GameObject indicadorPrefab;

    #endregion

    #region Campos públicos - Modelos 3D

    /// <summary>
    /// Prefab del modelo 3D que será colocado en la escena cuando el usuario lo solicite.
    /// Se instancia cuando el usuario toca el botón de colocación.
    /// </summary>
    /// <remarks>
    /// Este es el objeto principal que el usuario verá y con el que interactuará en la escena de AR.
    /// </remarks>
    [Header("Modelos 3D")]
    public GameObject modelo3D;

    #endregion

    #region Campos públicos - Interfaz de usuario (UI)

    /// <summary>
    /// Botón principal que el usuario presiona para colocar el modelo 3D en la escena.
    /// Se desactiva automáticamente después de colocar el modelo.
    /// </summary>
    [Header("UI")]
    public GameObject botonColocar;

    /// <summary>
    /// Botón de reinicio que permite al usuario resetear la escena y volver a colocar un nuevo modelo.
    /// Se activa después de colocar el modelo y se desactiva al reiniciar.
    /// </summary>
    public GameObject botonReset;

    #endregion

    #region Campos públicos - Gestor del juego

    /// <summary>
    /// Referencia al gestor general del juego de AR. Se utiliza para comunicar eventos
    /// importantes como cuando se ha colocado el modelo 3D.
    /// </summary>
    /// <remarks>
    /// Este componente actúa como intermediario para coordinar acciones entre
    /// diferentes partes del sistema de juego.
    /// </remarks>
    [Header("GameManager")]
    public ARGameManager gameManager;

    #endregion

    #region Campos privados

    /// <summary>
    /// Instancia del indicador visual creada durante el inicio.
    /// Se reutiliza durante toda la ejecución del script en lugar de crear y destruir instancias constantemente.
    /// </summary>
    /// <value>
    /// Contiene el GameObject del indicador, o null si no se ha instanciado aún.
    /// </value>
    private GameObject Indicador;

    /// <summary>
    /// Instancia del modelo 3D que ha sido colocado en la escena.
    /// Se crea cuando el usuario presiona el botón de colocación.
    /// </summary>
    /// <value>
    /// Contiene el GameObject del modelo colocado, o null si no se ha colocado ninguno todavía.
    /// </value>
    private GameObject Modelo;

    /// <summary>
    /// Lista que almacena los resultados de los raycasts. Se reutiliza cada frame
    /// para evitar crear nuevas listas constantemente (optimización de memoria).
    /// </summary>
    /// <remarks>
    /// Cuando un raycast detecta una colisión, la información se almacena aquí.
    /// </remarks>
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    /// <summary>
    /// Bandera (true/false) que indica si el sistema ha detectado al menos un plano en la escena.
    /// Se utiliza para saber si el usuario puede colocar el modelo.
    /// </summary>
    /// <value>
    /// true si se han detectado planos, false en caso contrario.
    /// </value>
    private bool PlanosDetectados = false;

    /// <summary>
    /// Bandera (true/false) que indica si el usuario ya ha colocado un modelo en la escena.
    /// Se utiliza para evitar que se coloque más de un modelo a la vez.
    /// </summary>
    /// <value>
    /// true si se ha colocado un modelo, false en caso contrario.
    /// </value>
    private bool ModeloColocado = false;

    #endregion

    /// <summary>
    /// Se ejecuta una sola vez cuando el script se inicializa, antes del primer Update.
    ///
    /// Realiza las siguientes acciones:
    /// 1. Crea una instancia del indicador visual (pero lo mantiene invisible)
    /// 2. Se suscribe al evento de cambio de planos para saber cuándo el sistema detecta nuevas superficies
    /// </summary>
    /// <remarks>
    /// Este es un método especial de Unity que forma parte del ciclo de vida de un MonoBehaviour.
    /// </remarks>
    void Start()
    {
        // Crear una copia del indicador prefab y almacenarla en la variable Indicador
        Indicador = Instantiate(indicadorPrefab);

        // Desactivar el indicador visualmente hasta que se detecte una superficie válida
        Indicador.SetActive(false);

        // Registrar este script para que escuche cuando cambien los planos detectados
        planeManager.planesChanged += OnPlanesChanged;
    }

    /// <summary>
    /// Se invoca automáticamente cada vez que el sistema de AR detecta cambios en los planos
    /// (cuando se detectan nuevas superficies planas).
    /// </summary>
    /// <param name="args">
    /// Contiene información sobre qué planos fueron añadidos, actualizados o eliminados.
    /// El campo 'added' contiene la lista de nuevos planos detectados.
    /// </param>
    /// <remarks>
    /// Este método actúa como un "oyente" o "listener" de eventos. Cuando algo cambia en la detección de planos,
    /// este método se ejecuta automáticamente.
    /// </remarks>
    void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        // Si se agregaron nuevos planos (nuevas superficies detectadas)
        if(args.added.Count > 0)
        {
            // Marcar que ya se detectaron planos para poder proceder con la colocación
            PlanosDetectados = true;
        }
    }

    /// <summary>
    /// Lo que hace:
    /// 1. Verifica si se puede colocar un modelo (si no se ha colocado uno y se detectaron planos)
    /// 2. Realiza un raycast desde el centro de la pantalla para detectar superficies
    /// 3. Muestra el indicador en la posición donde se detectó una superficie válida
    /// 4. Oculta el indicador si no se detecta ninguna superficie
    /// </summary>
    /// <remarks>
    /// Este es un método especial de Unity que se ejecuta continuamente durante el juego.
    /// Se detiene automáticamente cuando ModeloColocado es true (cuando ya se ha colocado el modelo).
    /// </remarks>
    void Update()
    {
        // Si ya se colocó un modelo, no hacer nada más (salir del método)
        if (ModeloColocado) return;

        // Si no se han detectado planos aún, no hacer nada (salir del método)
        if (!PlanosDetectados) return;

        // Calcular las coordenadas del centro de la pantalla del dispositivo
        // Screen.width = ancho total de la pantalla en píxeles
        // Screen.height = alto total de la pantalla en píxeles
        // Dividir entre 2 para obtener el centro
        Vector2 screenCenter = new Vector2(Screen.width / 2, Screen.height / 2);

        // Lanzar un raycast desde el centro de la pantalla para detectar planos
        // Si detecta una superficie válida, los resultados se guardan en la lista 'hits'
        if (raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            // Obtener la posición y rotación del punto donde el raycast impactó con una superficie
            Pose hitPose = hits[0].pose;

            // Mostrar el indicador visual
            Indicador.SetActive(true);

            // Posicionar el indicador en el mismo lugar donde detectamos la superficie
            // y orientarlo con la misma rotación
            Indicador.transform.SetPositionAndRotation(hitPose.position, hitPose.rotation);

            // Ajustar la rotación para que el indicador se vea mejor
            // 90 grados en el eje X para "acostarlo" en la superficie
            // Mantener la rotación Y (de izquierda a derecha) igual al impacto
            Indicador.transform.rotation = Quaternion.Euler(0f, hitPose.rotation.eulerAngles.y, 0f);
        }
        else
        {
            // Si no se detectó una superficie válida, ocultar el indicador
            Indicador.SetActive(false);
        }
    }

    /// <summary>
    /// Coloca el modelo 3D en la posición donde se muestra el indicador.
    ///
    /// Lo que hace es:
    /// 1. Verifica que el indicador esté visible (que haya una superficie válida)
    /// 2. Crea una instancia del modelo 3D en esa posición
    /// 3. Oculta el indicador y los planos detectados
    /// 4. Actualiza el estado del juego (oculta botón, muestra botón de reinicio)
    /// 5. Notifica al GameManager para que inicie la lógica del juego
    /// </summary>
    /// <remarks>
    /// Este método es llamado típicamente cuando el usuario presiona el botón de "Colocar" en la interfaz.
    /// Es un método público, lo que significa que puede ser llamado desde otros scripts.
    /// </remarks>
    /// <example>
    /// Ejemplo de uso (generalmente desde un evento de botón):
    /// arPlacementObject.PlaceModel();
    /// </example>
    public void PlaceModel()
    {
        // Si el indicador no está visible, no se puede colocar el modelo
        // Salir del método sin hacer nada
        if (!Indicador.activeSelf) return;

        // Obtener la posición actual del indicador (donde detectamos la superficie)
        Vector3 spawnPos = Indicador.transform.position;

        // Definir la rotación del modelo: 180 grados en el eje Y (girado 180 grados)
        // Esto asegura que el modelo mire hacia el usuario
        Quaternion spawnRot = Quaternion.Euler(0f, 180f, 0f);

        // Crear una copia del modelo 3D en la posición y rotación especificadas
        Modelo = Instantiate(modelo3D, spawnPos, spawnRot);

        // Ocultar el indicador visual ya que el modelo ha sido colocado
        Indicador.SetActive(false);

        // Nota: La siguiente línea está comentada porque actualmente los planos NO se ocultan
        // //DesactivarPlanos();

        // Marcar que se ha colocado el modelo para evitar que se coloque otro
        ModeloColocado = true;

        // Desactivar el botón de colocación ya que el modelo ya está en la escena
        if (botonColocar != null) botonColocar.SetActive(false);

        // Notificar al GameManager para que cree los objetos lanzables (objetos con los que jugará el usuario)
        if (gameManager != null) gameManager.SpawnThrowable();

        // Activar el botón de reinicio para que el usuario pueda resetear el juego
        if (botonReset != null) botonReset.SetActive(true);
    }

    /// <summary>
    /// Desactiva (oculta) todos los planos detectados visualmente.
    ///
    /// Lo que hace es:
    /// 1. Itera a través de todos los planos que el ARPlaneManager está rastreando
    /// 2. Oculta visualmente cada plano
    /// 3. Desactiva completamente el ARPlaneManager
    /// </summary>
    /// <remarks>
    /// Esta función es útil cuando queremos que los planos no sean visibles en la escena
    /// pero aún queremos mantener su información de rastreo.
    /// Actualmente no se está utilizando en el flujo principal del código (está comentada).
    /// </remarks>
    private void DesactivarPlanos()
    {
        // Iterar a través de todos los planos detectados
        foreach (var plane in planeManager.trackables)
        {
            // Desactivar visualmente cada plano (ya no se dibuja en pantalla)
            plane.gameObject.SetActive(false);
        }

        // Desactivar completamente el ARPlaneManager para dejar de detectar nuevos planos
        planeManager.enabled = false;
    }

    /// <summary>
    /// Se ejecuta automáticamente cuando este script o el GameObject que lo contiene es destruido.
    ///
    /// Realiza limpieza necesaria:
    /// 1. Se desuscribe del evento de cambio de planos para evitar memory leaks
    /// </summary>
    /// <remarks>
    /// Memory leak significa que la memoria no se libera correctamente. Al desuscribirse del evento,
    /// nos aseguramos de que el sistema no intente llamar a un método que ya no existe.
    /// Este es un método especial de Unity que forma parte del ciclo de vida de un MonoBehaviour.
    /// </remarks>
    private void OnDestroy()
    {
        // Dejar de escuchar el evento de cambio de planos
        // Esto es importante para evitar errores si el script se destruye mientras el sistema
        // intenta notificar de cambios en los planos
        planeManager.planesChanged -= OnPlanesChanged;
    }

    /// <summary>
    /// Reinicia completamente la escena para permitir que el usuario coloque otro modelo 3D.
    ///
    /// Lo que hace es:
    /// 1. Destruye el modelo 3D que fue colocado
    /// 2. Reactiva el sistema de detección de planos
    /// 3. Muestra todos los planos detectados nuevamente
    /// 4. Restablece el indicador visual
    /// 5. Actualiza la interfaz de usuario (botones)
    /// 6. Notifica al GameManager para realizar limpiezas necesarias
    /// </summary>
    /// <remarks>
    /// Este método es llamado típicamente cuando el usuario presiona el botón de "Reiniciar".
    /// Devuelve la escena a un estado similar al inicial pero sin perder la información de planos detectados.
    /// </remarks>
    /// <example>
    /// Ejemplo de uso (generalmente desde un evento de botón):
    /// arPlacementObject.ResetScene();
    /// </example>
    public void ResetScene()
    {
        // Si existe un modelo colocado
        if (Modelo != null)
        {
            // Desconozco que va aquí, pero lo dejo por si acaso
            Destroy(Modelo);
            Modelo = null; // Limpiar la referencia al modelo para evitar confusiones
        
           
        }

        // Si existe un GameManager
        if (gameManager != null)
        {
            // Destruye objetos lanzables que el GameManager haya creado para limpiar la escena

            gameManager.DestroyThrowable();
        }

        // Reactivar el ARPlaneManager para que vuelva a detectar y mostrar planos
        planeManager.enabled = true;

        // Registrarse nuevamente al evento de cambio de planos
        planeManager.planesChanged += OnPlanesChanged;

        // Recorrer todos los planos rastreados
        foreach (var plane in planeManager.trackables)
        {
            // Mostrar visualmente cada plano nuevamente
            plane.gameObject.SetActive(true);
        }

        // Restablecer las banderas de estado
        PlanosDetectados = true;           // Marcar que se conocen planos (ya fueron detectados antes)
        ModeloColocado = false;             // Marcar que el modelo ha sido removido

        // Mostrar el indicador nuevamente para que el usuario pueda colocar un nuevo modelo
        Indicador.SetActive(true);

        // Actualizar la interfaz de usuario
        if (botonColocar != null) botonColocar.SetActive(true);              // Mostrar el botón de colocación
        if (botonReset != null) botonReset.SetActive(false);   // Ocultar el botón de reinicio
    }
}
