using UnityEngine;

[DisallowMultipleComponent]
public class UpgradeProgressRolodex : MonoBehaviour
{
    public enum Metric { Total, Str, Dex, Int }

    [SerializeField] Metric _metric;
    [Tooltip("Hide all children below this progress.")]
    [SerializeField, Range(0f, 1f)] float _minThreshold = 0f;
    [Tooltip("Show the last child at this progress and above.")]
    [SerializeField, Range(0f, 1f)] float _maxThreshold = 1f;

    void OnValidate()
    {
        _maxThreshold = Mathf.Max(_minThreshold, _maxThreshold);
    }

    void OnTransformChildrenChanged()
    {
        if (isActiveAndEnabled) Refresh();
    }

    void OnEnable()
    {
        UpgradeGridProgress.Ready += Refresh;
        UnlockNodeButton.NodeUnlocked += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        UpgradeGridProgress.Ready -= Refresh;
        UnlockNodeButton.NodeUnlocked -= Refresh;
    }

    public void Refresh()
    {
        int count = transform.childCount;
        if (count == 0) return;

        var progress = UpgradeGridProgress.I;
        if (!progress) return;

        float value = _metric switch
        {
            Metric.Str => progress.GetPercentageStrUnlocked(),
            Metric.Dex => progress.GetPercentageDexUnlocked(),
            Metric.Int => progress.GetPercentageIntUnlocked(),
            _ => progress.GetPercentageUnlocked()
        };

        Debug.Log("Rolodex: " + value);

        int selected = SelectChild(value, count, _minThreshold, _maxThreshold);
        for (int i = 0; i < count; i++)
        {
            var child = transform.GetChild(i).gameObject;
            if (child.activeSelf != (i == selected))
                child.SetActive(i == selected);
        }
    }

    static int SelectChild(float value, int count, float min, float max)
    {
        if (value < min) return -1;
        if (value >= max || count == 1) return count - 1;

        for (int i = 1; i < count - 1; i++)
            if (value < min + (max - min) * i / (count - 1))
                return i - 1;

        return count - 2;
    }
}
