
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DialogueTrigger : MonoBehaviour
{
    // guarda los diálogos que ya fueron mostrados aunque se reinicie la escena HashSet
    // es una colección que no permite elementos duplicados y permite búsquedas rápidas
    //readonly es una palabra clave que indica que la variable no puede ser reasignada después de su inicialización
    private static readonly HashSet<string> seenDialogues = new HashSet<string>();

    // define si el diálogo aparece al tocar el objeto o al interactuar con una tecla
    // se dejo de usar  Interact por bug de letra supeiror no aparece 
    public enum Mode { Touch, Interact }

   
    [SerializeField] private Mode mode = Mode.Touch;

    
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [SerializeField] private bool onlyOnce = true;

    // identificador único para reconocer el diálogo no se usa por error de ejecucion 
    [SerializeField] private string dialogueId = "";

    // objeto que muestra el icono de interacción no se usa ya que todo es al tocar 
    [SerializeField] private GameObject prompt;

    // contiene las líneas de texto que aparecerán en el diálogo 
    [SerializeField, TextArea(2, 5)] private string[] lines;

    // indica si el jugador está dentro del área del diálogo
    private bool playerInside;

    // indica si el diálogo ya fue utilizado
    private bool used;

    // obtiene el identificador del diálogo usando su nombre o el nombre del objeto y la escena 
    private string Id
    {
        get
        {
            if (string.IsNullOrEmpty(dialogueId))
            {
                return SceneManager.GetActiveScene().name + "/" + gameObject.name;
            }
            else
            {
                return dialogueId;
            }
        }
    }

    void Awake()
    {
        // comprueba si el diálogo ya fue mostrado anteriormente
        if (onlyOnce && seenDialogues.Contains(Id))
            used = true;
    }

    void Update()
    {
        // activa el diálogo cuando el jugador presiona la tecla de interacción dentro del área
        if (mode == Mode.Interact && playerInside && !used && Input.GetKeyDown(interactKey))
            Talk();
    }

    private void Talk()
    {
        // comprueba si existe un administrador de diálogos activo
        if (DialogueManager.Instance == null)
        {
            // en caso que este vacio 
            Debug.LogWarning("No hay ningún DialogueManager activo en la escena");
            return;
        }

        // inicia el diálogo utilizando las líneas de texto asignadas
        DialogueManager.Instance.StartDialogue(lines);

        // comprueba si el diálogo solo puede mostrarse una vez no usable 
        if (onlyOnce)
        {
            // marca el diálogo como utilizado y guarda su identificador
            used = true;
            seenDialogues.Add(Id);

            // oculta el icono de interacción
            ShowPrompt(false);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // comprueba si el objeto que entró en el área es el jugador
        if (!other.CompareTag("Player")) return;

        // indica que el jugador está dentro del área
        playerInside = true;

        // evita activar nuevamente un diálogo que ya fue utilizado
        if (used) return;

        // inicia el diálogo automáticamente al tocar el área
        if (mode == Mode.Touch) Talk();

        // muestra el icono de interacción si se necesita presionar una tecla quitado 
        else ShowPrompt(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        // comprueba si el objeto que salió del área es el jugador
        if (!other.CompareTag("Player")) return;

        // indica que el jugador salió del área del diálogo
        playerInside = false;

        // oculta el icono de interacción sin iconos
        ShowPrompt(false);
    }

    private void ShowPrompt(bool show)
    {
        // activa o desactiva el icono de interacción
        if (prompt != null) prompt.SetActive(show);
    }

    // reinicia el registro de diálogos para permitir que vuelvan a mostrarse
    public static void ResetSeen()
    {
        // elimina todos los identificadores de diálogos guardados
        seenDialogues.Clear();
    }
}
