using UnityEngine;
using UnityEngine.UI;

public class HealthDisplay : MonoBehaviour
{
    [Header("Beállítások")]
    public Image[] heartIcons; // Ide húzzuk be a UI Image ikonokat

    // Ezt a függvényt hívd meg a játékos szkriptjébõl, amikor változik az élet
    public void UpdateHearts(int currentHealth)
    {
        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (i < currentHealth)
            {
                heartIcons[i].enabled = true; // Megjeleníti az ikont
            }
            else
            {
                heartIcons[i].enabled = false; // Elrejti az ikont
            }
        }
    }
}
