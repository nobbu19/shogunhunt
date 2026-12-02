
using TMPro;
using UnityEngine;

public class AmmoHUD : MonoBehaviour
{
    // referencia al texto que muestra la cantidad de kunais disponibles
    [SerializeField] private TMP_Text ammoText;

    // referencia al movimiento del jugador para obtener sus municiones
    private PlayerMovement player;

    // guarda la última cantidad de disparos para detectar cambios
    private int lastShots = -1;

    void Start()
    {
        // busca el objeto que tenga la etiqueta Player
        GameObject p = GameObject.FindGameObjectWithTag("Player");

        // obtiene el componente de movimiento del jugador si existe
        if (p != null) player = p.GetComponent<PlayerMovement>();
    }

    void Update()
    {
        // evita continuar si no se encontró al jugador
        if (player == null) return;

        // evita actualizar el texto si la cantidad de disparos no ha cambiado
        if (player.ShotsLeft == lastShots) return;

        // guarda la nueva cantidad de disparos disponibles
        lastShots = player.ShotsLeft;

        // actualiza el texto mostrando los kunais disponibles y el máximo de municiones
        ammoText.text = $"Kunai: {lastShots}/{player.MaxShots}";
    }
}
