using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeQuoteText : TMProSetter
{
    [System.Serializable]
    public class Character
    {
        public string Name;
        public Sprite Portrait;
        public Color Tint = Color.white;
        [Tooltip("Minimum fraction of the upgrade grid unlocked (0.25 = 25%).")]
        [Range(0f, 1f)] public float MinHubCompletionPercentage;
        [Tooltip("Relative selection weight among eligible characters. Zero disables this character.")]
        [Min(0f)] public float RarityWeight = 1f;
        [TextArea] public List<string> Quotes = new();
    }

    public List<Character> Characters = new();
    public Image PortraitImage;
    public Image SpeechBubble;

    public void RandomizeQuote()
    {
        // A disabled quote panel may not have run Awake when the hub opens.
        if (!isActiveAndEnabled || !TextMesh) return;
        var progress = UpgradeGridProgress.I;
        float hubCompletionPercentage = progress ? progress.GetPercentageUnlocked() : 0f;
        var eligible = Characters.Where(actor => actor != null && actor.RarityWeight > 0f &&
            actor.MinHubCompletionPercentage <= hubCompletionPercentage &&
            actor.Quotes != null && actor.Quotes.Exists(HasText)).ToList();

        var speaker = PickSpeaker(eligible);
        TextMesh.text = speaker == null ? string.Empty :
            speaker.Quotes.FindAll(HasText).GetRandomElement().Trim();

        if (SpeechBubble) SpeechBubble.enabled = speaker != null;
        if (PortraitImage)
        {
            PortraitImage.sprite = speaker?.Portrait;
            PortraitImage.enabled = PortraitImage.sprite != null;
            if (speaker != null) PortraitImage.color = speaker.Tint;
        }
    }

    static Character PickSpeaker(List<Character> eligible)
    {
        if (eligible.Count == 0 || Random.Range(0, 2) == 0) return null;

        float roll = Random.value * eligible.Sum(actor => actor.RarityWeight);
        foreach (var actor in eligible)
        {
            roll -= actor.RarityWeight;
            if (roll < 0f) return actor;
        }

        // Random.value can include 1.
        return eligible[eligible.Count - 1];
    }

    static bool HasText(string quote) => !string.IsNullOrWhiteSpace(quote);
}
