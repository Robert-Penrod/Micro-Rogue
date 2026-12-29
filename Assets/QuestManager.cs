using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : Singleton<QuestManager>
{
    [Header("References")]
    [SerializeField] AudioClip _questCompleteAudio;
    [SerializeField] QuestCompleteFlourish _questCompleteFlourish;
    [SerializeField] List<Actor> _enemyList;
    [SerializeField] List<Skill> _skillList;
    const float KillTarget = 10f;
    const int GemsPerQuest = 10;
    [SerializeField] int _killsToReveal = 5;
    readonly Dictionary<Actor, int> _completedThisFrame = new();

    public enum QuestType { EnemyKill, SkillKill }

    public sealed class QuestData
    {
        public QuestType Type { get; }
        public string Key { get; }
        public string Description { get; }
        public float value { get; private set; }
        public float targetValue { get; }
        public float PercentComplete => Mathf.Clamp01(value / targetValue);
        public bool IsComplete => value >= targetValue;

        public static string GetKey(QuestType type, string name) => type switch
        {
            QuestType.EnemyKill => $"ActorKillQuest_{name}",
            QuestType.SkillKill => $"SkillKillQuest_{name}",
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        public QuestData(QuestType type, string name, string description, float target)
        {
            Type = type;
            Key = GetKey(type, name);
            Description = description;
            targetValue = target;
            Load();
        }

        public void Load() => value = PlayerPrefs.GetFloat(Key, 0f);
        public void Save() => PlayerPrefs.SetFloat(Key, value);

        internal bool RecordKill()
        {
            bool wasComplete = IsComplete;
            value++;
            Save();
            return !wasComplete && IsComplete;
        }
    }

    readonly List<QuestData> _quests = new();
    readonly Dictionary<string, QuestData> _questsByKey = new();
    IReadOnlyList<QuestData> _questView;

    public IReadOnlyList<QuestData> Quests
    {
        get
        {
            EnsureQuestsInitialized();
            return _questView;
        }
    }

    public bool TryGetQuest(string key, out QuestData quest)
    {
        EnsureQuestsInitialized();
        return _questsByKey.TryGetValue(key, out quest);
    }

    // QuestText may request quests before this manager's Start runs.
    void EnsureQuestsInitialized()
    {
        if (_questView != null) return;

        foreach (var skill in _skillList)
        {
            if (!skill || skill.Stats.Damage.BaseValue <= 0) continue;
            AddQuest(new QuestData(QuestType.SkillKill, skill.Name,
                $"Make {KillTarget} {skill.Name} kills", KillTarget));
        }

        foreach (var enemy in _enemyList)
        {
            if (!enemy) continue;
            string name = enemy.GetName();
            AddQuest(new QuestData(QuestType.EnemyKill, name,
                $"Defeat {KillTarget} {name}", KillTarget));
        }

        _questView = _quests.AsReadOnly();
    }

    void AddQuest(QuestData quest)
    {
        if (_questsByKey.TryAdd(quest.Key, quest)) _quests.Add(quest);
    }

    public Action OnQuestUpdate;

    private void Start()
    {
        EnsureQuestsInitialized();
        PlayerManager.I.OnPlayerJoin += TrackPlayer;
        PlayerManager.I.OnPlayerLeave += UntrackPlayer;
        foreach (var player in PlayerManager.I.PlayerList) TrackPlayer(player);
    }

    void TrackPlayer(Player player)
    {
        player.OnActorChanged += TrackActor;
        // PlayerInput can report a join before Player.Awake has assigned the Actor.
        this.DelayedInvoke(-1, () =>
        {
            if (player && PlayerManager.I.PlayerList.Contains(player))
                TrackActor(null, player.Actor);
        });
    }

    void UntrackPlayer(Player player)
    {
        if (!player) return;
        player.OnActorChanged -= TrackActor;
        TrackActor(player.Actor, null);
    }

    void TrackActor(Actor previous, Actor current)
    {
        if (previous) previous.OnKill -= HandlePlayerKill;
        if (!current) return;
        current.OnKill -= HandlePlayerKill;
        current.OnKill += HandlePlayerKill;
    }

    void OnDestroy()
    {
        if (!PlayerManager.I) return;
        PlayerManager.I.OnPlayerJoin -= TrackPlayer;
        PlayerManager.I.OnPlayerLeave -= UntrackPlayer;
        foreach (var player in PlayerManager.I.PlayerList) UntrackPlayer(player);
    }

    static string RevealKey(string actorName) => $"revealKills_{actorName}";

    public float GetRevealProgress(string actorName)
    {
        float kills = PlayerPrefs.GetFloat(RevealKey(actorName), 0f);
        return Mathf.Clamp01(kills / Mathf.Max(1, _killsToReveal));
    }

    void HandlePlayerKill(Actor killedActor, Skill killingSkill)
    {
        if (TryGetQuest(QuestData.GetKey(QuestType.EnemyKill, killedActor.GetName()), out var enemyQuest)
            && enemyQuest.RecordKill())
            HandleQuestComplete(killingSkill.Actor);

        if (TryGetQuest(QuestData.GetKey(QuestType.SkillKill, killingSkill.Name), out var skillQuest)
            && skillQuest.RecordKill())
            HandleQuestComplete(killingSkill.Actor);

        // RevealKills
        string revealKillKey = RevealKey(killedActor.GetName());
        float revealKillCount = PlayerPrefs.GetFloat(revealKillKey, 0);
        revealKillCount += 1;
        PlayerPrefs.SetFloat(revealKillKey, revealKillCount);
        if(revealKillCount >= _killsToReveal)
        {
            Player.PlayerData.RevealCharacter(killedActor.GetName());
        }

        OnQuestUpdate?.Invoke();
    }

    void HandleQuestComplete(Actor actor)
    {
        Player.PlayerData.Gems += GemsPerQuest;
        if (actor == null) return;
        _completedThisFrame.TryGetValue(actor, out int count);
        _completedThisFrame[actor] = count + 1;
    }

    void LateUpdate()
    {
        if (_completedThisFrame.Count == 0) return;
        if (_questCompleteAudio != null) AudioSpawner.PlayAudio(_questCompleteAudio);
        foreach (var (actor, count) in _completedThisFrame)
        {
            if (actor == null || _questCompleteFlourish == null) continue;
            var effect = Instantiate(_questCompleteFlourish, actor.transform.position, Quaternion.identity, actor.transform);
            effect.Play(count, count * GemsPerQuest);
        }
        _completedThisFrame.Clear();
    }

    public List<QuestData> GetKillQuests()
    {
        var quests = new List<QuestData>(Quests);
        quests.Sort((x, y) => y.PercentComplete.CompareTo(x.PercentComplete));
        return quests;
    }

    public List<QuestData> GetEnemyKillQuests()
    {
        EnsureQuestsInitialized();
        return _quests.FindAll(q => q.Type == QuestType.EnemyKill);
    }

    public List<QuestData> GetSkillKillQuests()
    {
        EnsureQuestsInitialized();
        return _quests.FindAll(q => q.Type == QuestType.SkillKill);
    }
}
