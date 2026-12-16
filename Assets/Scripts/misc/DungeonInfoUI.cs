using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DungeonInfoUI : MonoBehaviour
{
    [SerializeField] Image _eliteimage;
    [SerializeField] Image _bossImage;
    [SerializeField] Image _finalBossImage;
    [SerializeField] TextMeshProUGUI _runTierText;
    [SerializeField] GameObject _loopObj;
    [SerializeField] GameObject _relicObj;
    [SerializeField] TextMeshProUGUI _loopText;

    private void Start()
    {
        UpdateUI();
        DungeonManager.I.OnDungeonDataChanged += () =>
        {
            UpdateUI();
        };
    }

    private void OnEnable()
    {
        UpdateUI();
    }

    private void Update()
    {
        //UpdateUI();
    }

    void UpdateUI()
    {
        // Boss/Elite Images
        _eliteimage.enabled = DungeonManager.I?.MainDungeonData?.EliteTier > 0;
        _eliteimage.gameObject.SetActive(_eliteimage.enabled);
        _bossImage.enabled = DungeonManager.I?.MainDungeonData?.IsBoss ?? false;
        _bossImage.gameObject.SetActive(_bossImage.enabled);
        _finalBossImage.enabled = DungeonManager.I?.MainDungeonData?.IsFinalBoss ?? false;
        _finalBossImage.gameObject.SetActive(_finalBossImage.enabled);

        // Tier
        _runTierText.text = Utils.ToRomanNumeral((DungeonManager.I?.MainDungeonData?.RunTier) ?? 0);

        // Loop / Relic
        int runLoopCount = DungeonManager.I?.MainDungeonData?.RunLoop ?? 0;
        bool isRelicInCurrentLoop = DungeonManager.I?.IsRelicInCurrentLoop() ?? false;
        _relicObj.SetActive(isRelicInCurrentLoop);
        _loopObj.SetActive(!isRelicInCurrentLoop);
        _loopText.text = DungeonManager.I?.GetLoopsToNextRelic().ToString() ?? string.Empty;
    }
}
