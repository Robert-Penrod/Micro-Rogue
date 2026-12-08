using TMPro;
using UnityEngine;

public class RerollButton : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI _costText;

    private void Update()
    {
        UpdateText();
    }

    void UpdateText()
    {
        _costText.text = "-" + (UpgradeMenu.I?.GetRerollCost() ?? 5).ToString();
    }
}
