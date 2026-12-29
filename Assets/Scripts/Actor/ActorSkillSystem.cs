using System;
using System.Collections.Generic;
using UnityEngine;

public class ActorSkillSystem : MonoBehaviour
{
    [SerializeField] Transform _skillHolder;

    public enum CombatStatus { Pyro, Frost, Static, Webbed, Entangled, Skill }

    public readonly struct CombatEffect
    {
        public readonly CombatStatus Status;
        public readonly float Intensity;
        public readonly Skill Source;

        public CombatEffect(CombatStatus status, float intensity, Skill source = null)
        {
            Status = status;
            Intensity = Mathf.Clamp01(intensity);
            Source = source;
        }
    }

    // Each temporary source owns its entry, including overlapping casts.
    readonly Dictionary<Component, CombatEffect> _combatEffects = new();

    public void SetCombatEffect(Component owner, Skill skill, float intensity)
    {
        _combatEffects[owner] = new CombatEffect(CombatStatus.Skill, intensity, skill);
    }

    public void ClearCombatEffect(Component owner) => _combatEffects.Remove(owner);

    public void GetCombatEffects(List<CombatEffect> results)
    {
        results.Clear();
        if (!_actor || !_actor.isActiveAndEnabled || !_actor.IsAlive) return;

        // Ignore the long decay tail below the gameplay clearing threshold.
        AddBuildup(results, CombatStatus.Pyro, _actor.Pyro, 2f);
        AddBuildup(results, CombatStatus.Frost, _actor.Frost, 2f);
        AddBuildup(results, CombatStatus.Static, _actor.Static, 1.5f);
        AddBuildup(results, CombatStatus.Webbed, _actor.Webbed, 1f);
        AddBuildup(results, CombatStatus.Entangled, _actor.Entangled, 1f);

        foreach (var entry in _combatEffects)
        {
            var effect = entry.Value;
            if (!entry.Key || !effect.Source) continue;
            int i = 0;
            while (i < results.Count && results[i].Source != effect.Source) i++;
            if (i == results.Count) results.Add(effect);
            else if (results[i].Intensity < effect.Intensity) results[i] = effect;
        }
    }

    static void AddBuildup(List<CombatEffect> results, CombatStatus status, float value, float cap)
    {
        const float cutoff = 0.1f;
        if (value > cutoff) results.Add(new(status, Mathf.InverseLerp(cutoff, cap, value)));
    }

    Actor _actor;
    public List<Skill> SkillList { get; private set; }

    public List<Skill> ActiveSkillList { get; private set; }
    public List<Skill> PassiveSkillList { get; private set; }
    public List<Skill> ItemList { get; private set; }

    public Action<Skill, Actor> OnSkillAdded;

    private void Awake()
    {
        SkillList = new();
        ActiveSkillList = new();
        PassiveSkillList = new();
        ItemList = new();
        _actor = GetComponentInParent<Actor>();
        RefreshSkillList();
    }

    private void Start()
    {
        // Load Player Skills
        /*
        if (_actor.IsPlayer())
        {
            var isRestarting = PlayerPrefs.GetInt("Restarting", 0) > 0;
            var player = _actor.GetComponentInParent<Player>();
            if (player != null)
            {
                int playerNum = 1 + PlayerManager.I.PlayerList.IndexOf(player);
                var skillString = PlayerPrefs.GetString(GetSkillStringKey(playerNum), string.Empty);
                LoadSkillString(skillString);

                if (isRestarting)
                {
                    RemoveAllButItems();
                    SaveSkills();
                    Debug.Log($"Loading player skillString: {skillString}");
                }
            }
        }
        */
    }

    public bool HasSkill(Skill skillToCheck)
    {
        return SkillList.Find(skill => skill != null && skill.Name == skillToCheck.Name);
    }

    public Skill AddSkill(Skill skillPrefab)
    {
        var newSkill = Instantiate(skillPrefab, _skillHolder).GetComponent<Skill>();
        // OnEnable is deferred when an upgrade is picked while the player is dead.
        newSkill.Actor = _actor;
        SkillList.Add(newSkill);
        if (newSkill.Slot == Skill.SlotEnum.Main || newSkill.Slot == Skill.SlotEnum.Offhand) ActiveSkillList.Add(newSkill);
        if (newSkill.Slot == Skill.SlotEnum.Passive) PassiveSkillList.Add(newSkill);
        if (newSkill.Slot == Skill.SlotEnum.Item) ItemList.Add(newSkill);

        RefreshSkillList();
        SaveSkills();

        OnSkillAdded?.Invoke(newSkill, _actor);

        return newSkill;
    }
    public static string GetSkillStringKey(int playerNum)
    {
        return $"PlayerPrepSkillString_{playerNum}";
    }
    public void LoadSkillString(string skillString)
    {
        RemoveAllSkills();
        var globalSkillList = UpgradeManager.I.GetSkillList();
        string[] skillNames = skillString.Split(",");
        foreach(var name in skillNames)
        {
            var skill = globalSkillList.Find(x => x.Name == name);
            if (skill == null) continue;
            AddSkill(skill);
        }
    }

    void SaveSkills()
    {
        if (_actor.IsPlayer())
        {
            var player = _actor.GetComponentInParent<Player>();
            if (player != null)
            {
                int playerNum = 1 + PlayerManager.I.PlayerList.IndexOf(player);
                string skillString = GetSkillString();
                PlayerPrefs.SetString(GetSkillStringKey(playerNum), skillString);
                Debug.Log($"Add skill skillString: {skillString}");
            }
        }
    }

    public void ClearSavedSkills()
    {
        if (_actor.IsPlayer())
        {
            var player = _actor.GetComponentInParent<Player>();
            if (player != null)
            {
                int playerNum = 1 + PlayerManager.I.PlayerList.IndexOf(player);
                PlayerPrefs.SetString(GetSkillStringKey(playerNum), string.Empty);
                LoadSkillString(string.Empty);
            }
        }
    }

    public static void ClearAllSavedSkills()
    {
        for(int i = 0; i < 6; i++)
        {
            PlayerPrefs.SetString(GetSkillStringKey(i), string.Empty);
        }
    }

    public string GetSkillString()
    {
        string skillString = string.Empty;
        foreach(var skill in SkillList)
        {
            if (skillString.Length > 0) skillString += ",";
            skillString += skill.Name;
        }
        return skillString;
    }

    void RefreshSkillList()
    {
        SkillList.Clear();
        ActiveSkillList.Clear();
        PassiveSkillList.Clear();
        ItemList.Clear();
        SkillList.AddRange(_skillHolder.GetComponentsInChildren<Skill>(includeInactive: !_skillHolder.gameObject.activeInHierarchy));
        ActiveSkillList.AddRange(SkillList.FindAll(x => x.Slot == Skill.SlotEnum.Main || x.Slot == Skill.SlotEnum.Offhand));
        PassiveSkillList.AddRange(SkillList.FindAll(x => x.Slot == Skill.SlotEnum.Passive));
        ItemList.AddRange(SkillList.FindAll(x => x.Slot == Skill.SlotEnum.Item));
    }

    public void RemoveAllSkills()
    {
        foreach (Transform skill in this.transform)
        {
            if (Application.isEditor)
            {
                DestroyImmediate(skill.gameObject);
            }
            else
            {
                Destroy(skill.gameObject);
            }
        }
        if (SkillList != null)
        {
            SkillList.Clear();
            ActiveSkillList.Clear();
            PassiveSkillList.Clear();
            ItemList.Clear();
        }

        RefreshSkillList();
        SaveSkills();
    }

    public void RemoveAllButItems()
    {
        Debug.Log("REmove ALL BUT ITEMS!!!");
        List<Skill> skillList = new List<Skill>(GetComponentsInChildren<Skill>());
        foreach(Skill skill in skillList)
        {
            if(skill.Slot != Skill.SlotEnum.Item)
            {
                if (Application.isEditor)
                {
                    DestroyImmediate(skill.gameObject);
                }
                else
                {
                    Destroy(skill.gameObject);
                }
            }
        }
        SkillList.RemoveAll(x => x.Slot != Skill.SlotEnum.Item);
        ActiveSkillList.Clear();
        PassiveSkillList.Clear();

        RefreshSkillList();
        SaveSkills();
    }

    #region AI
    public float GetAI_AttackChase()
    {
        float chase = 0f;
        int count = 0;
        float totalLevels = 0f;
        foreach (Skill skill in SkillList)
        {
            foreach (SkillInstance skillInstance in skill.SkillInstances)
            {
                if (skillInstance == null) continue;

                // get info
                bool skillStarting = skillInstance.State == SkillInstance.SkillInstanceState.Start;
                bool skillDoesDamage = skillInstance.Skill.Stats.Damage.Value > 0;
                // Telegraph Skill
                if (skillInstance.State == SkillInstance.SkillInstanceState.Start && skillDoesDamage) ChaseMult(skillInstance.Skill);
                // Chasedown skill
                else if (skillInstance.State != SkillInstance.SkillInstanceState.End) ChaseMult(skillInstance.Skill);
            }
            
        }
        void ChaseMult(Skill skill)
        {
            var level = skill.Level == 0 ? 1 : skill.Level;
            chase += skill.AttackChase * level;
            totalLevels += level;
            count++;
        }
        if (count == 0) chase = 0f;
        else chase /= (float)totalLevels; // count
        return chase;
    }

    public bool GetAI_IsAttacking()
    {
        foreach (Skill skill in SkillList)
        {
            foreach (SkillInstance skillInstance in skill.SkillInstances)
            {
                if (skillInstance == null) continue;

                // get info
                bool skillStarting = skillInstance.State == SkillInstance.SkillInstanceState.Start;
                bool skillDoesDamage = skillInstance.Skill.Stats.Damage.Value > 0;
                // Telegraph Skill
                if (skillInstance.State == SkillInstance.SkillInstanceState.Start && skillDoesDamage) return true;
                // Chasedown skill
                else if (skillInstance.State != SkillInstance.SkillInstanceState.End) return true;
            }
        }
        return false;
    }

    public float GetAI_StillFactor()
    {
        float factor = 0f;
        foreach (Skill skill in SkillList)
        {
            if (skill && skill.isActiveAndEnabled)
                factor += skill.StillFactor;
        }
        return factor;
    }

    public float GetAI_PassiveDistMult()
    {
        float passiveDistMult = 0f;
        foreach (Skill skill in SkillList)
        {
            passiveDistMult += skill.PassiveDistMult;
        }
        return SkillList.Count == 0 ? 1f : passiveDistMult /= SkillList.Count;
    }
    #endregion
}
