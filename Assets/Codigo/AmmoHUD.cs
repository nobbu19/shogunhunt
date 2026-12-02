using TMPro;
using UnityEngine;

public class AmmoHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text ammoText;

    private PlayerMovement player;
    private int lastShots = -1;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (player == null) return;

        // Solo actualiza el texto cuando cambia el número
        if (player.ShotsLeft == lastShots) return;

        lastShots = player.ShotsLeft;
        ammoText.text = $"Kunai: {lastShots}/{player.MaxShots}";
    }
}