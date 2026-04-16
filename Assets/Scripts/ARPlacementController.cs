using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Esta clase controla cómo se colocan objetos en la realidad aumentada y permite cambiar su apariencia al tocarlos.
/// </summary>
/// <remarks>
/// Cuando tocas la pantalla, puedes colocar modelos prefabricados en superficies reales detectadas por la cámara, y tocar un objeto ya colocado cambia su material para que se vea diferente.
/// </remarks>
public class ARPlacementController : MonoBehaviour
{
    /// <summary>
    /// Componente que ayuda a detectar superficies planas en el mundo real para colocar objetos.
    /// </summary>
    /// <remarks>
    /// Debes asignarlo en el Inspector desde el objeto XR Origin. Se usa para lanzar un rayo desde donde tocas y encontrar un lugar adecuado.
    /// </remarks>
    public ARRaycastManager raycastManager;

    /// <summary>
    /// Texto en pantalla que muestra instrucciones o mensajes al usuario.
    /// </summary>
    /// <remarks>
    /// Se actualiza según lo que esté pasando, como cuando colocar objetos o cómo interactuar con ellos.
    /// </remarks>
    public TextMeshProUGUI message;

    /// <summary>
    /// Lista de modelos prefabricados que se pueden colocar al tocar una superficie.
    /// </summary>
    /// <remarks>
    /// Los objetos cambian cada dos colocaciones para ofrecer variedad en lo que aparece.
    /// </remarks>
    public GameObject[] placementPrefabs;

    /// <summary>
    /// Material que se usa para restaurar la apariencia original del objeto.
    /// </summary>
    /// <remarks>
    /// Después de cambiar el material, este se aplica para volver al estado inicial.
    /// </remarks>
    public Material OriginalMaterial;

    /// <summary>
    /// Material alternativo que se aplica al tocar un objeto ya colocado.
    /// </summary>
    /// <remarks>
    /// Este material resalta el objeto para mostrar que ha sido seleccionado.
    /// </remarks>
    public Material ChangedMaterial;

    /// <summary>
    /// Lista que guarda los resultados de la detección de superficies para saber dónde colocar objetos.
    /// </summary>
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    /// <summary>
    /// Lista de objetos que se han colocado en la escena.
    /// </summary>
    /// <remarks>
    /// Se usa para borrar todos los objetos cuando se llega a un límite de colocaciones.
    /// </remarks>
    private List<GameObject> spawnObjectsInScene = new List<GameObject>();

    /// <summary>
    /// El último objeto que se ha colocado en la escena.
    /// </summary>
    private GameObject spawnedObject;

    /// <summary>
    /// Indica si el material actual del objeto tocado es el original o el cambiado.
    /// </summary>
    private bool isOriginalMaterial = true;

    /// <summary>
    /// Cuenta cuántos objetos se han colocado en total.
    /// </summary>
    private int counterSpawn;

    /// <summary>
    /// Índice que indica cuál prefab usar de la lista de placementPrefabs.
    /// </summary>
    private int prefabIndex = 0;

    /// <summary>
    /// Contador para cambiar el prefab cada dos colocaciones.
    /// </summary>
    private int prefabChangeCounter = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    /// <summary>
    /// Al iniciar la aplicación, muestra un mensaje inicial para guiar al usuario.
    /// </summary>
    void Start()
    {
        SetMessage("Presiona la pantalla");
    }

    // Update is called once per frame
    /// <summary>
    /// Cada frame, verifica si hay toques en pantalla y decide si colocar un nuevo objeto o cambiar el material de uno existente.
    /// </summary>
    void Update()
    {
        if (Touchscreen.current == null) return;
        var touch = Touchscreen.current.primaryTouch;

        // Si se detecta un toque nuevo, procesar interacción.

        if (touch.press.wasPressedThisFrame)
        {
            Vector2 touchPosition = touch.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(touchPosition);

            if (Physics.Raycast(ray, out RaycastHit physicsHit))
            {
                if (physicsHit.collider.gameObject.CompareTag("spawnObject"))
                {
                    isOriginalMaterial = !isOriginalMaterial;
                    ChangeMaterial(physicsHit.collider.gameObject);
                    return;
                }
            }

            // Si el toque está sobre una superficie AR válida, generar o reemplazar objetos.
            if (raycastManager.Raycast(touchPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = hits[0].pose;
                if (spawnedObject == null)
                {
                    SetMessage(string.Empty);
                }

                if (counterSpawn == 0) {
                    SetMessage("Toca el objeto para cambiar su material o un espacio vacio para colocar otro");
                }
                if (counterSpawn > 0) {
                    SetMessage(string.Empty);
                }

                if (counterSpawn >= 6)
                {
                    // Cuando se alcanzan 6 objetos, borrar todo y reiniciar el contador.
                    DestroyObject(spawnObjectsInScene);
                    counterSpawn = 0;
                    SetMessage("Presiona la pantalla");
                }
                else
                {
                    // Genera una instancia, o copia del prefab seleccionado, en la posición y rotación detectada por el raycast.
                    spawnedObject = Instantiate(placementPrefabs[prefabIndex], hitPose.position, hitPose.rotation);

                    // Agrega el objeto recién creado a la lista de objetos en la escena para poder gestionarlos posteriormente.
                    spawnObjectsInScene.Add(spawnedObject);

                    // Incrementa el contador total de objetos colocados.
                    // Este contador es lo que determina cuándo borrar todo y cuándo cambiar el prefab.
                    counterSpawn++;

                    // Esto incrementa el contador de cambio cada vez que se coloca un nuevo objeto, y cada dos colocaciones cambia al siguiente prefab en la lista.
                    prefabChangeCounter++;

                    // Si el contador de cambio es par (cada segundo incremento), pasa al siguiente prefab.
                    // Usa el operador módulo (%) para ciclar a través de la lista sin salir de los límites.
                    if (prefabChangeCounter % 2 == 0)
                    {
                        prefabIndex = (prefabIndex + 1) % placementPrefabs.Length;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Cambia el material del objeto tocado entre el original y el alternativo para resaltar la selección.
    /// </summary>
    /// <param name="obj">El objeto cuyo material se va a cambiar.</param>
    private void ChangeMaterial(GameObject obj)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer)
        {
            if (isOriginalMaterial)
            {
                renderer.material = OriginalMaterial;
            }
            else
            {
                renderer.material = ChangedMaterial;
            }
        }
    }

    /// <summary>
    /// Cambia el texto que se muestra en la pantalla para informar al usuario.
    /// </summary>
    /// <param name="NewMessage">El nuevo mensaje que se mostrará.</param>
    private void SetMessage(string NewMessage)
    {
        message.text = NewMessage;
    }

    /// <summary>
    /// Borra todos los objetos de la lista proporcionada y la vacía para limpiar la escena.
    /// </summary>
    /// <param name="objectList">La lista de objetos que se van a destruir.</param>
    private void DestroyObject(List<GameObject> objectList)
    {
        foreach (GameObject obj in objectList)
        {
            Destroy(obj);
        }
        objectList.Clear();
    }
}
