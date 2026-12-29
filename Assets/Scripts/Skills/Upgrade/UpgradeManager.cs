using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class UpgradeManager : Singleton<UpgradeManager>
{
    List<Skill> BaseSkillList = new();

    public List<Skill> GetSkillList() => BaseSkillList;

    // State
    public bool IsUpgrading { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        BaseSkillList.AddRange(Resources.LoadAll<Skill>("Skill/Base"));
    }

    public IEnumerator UpgradePlayers_Co(int upgradeLevels = 1)
    {
        var manager = PlayerManager.I;
        if (IsUpgrading || manager.PlayerList.Count == 0) yield break;

        IsUpgrading = true;
        // Keep the turn order stable if a player leaves during a round.
        var roster = manager.PlayerList.ToArray();
        try
        {
            for (int level = 0; level < upgradeLevels; level++)
            {
                foreach (var player in roster)
                {
                    if (!player || !player.Actor || !manager.PlayerList.Contains(player)) continue;
                    var menu = UpgradeMenu.I;
                    menu.DoUpgradeMenuFor(player.Actor);
                    while (menu.IsOpen && player && manager.PlayerList.Contains(player)) yield return null;
                    if (menu.IsOpen) menu.SetMenuOpen(false);
                }
            }
        }
        finally
        {
            IsUpgrading = false;
            if (manager) manager.SetUIOwner(null);
        }
    }

    public void FinishUpgrading()
    {
        UpgradeMenu.I.SetMenuOpen(false);
    }

    public List<Upgrade> GetUpgradeOptions(Actor actorToUpgrade, int count = 3, float rarityFlip = 0f, float newSkillMult = 1f)
    {
        Random.InitState(System.DateTime.Now.Ticks.GetHashCode());
        List<Upgrade> upgradeList = new();

        var weightedUpgradeList = GetWeightedUpgradeList(actorToUpgrade, rarityFlip, newSkillMult);
        //Debug.Log("Full List Options: " + weightedUpgradeList.Entries.Count);
        for (int i = 0; i < count && weightedUpgradeList.Entries.Count > 0; i++)
        {
            var selectedItem = weightedUpgradeList.SelectAndRemoveItem();
            upgradeList.Add(selectedItem);
        }
        //Debug.Log("Upgrade options: " + upgradeList.Count);
        upgradeList.ForEach(upgrade =>
        {
            //Debug.Log(upgrade.GetTitle());
        });
        //Debug.Log("Rand Num: " + Random.Range(1, 4));
        return upgradeList;
    }

    WeightedList<Upgrade> GetWeightedUpgradeList(Actor actorToUpgrade, float minRarity = 0f, float newSkillMult = 1f)
    {
        bool isPlayer = actorToUpgrade.IsPlayer();

        if (actorToUpgrade == null) return null;

        float tagAffinityMult = isPlayer ? 0.1f : 2f;

        if (actorToUpgrade == null || actorToUpgrade.SkillSystem == null) return new();

        // INIT
        WeightedList<Upgrade> weightedUpgradeList = new();
        var newSkills = new Dictionary<string, WeightedList<Upgrade>.WeightedEntry>();

        // Match ActorSkillSystem.HasSkill so each skill can only be drawn once.
        void AddNewSkill(Skill skill, float weight)
        {
            string name = skill.Name;
            if (newSkills.TryGetValue(name, out var entry))
            {
                entry.Weight += weight;
                return;
            }

            entry = new WeightedList<Upgrade>.WeightedEntry(new NewSkillUpgrade(skill, actorToUpgrade), weight);
            newSkills.Add(name, entry);
            weightedUpgradeList.Entries.Add(entry);
        }

        var skillSystem = actorToUpgrade.SkillSystem;
        var actorSkillList = skillSystem.SkillList;

        int maxSkillCount = 3;
        if (DungeonManager.I?.MainDungeonData == null) maxSkillCount = 1000;
        else maxSkillCount += (DungeonManager.I.MainDungeonData.Coordinate.y / 5);
        maxSkillCount += DungeonManager.I.MainDungeonData.RunTier - 1;

        bool hasDamageSkill = actorSkillList.Find(x => x.Stats.Damage.Value > 0) != null;

        //Debug.Log("Innate Skills");
        // INNATE SKILL UPGRADES
        actorToUpgrade.InnateSkillList.ForEach(newSkill =>
        {
            // FILTERS
            //
            // NPC Max Skill Count
            if (!isPlayer && (actorToUpgrade.SkillSystem.SkillList.Count - actorToUpgrade.StartingSkillCount) >= maxSkillCount) return;
            //
            // If Player skill must be unlocked
            var unlockedSkillList = Player.PlayerData.GetUnlockedSkillList();
            if (actorToUpgrade.IsPlayer() && !unlockedSkillList.Contains(newSkill.name) && !unlockedSkillList.Contains("all")) return;
            //
            // If no damage skills -> new skill must do damage
            bool hasDamageSkill = actorSkillList.Find(x => x.Stats.Damage.Value > 0) != null;
            if (!hasDamageSkill && newSkill.Stats.Damage.Value <= 0f) return;
            //
            // Must be valid first skill
            if (actorToUpgrade.SkillSystem.SkillList.Count == 0 && newSkill.IsInvalidFirstSkill) return;
            //
            // Actor cannot already have skill
            if (newSkill.Slot != Skill.SlotEnum.Item && skillSystem.HasSkill(newSkill)) return;
            //
            // Skill Prereq check
            //if (!newSkill.ArePrerequisitesMet(actorToUpgrade)) return;
            //
            // Slotsfull check
            if (isPlayer)
            {
                // -active
                if (actorToUpgrade.SkillSystem.ActiveSkillList.Count >= Player.CampUpgradeData.MainSlotCount && (newSkill.Slot == Skill.SlotEnum.Main || newSkill.Slot == Skill.SlotEnum.Offhand)) return;
                // -passive
                if (actorToUpgrade.SkillSystem.PassiveSkillList.Count >= Player.CampUpgradeData.PassiveSlotCount && newSkill.Slot == Skill.SlotEnum.Passive) return;
            }
            // Blacklist check
            // if (newSkill.Tags.GetTagList().FindAll(tag => actorToUpgrade.BlacklistedTags.Contains(tag)).Count > 0) return;
            //if (actorToUpgrade.IsPlayer() && newSkill.Slot == Skill.SlotEnum.Item) return;
            if (newSkill.Slot == Skill.SlotEnum.Item) return;

            AddNewSkill(newSkill, newSkillMult);
        });

        // NEW SKILL UPGRADES
        if (isPlayer/* || actorToUpgrade.InnateSkillList.Count == 0*/)
        {
            BaseSkillList.ForEach(newSkill =>
            {
            // FILTERS
            //
            // NPC Max Skill Count
            if (!isPlayer && (actorToUpgrade.SkillSystem.SkillList.Count - actorToUpgrade.StartingSkillCount) >= maxSkillCount) return;
            //
            // If npc, skill must be usable by npcs
            if (!isPlayer && !newSkill.IsUsableByNPCs) return;
            //
            // If Player skill must be unlocked
            var unlockedSkillList = Player.PlayerData.GetUnlockedSkillList();
                if (actorToUpgrade.IsPlayer() && !unlockedSkillList.Contains(newSkill.name) && !unlockedSkillList.Contains("all")) return;
            //
            // If no damage skills -> new skill must do damage
            if (!hasDamageSkill && newSkill.Stats.Damage.Value <= 0f) return;
            //
            // Must be valid first skill
            if (actorToUpgrade.SkillSystem.SkillList.Count == 0 && newSkill.IsInvalidFirstSkill) return;
            //
            // Actor cannot already have skill
            if (newSkill.Slot != Skill.SlotEnum.Item && skillSystem.HasSkill(newSkill)) return;
            //
            // Skill Prereq check
            if (!newSkill.ArePrerequisitesMet(actorToUpgrade)) return;
            //
            // Slotsfull check
            if (isPlayer)
                {
                // -active
                if (actorToUpgrade.SkillSystem.ActiveSkillList.Count >= Player.CampUpgradeData.MainSlotCount && (newSkill.Slot == Skill.SlotEnum.Main || newSkill.Slot == Skill.SlotEnum.Offhand)) return;
                // -passive
                if (actorToUpgrade.SkillSystem.PassiveSkillList.Count >= Player.CampUpgradeData.PassiveSlotCount && newSkill.Slot == Skill.SlotEnum.Passive) return;
                }
            // Blacklist check
            // if (newSkill.Tags.GetTagList().FindAll(tag => actorToUpgrade.BlacklistedTags.Contains(tag)).Count > 0) return;
            //if (actorToUpgrade.IsPlayer() && newSkill.Slot == Skill.SlotEnum.Item) return;
            if (newSkill.Slot == Skill.SlotEnum.Item) return;

            // Weight
            float weightMult = 1f / 3f;// newSkill weight
            weightMult /= 2f;
            weightMult *= actorToUpgrade.NewSkillAffinity;
            float weight = Constants.RarityToWeight(newSkill.Rarity) * weightMult;

            // Rarity Flip
            if (minRarity > 0)
                {
                    weight = weight.Remap(0f, 1f, minRarity, 1f);
                }

                weightMult *= newSkillMult;

            // Tag Weight
            /*
            weight *= actorToUpgrade.Tags.CalculateWeightMultiplier(newSkill.Tags, tagAffinityMult);
                if (newSkill.Tags.GetTagList().Count == 0)
                {
                    weight *= 2f;
                }
            */

            //Debug.Log(newSkill.Name + " : " + weight);

            // Add
            AddNewSkill(newSkill, weight);
            });
        }

        // SKILL UPGRADES
        if (hasDamageSkill)
        {
            actorSkillList.ForEach(actorSkill =>
            {
            // Skill Upgrade list
            var skillUpgradeList = actorSkill.GetUpgradeListClone();

            // Skill Upgrades Loop
            for (int i = 0; i < skillUpgradeList.Entries.Count; i++)
            {
                // Rarity Flip
                if (minRarity > 0) skillUpgradeList.Entries[i].Weight = skillUpgradeList.Entries[i].Weight.Remap(0f, 1f, minRarity, 1f);

                // Tag Weight
                //skillUpgradeList.Entries[i].Weight *= actorToUpgrade.Tags.CalculateWeightMultiplier(skillUpgradeList.Entries[i].Item.SourceSkill.Tags, tagAffinityMult * 0.5f);
            }

            // Add
            weightedUpgradeList.AddRange(skillUpgradeList);
            });
        }

        // RETURN
        return weightedUpgradeList;
    }
}
