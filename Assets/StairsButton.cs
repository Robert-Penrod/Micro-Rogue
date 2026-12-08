using TMPro;
using UnityEngine;

public class StairsButton : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI _costText;

    private void Update()
    {
        UpdateText();
    }

    void UpdateText()
    {
        _costText.text = "-" + (UpgradeMenu.I?.GetStairsCost() ?? 5).ToString();
    }
}
