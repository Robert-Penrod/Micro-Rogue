using TMPro;
using UnityEngine;

public class GameOverMenu : SimpleMenu
{
    [SerializeField] TextMeshProUGUI _score;
    [SerializeField] TextMeshProUGUI _floor;
    [SerializeField] TextMeshProUGUI _kills;
    [SerializeField] TextMeshProUGUI _damage;
    [SerializeField] TextMeshProUGUI _gold;
    [SerializeField] TextMeshProUGUI _gems;
    [SerializeField] TextMeshProUGUI _runTime;
    bool _isGameOver;

    protected override void Update()
    {
        base.Update();

        if (!_isGameOver && PlayerManager.I.AreAllPlayersDead())
        {
            _isGameOver = true;
            DungeonManager.I.IsGameOver = true;
            this.DelayedInvoke(1f, () =>
            {
                if (!IsOpen)
                {
                    // Open Menu
                    SetOpen(true);

                    UpdateInfo();

                    // Gold -> Gem Conversion
                    PlayerManager.I.PlayerList.ForEach(player =>
                    {
                        //Player.PlayerData.Gems += player.Data.Gold / 20;
                        player.Data.Gold = 0;
                    });
                }
            });
        }
    }

    void UpdateInfo()
    {
        // Get Info
        int floor = DungeonManager.I.MainDungeonData.Coordinate.y;
        int gold = PlayerManager.I.PlayerList[0].Data.Gold;
        int gems = DungeonManager.I.RunInfoData.GemsCollected;
        float runTime = DungeonManager.I.RunInfoData.RunTime;
        float damageDone = 0;
        int killCount = 0;
        PlayerManager.I.PlayerList.ForEach(player =>
        {
            player.Actor.SkillSystem.SkillList.ForEach(skill =>
            {
                killCount += skill.MetaSkillInfo.Kills;
                damageDone += skill.MetaSkillInfo.DamageDone;
            });
        });

        int score = (floor * gold.ClampMin(1) * gems.ClampMin(1));

        _score.text = score.ToString("N0");
        _floor.text = floor.ToString();
        _kills.text = killCount.ToString();
        _damage.text = ((int)damageDone).ToString("N0");
        _gold.text = gold.ToString("N0");
        _gems.text = gems.ToString("N0");
        _runTime.text = runTime.SecondsToMonoTimeStringMinSec(_runTime.fontSizeMax);
        FitQuote();
    }

    // Keep the corner character and speech bubble clear of the centered summary.
    void FitQuote()
    {
        var quote = transform.Find("End Quote") as RectTransform;
        if (!quote) return;
        quote.pivot = new Vector2(1, 0);
        quote.anchoredPosition = Vector2.zero;
        float space = ((RectTransform)transform).rect.width * 0.5f - 188f;
        quote.localScale = Vector3.one * Mathf.Clamp01(space / 300f);
    }

    public void Restart()
    {
        PlayerPrefs.SetInt("Restarting", 1);
        RestartScene();
    }
}
