using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Controla un objeto que el jugador puede lanzar en la escena de realidad aumentada.
///
/// El usuario desliza su dedo en la pantalla (swipe) para lanzar el objeto. La dirección
/// y fuerza del lanzamiento se calculan en función de cómo desliza el dedo.
/// </summary>
/// <remarks>
/// Este script necesita:
/// - Un componente Rigidbody para la física
/// - Una cámara AR (Camera.main)
/// - Un ARRaycastManager para detectar superficies
///
/// El objeto se mueve usando la física de Unity (gravedad, colisiones, etc.)
/// después de que el usuario lo lanza.
/// </remarks>
public class ObjetoLanzable : MonoBehaviour
{
    #region Configuración de lanzamiento

    /// <summary>
    /// Cuánto se multiplica la fuerza del lanzamiento para hacerlo más fuerte o más débil.
    ///
    /// Valores más altos = lanzamientos más fuertes.
    /// Por ejemplo, si el usuario hace un gesto pequeño, se multiplica por este número.
    /// </summary>
    [Header("Configuración de lanzamiento")]
    public float fuerzaLanzamientoMultiplicador = 10f;

    /// <summary>
    /// Distancia mínima que el usuario debe deslizar para que se considere un lanzamiento válido.
    ///
    /// Si desliza menos que esto, el lanzamiento se ignora.
    /// Se mide en píxeles de la pantalla.
    /// </summary>
    public float distanciaSwipMin = 50f;

    /// <summary>
    /// Distancia de separación desde el punto donde queremos lanzar.
    ///
    /// Se usa para calcular un punto intermedio si no detectamos una superficie.
    /// Esto evita que el objeto aparezca dentro de otras cosas.
    /// </summary>
    public float distanciaSeparacion = 0.5f;

    #endregion

    #region Referencias a componentes

    /// <summary>
    /// Sistema de física de Unity que permite que el objeto se mueva y caiga con gravedad.
    /// </summary>
    private Rigidbody rb;

    /// <summary>
    /// La cámara del dispositivo que muestra el mundo de realidad aumentada.
    /// La usamos para saber hacia dónde está viendo el usuario.
    /// </summary>
    private Camera arCamera;

    /// <summary>
    /// Herramienta de AR Foundation que detecta superficies planas en el mundo real.
    /// La usamos para saber si hay una mesa, piso, etc. donde apunta la cámara.
    /// </summary>
    private ARRaycastManager raycastManager;

    /// <summary>
    /// Lista que guarda los resultados cuando buscamos una superficie con raycast.
    /// La reutilizamos cada vez para no gastar memoria creando listas nuevas.
    /// </summary>
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    #endregion

    #region Control del toque en pantalla

    /// <summary>
    /// Indica si el usuario está en el proceso de deslizar su dedo en la pantalla.
    /// true = el dedo está tocando la pantalla
    /// false = el dedo no está tocando
    /// </summary>
    private bool isDragging = false;

    /// <summary>
    /// La posición donde el usuario comenzó a tocar la pantalla.
    /// Se guarda cuando el dedo toca por primera vez.
    /// </summary>
    private Vector2 touchEmpiezaPos;

    /// <summary>
    /// La posición donde el usuario terminó de tocar la pantalla.
    /// Se guarda cuando el dedo se levanta.
    /// </summary>
    private Vector2 touchTerminaPos;

    /// <summary>
    /// El momento en el que el usuario comenzó a tocar la pantalla.
    /// Se guarda para calcular qué tan rápido hizo el swipe.
    /// (Actualmente no se usa, pero está disponible para futuras mejoras)
    /// </summary>
    private float touchEmpiezaTiempo;

    #endregion

    #region Cálculos de movimiento (sin usar actualmente)

    /// <summary>
    /// Posición anterior del toque en pantalla.
    /// Se usa para calcular la dirección en la que se mueve el dedo.
    /// (Actualmente no se usa, pero está disponible para futuras mejoras)
    /// </summary>
    private Vector2 prevPosicionToque;

    /// <summary>
    /// Posición anterior del objeto en el mundo 3D.
    /// Se usa para calcular la velocidad del movimiento.
    /// (Actualmente no se usa, pero está disponible para futuras mejoras)
    /// </summary>
    private Vector3 prevPosMundo;

    /// <summary>
    /// La velocidad del gesto del swipe.
    /// (Actualmente no se usa, pero está disponible para futuras mejoras)
    /// </summary>
    private Vector3 velocidadSwipe;

    #endregion

    /// <summary>    /// Aquí preparamos el objeto para ser lanzado:
    /// - Hacemos que el objeto NO caiga por gravedad (lo controlamos nosotros)
    /// - Encontramos la cámara AR y la herramienta para detectar superficies
    /// </summary>
    /// <remarks>
    /// Cuando el objeto aún no ha sido lanzado, la física está desactivada.
    /// Se activará cuando el usuario haga el gesto de lanzamiento.
    /// </remarks>
    void Start()
    {
        // Obtener el componente Rigidbody del objeto (la parte que controla la física)
        rb = GetComponent<Rigidbody>();

        // Desactivar la física por ahora - el objeto no se moverá hasta que lo lancemos
        rb.isKinematic = true;   // No es afectado por la física
        rb.useGravity = false;   // No cae por gravedad

        // Obtener referencias al sistema de cámara AR y detección de superficies
        arCamera = Camera.main;
        raycastManager = FindFirstObjectByType<ARRaycastManager>();
    }

    /// <summary>
    /// Detecta cuando el usuario toca la pantalla y realiza un gesto de lanzamiento (swipe).
    /// Si el gesto es suficientemente largo, lanza el objeto.
    /// </summary>
    /// <remarks>
    /// El swipe es el gesto de deslizar el dedo rápidamente en la pantalla.
    /// Este método:
    /// 1. Espera a que el usuario toque la pantalla
    /// 2. Detecta cuándo el usuario levanta el dedo
    /// 3. Calcula qué tan lejos deslizó el dedo
    /// 4. Si fue suficientemente lejos, lanza el objeto
    /// </remarks>
    void Update()
    {
        // Si no hay ningún toque en la pantalla, salir del método
        if (Input.touchCount == 0) return;

        // Obtener el primer (y único) toque del usuario
        Touch touch = Input.GetTouch(0);

        // Verificar si el usuario está tocando un botón o elemento de interfaz
        // Si es así, no lanzar el objeto (salir del método)
        if (EventSystem.current.IsPointerOverGameObject(touch.fingerId))
            return;

        // Detectar las diferentes fases del toque
        switch (touch.phase)
        {
            case TouchPhase.Began:
                // El usuario acaba de tocar la pantalla
                isDragging = true;                  // Marcar que está deslizando
                touchEmpiezaPos = touch.position;   // Guardar dónde comenzó el deslizamiento
                break;

            case TouchPhase.Ended:
                // El usuario levantó el dedo de la pantalla
                if (isDragging)
                {
                    touchTerminaPos = touch.position;   // Guardar dónde terminó el deslizamiento
                    isDragging = false;                 // El deslizamiento terminó

                    // Calcular qué tan lejos deslizó el dedo
                    Vector2 swipeDelta = touchTerminaPos - touchEmpiezaPos;

                    // Verificar si el deslizamiento fue lo suficientemente largo
                    if (swipeDelta.magnitude >= distanciaSwipMin)
                    {
                        // ¡El deslizamiento fue válido! Lanzar el objeto
                        LaunchObject(swipeDelta);
                    }
                }
                break;
        }
    }

    /// <summary>
    /// Lanza el objeto en la dirección y con la fuerza que corresponde al gesto del usuario.
    ///
    /// Calcula:
    /// - La dirección: hacia dónde está mirando la cámara más la lateralidad del gesto
    /// - La fuerza: qué tan lejos y rápido deslizó el usuario
    /// - La rotación: hace que el objeto gire de forma aleatoria para verse realista
    /// </summary>
    /// <param name="swipeDelta">
    /// La diferencia de posición entre donde comenzó y terminó el deslizamiento.
    /// Se mide en píxeles de pantalla.
    /// </param>
    /// <remarks>
    /// Después de lanzar, este script se desactiva para que no interfiera
    /// con el objeto mientras está en el aire.
    /// </remarks>
    /// <example>
    /// El usuario desliza de izquierda a derecha - el objeto se lanza hacia la derecha.
    /// El usuario desliza hacia abajo rápidamente - el objeto se lanza con mucha fuerza.
    /// </example>
    void LaunchObject(Vector2 swipeDelta)
    {
        // Separar el objeto de su "padre" (la cámara) para que se mueva independientemente
        transform.SetParent(null);

        // Activar la física del objeto
        rb.isKinematic = false;  // Ahora la física SÍ afecta al objeto
        rb.useGravity = true;    // Ahora el objeto cae por gravedad

        // Calcular la dirección LATERAL (izquierda-derecha) del gesto
        // Dividimos por el ancho de la pantalla para obtener un valor entre -1 y 1
        float lateralNormalizado = swipeDelta.x / Screen.width;

        // Calcular la MAGNITUD (fuerza bruta) del lanzamiento
        // La limitamos entre distanciaSwipMin y 600 píxeles
        float fuerzaMagnitud = Mathf.Clamp(swipeDelta.magnitude, distanciaSwipMin, 600f);
        // Convertir a un valor entre 0 y 1 (normalizado)
        float fuerzaNormalizada = fuerzaMagnitud / 600f;

        // Calcular la DIRECCIÓN final del lanzamiento
        // Usamos tres componentes:
        // 1. forward: hacia dónde está mirando la cámara
        // 2. up: un poco hacia arriba (para un arco natural)
        // 3. right: ajustado según dónde deslizó el usuario (izquierda/derecha)
        Vector3 direccion = arCamera.transform.forward
                            + arCamera.transform.up * 0.6f
                            + arCamera.transform.right * lateralNormalizado;

        // Calcular la fuerza final multiplicándola por nuestro ajustador
        Vector3 fuerzaFinal = direccion.normalized
                              * fuerzaNormalizada
                              * fuerzaLanzamientoMultiplicador;

        // ¡Finalmente, aplicar la fuerza al objeto!
        // ForceMode.Impulse significa que se aplica toda la fuerza de una vez (no gradualmente). La fuerza se divide entre la masa que tenga el objeto, así que objetos más pesados se lanzarán con menos velocidad.
        rb.AddForce(fuerzaFinal, ForceMode.Impulse);

        // Hacer que el objeto gire de forma aleatoria mientras vuela
        // Esto hace que el lanzamiento se vea más natural y realista
        rb.AddTorque(UnityEngine.Random.insideUnitSphere * 3f, ForceMode.Impulse);

        // Desactivar este script ya que el objeto está lanzado
        // No queremos que vuelva a detectar más gestos mientras vuela
        this.enabled = false;
    }

    /// <summary>
    /// Convierte una posición de pantalla a una posición en el mundo 3D.
    ///
    /// Busca una superficie plana donde apunta el usuario. Si encuentra una,
    /// devuelve esa posición. Si no, devuelve un punto en una línea imaginaria.
    /// </summary>
    /// <param name="posPantalla">
    /// La posición en píxeles de la pantalla (donde tocó el usuario).
    /// </param>
    /// <returns>
    /// La posición en el mundo 3D donde debería estar el objeto.
    /// </returns>
    /// <remarks>
    /// Esta función no se está usando en el código actual, pero está disponible
    /// para futuras mejoras o debug.
    /// </remarks>
    Vector3 GetWorldPositionFromTouch(Vector2 posPantalla)
    {
        // Intentar detectar una superficie plana donde apunta el usuario
        if (raycastManager != null && raycastManager.Raycast(posPantalla, hits, TrackableType.PlaneWithinPolygon))
        {
            // ¡Encontramos una superficie! Obtener su posición
            Vector3 planePos = hits[0].pose.position;

            // Devolver la posición un poco arriba de la superficie (para no quedar pegado)
            return planePos + Vector3.up * 0.1f;
        }

        // Si no encontramos una superficie, usar un punto imaginario
        // Lanzamos un rayo desde la cámara y devolvemos un punto a cierta distancia
        Ray ray = arCamera.ScreenPointToRay(posPantalla);
        return ray.GetPoint(distanciaSeparacion);
    }
}
