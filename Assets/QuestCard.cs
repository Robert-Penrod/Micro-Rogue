using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class QuestCard : MonoBehaviour
{
    [SerializeField] TMP_Text _description;
    [SerializeField] TMP_Text _count;
    [SerializeField] RectTransform _fill;
    [SerializeField] Image _accent;

    public void Bind(QuestManager.QuestData quest)
    {
        _description.text = quest.Description;
        _count.text = quest.IsComplete ? "Complete" : $"{quest.value:0} / {quest.targetValue:0}";
        _fill.anchorMax = new Vector2(quest.PercentComplete, 1f);
        _count.color = _accent.color = quest.IsComplete
            ? new Color32(121, 235, 163, 255)
            : new Color32(255, 205, 103, 255);
    }
}
