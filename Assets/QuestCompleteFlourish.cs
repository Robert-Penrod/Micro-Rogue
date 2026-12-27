using UnityEngine;

public sealed class QuestCompleteFlourish : MonoBehaviour
{
    [SerializeField] Color _titleColor = new Color32(255, 214, 107, 255);
    [SerializeField] Color _rewardColor = new Color32(128, 255, 227, 255);
    [SerializeField, Min(0.01f)] float _textDuration = 2.25f;
    [SerializeField] float _height = 0.75f;

    static string Tint(string text, Color color) =>
        $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

    public void Play(int count, int gems)
    {
        // The popup pool owns the visuals and recycles them independently.
        var popups = SymbolPopup2DManager.I;
        if (popups == null) return;
        Vector2 center = (Vector2)transform.position + Vector2.up * _height;
        string title = count == 1 ? "Quest Complete!" : $"{count} Quests Complete!";
        string reward = Tint($"+{gems} Gems", _rewardColor);
        popups.CreatePopup(center, $"{Tint(title, _titleColor)}\n<size=80%>{reward}</size>",
            vel: Vector2.up, lifeTime: _textDuration, scale: 0.675f);
    }

    System.Collections.IEnumerator Start()
    {
        // All child emitters play on awake, including delayed bursts.
        var emitters = GetComponentsInChildren<ParticleSystem>();
        yield return null;
        foreach (var emitter in emitters)
            while (emitter != null && emitter.IsAlive(false))
                yield return null;
        Destroy(gameObject);
    }
}
