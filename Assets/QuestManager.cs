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
    float _targetValue = 10f; // 10
    const int GemsPerQuest = 10;
    readonly Dictionary<Actor, int> _completedThisFrame = new();

    public class QuestData
    {
        public string Description;
        public float value;
        public float targetValue;
        public float PercentComplete => (value / targetValue).Clamp01();

        public QuestData(string description, float value, float targetValue)
        {
            this.Description = description;
            this.value = value;
            this.targetValue = targetValue;
        }
    }

    public Action OnQuestUpdate;

    private void Start()
    {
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

    void HandlePlayerKill(Actor killedActor, Skill killingSkill)
    {
        // Actor kill quest
        string actorKillQuestKey = $"ActorKillQuest_{killedActor.GetName()}";
        float actorKillQuestValue = PlayerPrefs.GetFloat(actorKillQuestKey, 0);
        PlayerPrefs.SetFloat(actorKillQuestKey, actorKillQuestValue + 1);
        if(actorKillQuestValue < _targetValue && (actorKillQuestValue + 1) >= _targetValue)
        {
            HandleQuestComplete(killingSkill.Actor);
        }

        // Skill kill quest
        string skillKillQuestKey = $"SkillKillQuest_{killingSkill.Name}";
        float skillKillQuestValue = PlayerPrefs.GetFloat(skillKillQuestKey, 0);
        PlayerPrefs.SetFloat(skillKillQuestKey, skillKillQuestValue + 1);
        if(skillKillQuestValue < _targetValue && (skillKillQuestValue + 1) >= _targetValue)
        {
            HandleQuestComplete(killingSkill.Actor);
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
        List<QuestData> questList = new();
        questList.AddRange(GetSkillKillQuests());
        questList.AddRange(GetEnemyKillQuests());
        questList.Sort((x, y) => (int)(y.PercentComplete - x.PercentComplete).Sign());
        return questList;
    }

    public List<QuestData> GetEnemyKillQuests()
    {
        List<QuestData> questList = new();

        GetEnemiesList().ForEach(enemy =>
        {
            string actorKillQuestKey = $"ActorKillQuest_{enemy.GetName()}";
            float currentValue = PlayerPrefs.GetFloat(actorKillQuestKey, 0);
            float targetValue = _targetValue;
            string desc = $"Defeat {targetValue} {enemy.GetName()}";
            questList.Add(new(desc, currentValue, targetValue));
        });

        return questList;
    }
    public List<QuestData> GetSkillKillQuests()
    {
        List<QuestData> questList = new();

        GetSkillsList().ForEach(skill =>
        {
            if (skill.Stats.Damage.BaseValue <= 0) return;
            string skillKillQuestKey = $"SkillKillQuest_{skill.Name}";
            float currentValue = PlayerPrefs.GetFloat(skillKillQuestKey, 0);
            float targetValue = _targetValue;
            string desc = $"Make {targetValue} {skill.Name} kills";
            questList.Add(new(desc, currentValue, targetValue));
        });

        return questList;
    }

    List<Actor> GetEnemiesList()
    {
        return _enemyList;
    }

    List<Skill> GetSkillsList()
    {
        return _skillList;
    }
}
