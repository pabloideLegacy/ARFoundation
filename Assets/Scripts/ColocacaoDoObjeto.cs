using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gestor principal de colocación y control de objetos 3D en escenas AR.
/// Se encarga de detectar superficies planas, renderizar un indicador visual,
/// instanciar el modelo cuando el usuario lo solicita y reiniciar la escena.
/// </summary>
public class ColocacaoDoObjeto : MonoBehaviour
{
    #region Componentes AR

    [Header("Componentes AR")]
    /// <summary>Gestor de raycast para detectar planos y superficies AR.</summary>
    public ARRaycastManager raycastManager;
    
    /// <summary>Gestor de planos que detecta y rastrea superficies planas en tiempo real.</summary>
    public ARPlaneManager planeManager;

    #endregion

    #region Indicador Visual

    [Header("Indicador visual")]
    /// <summary>Prefab del indicador visual que muestra dónde se colocará el modelo.</summary>
    public GameObject indicadorPrefab;

    #endregion

    #region Modelos 3D

    [Header("Modelos 3D")]
    /// <summary>Prefab del modelo 3D principal que el usuario coloca en la escena.</summary>
    public GameObject modelo3D;

    #endregion

    #region Interfaz de Usuario

    [Header("UI")]
    /// <summary>Botón para confirmar la colocación del modelo en la posición indicada.</summary>
    public GameObject botonColocar;
    
    /// <summary>Botón para reiniciar la escena y permitir una nueva colocación.</summary>
    public GameObject botonReset;
    
    /// <summary>Botón para disparar/lanzar el proyectil hacia el objetivo.</summary>
    public GameObject btnDiDispara;
    
    /// <summary>Contenedor del sistema de diana que se activa tras colocar el modelo.</summary>
    public GameObject myDiane;
    
    /// <summary>Texto de UI que muestra la puntuación acumulada.</summary>
    public TextMeshProUGUI Counter;
    
    /// <summary>Texto que guía al usuario a través del flujo de la experiencia AR.</summary>
    public TextMeshProUGUI InstruccionesText;




    #endregion

    #region Campos públicos - Gestor del juego

    [Header("GameManager")]
    public ElJuegoCambioHijitoDeFlynn gameManager;

    #endregion

    #region Estado Interno

    /// <summary>Instancia del indicador visual clonado del prefab.</summary>
    private GameObject Indicador;
    
    /// <summary>Instancia del modelo 3D colocado en la escena.</summary>
    private GameObject Modelo;
    
    /// <summary>Buffer reutilizable para almacenar resultados de raycast.</summary>
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();
    
    /// <summary>Bandera que indica si se han detectado superficies planas válidas.</summary>
    private bool PlanosDetectados = false;
    
    /// <summary>Bandera que previene modificaciones una vez que el modelo está colocado.</summary>
    private bool ModeloColocado = false;

    #endregion

    /// <summary>
    /// Inicializa la escena AR: crea el indicador visual, configura la UI inicial
    /// y se suscribe a eventos de detección de planos.
    /// </summary>
    void Start()
    {
        Indicador = Instantiate(indicadorPrefab);
        Indicador.SetActive(false);
        btnDiDispara.SetActive(false);
        myDiane.SetActive(false);
        InstruccionesText.text = "Busca una superficie plana para colocar el modelo.";
        Counter.gameObject.SetActive(false);
        botonReset.SetActive(true);
        planeManager.planesChanged += OnPlanesChanged;
    }

    /// <summary>
    /// Callback que se ejecuta cuando ARFoundation detecta cambios en los planos.
    /// Marca cuando se encuentran superficies válidas para la colocación.
    /// </summary>
    void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        if(args.added.Count > 0)
        {
            PlanosDetectados = true;
        }
    }

    /// <summary>
    /// Actualiza cada frame la posición y rotación del indicador visual
    /// basándose en el raycast desde el centro de la pantalla.
    /// Se detiene una vez que el modelo ha sido colocado.
    /// </summary>
    void Update()
    {
        if (ModeloColocado) return;
        if (!PlanosDetectados) return;

        // Raycast desde el centro de pantalla para detectar planos
        Vector2 screenCenter = new Vector2(Screen.width / 2, Screen.height / 2);

        if (raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            // Posicionar el indicador en la intersección detectada
            Pose hitPose = hits[0].pose;
            Indicador.SetActive(true);
            Indicador.transform.SetPositionAndRotation(hitPose.position, hitPose.rotation);
            // Mantener solo la rotación en el eje Y para que el indicador esté siempre horizontal
            Indicador.transform.rotation = Quaternion.Euler(0f, hitPose.rotation.eulerAngles.y, 0f);
        }
        else
        {
            Indicador.SetActive(false);
        }
    }

    /// <summary>
    /// Instancia el modelo 3D en la posición del indicador y transiciona
    /// la UI del estado de búsqueda al estado de juego activo.
    /// </summary>
    public void PlaceModel()
    {
        if (!Indicador.activeSelf) return;

        Vector3 spawnPos = Indicador.transform.position;
        // Rotación inicial del modelo ajustada al eje Y
        Quaternion spawnRot = Quaternion.Euler(0f, 90f, 0f);

        Modelo = Instantiate(modelo3D, spawnPos, spawnRot);
        Indicador.SetActive(false);

        ModeloColocado = true;

        // Actualizar visibilidad de botones y UI
        if (botonColocar != null) botonColocar.SetActive(false);
        if (botonReset != null) botonReset.SetActive(true);
        if (btnDiDispara != null) btnDiDispara.SetActive(true);
        if (myDiane != null) myDiane.SetActive(true);
        if (Counter != null) Counter.gameObject.SetActive(true);
        if (InstruccionesText != null) InstruccionesText.text = "¡Modelo colocado! Ahora lanza los objetos hacia el objetivo.";
    }

    /// <summary>
    /// Restaura la escena al estado inicial: elimina el modelo colocado,
    /// reactiva la detección de planos y resetea todos los elementos de UI.
    /// </summary>
    public void ResetScene()
    {
        // Limpiar modelo y proyectil activo
        if (Modelo != null)
        {
            Destroy(Modelo);
            Modelo = null;
        }

        if (gameManager != null)
        {
            gameManager.DestroyThrowable();
        }

        // Reactivar la detección de planos
        planeManager.enabled = true;
        planeManager.planesChanged += OnPlanesChanged;

        foreach (var plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(true);
        }

        // Restaurar estado interno y UI
        PlanosDetectados = true;
        ModeloColocado = false;
        Indicador.SetActive(true);
        InstruccionesText.text = "Busca una superficie plana para colocar el modelo.";

        if (botonColocar != null) botonColocar.SetActive(true);
        if (botonReset != null) botonReset.SetActive(false);
        if (btnDiDispara != null) btnDiDispara.SetActive(false);
        if (myDiane != null) myDiane.SetActive(false);
    }

    /// <summary>
    /// Limpia la suscripción a eventos al destruir el objeto.
    /// </summary>
    private void OnDestroy()
    {
        planeManager.planesChanged -= OnPlanesChanged;
    }
}
