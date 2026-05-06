using TMPro;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem.iOS;

// Este script representa el objeto que el jugador intenta golpear
// Detecta los choques, reproduce animaciones y cuenta cuántos golpes recibe
public class Objetivo : MonoBehaviour
{
    // Referencia al administrador del juego
    // Lo usamos para crear nuevos objetos lanzables después de cada golpe
    public ARGameManager gameManager;

    // Referencia al animador (sistema de animaciones)
    // Lo usamos para reproducir la animación cuando es golpeado
    public Animator hitEffect;

    // Referencia al texto que muestra el contador de golpes en pantalla
    // Por ejemplo: "Golpe: 5"
    public TextMeshPro texto;

    // Contador de cuántos golpes ha recibido el objetivo
    private int counter;

    // Se ejecuta cuando el juego comienza
    // Aquí buscamos los componentes necesarios si no están asignados
    void Start()
    {
        // Buscar el GameManager en la escena
        gameManager = GameObject.FindFirstObjectByType<ARGameManager>();

        // Si no tenemos el animador, intentamos obtenerlo de este objeto
        if (hitEffect != null)
        {
            hitEffect = this.gameObject.GetComponent<Animator>();
        }
    }

    // Se ejecuta cada frame (no se usa actualmente, pero está aquí disponible)
    void Update()
    {

    }

    // Se ejecuta automáticamente cuando este objeto choca con otro
    // Verifica si lo que chocó fue un objeto lanzable válido
    private void OnColissionEnter(Collision collision)
    {
        // Verificar si el objeto que chocó tiene el componente ObjetoLanzable
        if (collision.gameObject.GetComponent<ObjetoLanzable>() != null || !collision.gameObject.GetComponent<ObjetoLanzable>().enabled == false) {
            // Procesar el impacto con la posición donde ocurrió
            OnHit(collision.contacts[0].point);
        }
    }

    // Se ejecuta cuando el objetivo es golpeado correctamente
    // Aquí hacemos: reproducir animación, contar el golpe y preparar el siguiente objeto
    void OnHit(Vector3 hitPoint)
    {
        // Reproducir la animación de impacto
        if (hitEffect != null)
        {
            // Activar el estado "Golpe" del animador
            hitEffect.SetTrigger("Golpe");
        }

        // Esperar un poco y crear un nuevo objeto para lanzar
        if (gameManager != null)
        {
            // Esperar 1.5 segundos (tiempo suficiente para ver la animación)
            // Luego crear un nuevo objeto lanzable
            Invoke(nameof(Respawn), 1.5f);
        }

        // Incrementar el contador de golpes
        counter++;
        // Mostrar el nuevo número en pantalla
        texto.text= $"Golpe: {counter}";
    }

    // Crea un nuevo objeto lanzable cuando la animación termina
    public void Respawn()
    {
        // Pedirle al GameManager que cree un nuevo objeto para lanzar
        gameManager.RespawnThrowable();
    }

    // Reinicia el contador a cero
    // Se usa cuando el usuario quiere empezar un nuevo juego
    public void ResetValue()
    {
        // Poner el contador en cero
        counter = 0;
    }
}
