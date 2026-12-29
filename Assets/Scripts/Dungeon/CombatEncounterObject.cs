using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class CombatEncounterObject : MonoBehaviour
{
    [SerializeField] AudioClip _finalBossWinAudio;
    [SerializeField] AudioClip _bossWinAudio;
    bool _playedWinAudio = false;
    public bool IsEncounterOver { get; private set; }
    WeightedList<Actor> _enemyTable = new();
    WeightedList<Actor> _bossTable = new();
    List<Actor> _enemyList = new();
    List<SimpleNPCBrain> _enemyBrainList = new();
    [SerializeField] TagCollection _tagBiasDebug = new();

    public bool AreEnemiesDefeated() => _enemyList == null || _enemyList.Count == 0;
    public List<Actor> GetEnemies() => _enemyList;

    public void SpawnEncounter(float mult = 1f)
    {
        if (DungeonManager.I.MainDungeonData.Coordinate.y == 0)
        {
            Destroy(this.gameObject);
            return;
        }

        List<Actor> newEnemiesList = new();
        _spawnNum++;
        Random.InitState(DungeonManager.I.MainDungeonData.GetSeed());

        var dungeonData = DungeonManager.I.MainDungeonData;

        // Init

        // CALCULATE BUDGET
        float budget = PlayerManager.I.PlayerList.Count * (DungeonManager.I.MainDungeonData.Coordinate.y).ClampMin(0);

        // nerf
        if(PlayerManager.I.PlayerList.Count <= 1) budget = (budget * 0.9f).ClampMin(1f);

        // Multiplayer Difficulty Bonus
        budget *= PlayerManager.I.PlayerList.Count.Remap(1f, 2f, 1f, 1.1f, false);

        //budget += ((float)dungeonData.Biome).Remap(1f, 3f, 1f, 2f, false);


        int loopRoomLength = DungeonManager.I.GetLoopRoomCount();
        budget *= DungeonManager.I.MainDungeonData.EliteTier > 0 ? 1.1f : 1f; // Elite
        budget *= _isBoss ? 1.2f : 1f; // Boss
        budget *= _isFinalBoss ? 1.3f : 1f; // Final Boss
        budget *= DungeonManager.I.MainDungeonData.RunLoop.Remap(0f, 1f, 1f, 1.2f, false).ClampMin(1f); // Loop Increase
        budget *= ((DungeonManager.I.MainDungeonData.Coordinate.y - 1) % loopRoomLength).Remap(0f, loopRoomLength-1f, 1f, 1.1f); // Ramp up over loop

        budget *= DungeonManager.I.GetLootMult();

        budget *= mult;

        budget += (DungeonManager.I.MainDungeonData.EliteTier * 1f);
        budget += 1f * DungeonManager.I.MainDungeonData.RunLoop;
        budget += 0.25f * (DungeonManager.I.MainDungeonData.RunTier - 1f);

        budget = budget.ClampMin(1);


        Vector2 playerPos = PlayerManager.I.PlayerList.Count > 0? PlayerManager.I.PlayerList[0].Actor.transform.position : Vector2.zero;
        Debug.Log("COMBAT ENCOUNTER: " + budget.ToString());

        // Encounter Tag Bias
        TagCollection encounterTagBias = new();
        /*
        int tagBiasCount = Random.Range(1, 4);
        int tagBiasMag = 10;
        for(int i = tagBiasCount; i > 0; i--)
        {
            var tagArray = Enum.GetValues(typeof(TagCollection.TagType));
            var tagType = (TagCollection.TagType)tagArray.GetValue(Random.Range(0, tagArray.Length));
            encounterTagBias.AddTag(tagType, tagBiasMag);
        }
        _tagBiasDebug = encounterTagBias;
        DungeonManager.I.Data.Tags = encounterTagBias;
        */

        // ENEMIES
        //
        // Weight enemy Types
        var enemyTable = new WeightedList<Actor>();
        int period = 3;
        int floorNum = dungeonData.Coordinate.y;
        int runTier = dungeonData.RunTier;
        int biomeIndex = (int)dungeonData.Biome;
        int roomLevelBonus = period * ((runTier - 1) + (biomeIndex - 1));
        int roomLevel = floorNum + roomLevelBonus;
        _enemyTable.Entries.ForEach(enemyEntry =>
        {
            float weight = enemyEntry.Weight;

            var biomeMult = DungeonManager.I.MainDungeonData.Biome switch
            {
                DungeonManager.BiomeEnum.Forest => enemyEntry.Item.WildsAffinity,
                DungeonManager.BiomeEnum.Cave => enemyEntry.Item.UndergroundAffinity,
                DungeonManager.BiomeEnum.Dungeon => enemyEntry.Item.DungeonAffinity,
                _ => 1f
            };
            float baseMinAffinity = 0.25f;// 0.01f; // 0.2f
            biomeMult = biomeMult < 0? biomeMult.Remap(-1f, 0f, 0f, baseMinAffinity) : biomeMult.Remap(0f, 1f, baseMinAffinity, 1f);
            weight *= biomeMult.Clamp01();
            weight *= enemyEntry.Item.RarityMult;

            int enemyTier = enemyEntry.Item.Tier;
            int enemySpawnLevel = enemyTier * period;
            if (roomLevel < enemySpawnLevel) weight = 0; // Higher Level Enemies have very rare chances of spawning

            if (enemyTier < (runTier - 1)) weight *= 0.5f;
            
            enemyTable.Add(enemyEntry.Item, weight);
        });
        //
        // Select enemy types

        var typeTable = new WeightedList<Actor>();
        List<Actor> spawnedBossList = new();
        //var enemyTable = _enemyTable.Clone();
        int typeCount = Random.Range(1, 4 + 1);
        if (Random.value < 0.5f) typeCount++;
        if (typeCount == 1 && Random.value < 0.5f) typeCount++;
        if (Random.value < 0.125f) typeCount *= 2;
        typeCount += DungeonManager.I.MainDungeonData.RunTier - 1;
        for(int i = 0; i < typeCount && enemyTable.Entries.Count > 0; i++)
        {
            var selectedEntry = enemyTable.SelectAndRemoveEntry();
            if (selectedEntry == null) break;
            typeTable.Add(selectedEntry.Item, selectedEntry.Weight.Remap(0f, 1f, 0.5f, 1f, false));
        }
        //
        // Spawn Enemies
        int max = (int)(2 + (budget / 3f)).ClampMin(1);
        //int absoluteMax = (int)DungeonManager.I.Data.RoomNumber.Remap(0f, 10f, 3f, 4f, false) * PlayerManager.I.PlayerList.Count;
        //if (DungeonManager.I.Data.IsElite) absoluteMax = (int)(absoluteMax * 1.5f);
        //if (_isBoss) absoluteMax = (absoluteMax / 2).ClampMin(1);
        //max = Mathf.Min((int)budget, absoluteMax);
        var data = DungeonManager.I.MainDungeonData;
        int enemyCount = Random.Range(1, 1 + max);
        //if (enemyCount == 1) enemyCount = Random.Range(1, 1 + max);
        if (enemyCount == 1) enemyCount++;
        if (_isFinalBoss) enemyCount = (int)(0.25f * enemyCount);
        if (_isBoss) enemyCount = (int)(0.25f * enemyCount);
        enemyCount *= PlayerManager.I.PlayerList.Count;
        //enemyCount = enemyCount.ClampMin(2);
        if (Random.value < 0.5f) enemyCount += 1;
        enemyCount = enemyCount.ClampMin(1);
        //if (data.IsBoss && Random.value < 0.5f) enemyCount += 1;
        //Debug.Log($"Enemy Count??? {enemyCount} / {max}");
        for(float encounterCount = 0; encounterCount < enemyCount && budget >= 1f + 0.25f * encounterCount; encounterCount += 0)
        {
            var selectedTypeActor = typeTable.SelectItem();
            if ((_isBoss || _isFinalBoss) && encounterCount == 0)
            {
                // Final Boss
                int bossIndex = (DungeonManager.I.MainDungeonData.RunTier - 1 + ((DungeonManager.I.MainDungeonData.Coordinate.y - 5) / 5)) % _bossTable.Entries.Count;
                selectedTypeActor = _bossTable.SelectItem();// _bossTable.Entries[bossIndex].Item; // _bossTable.SelectItem();
                Debug.Log("Selected Boss: " + selectedTypeActor.name);
            }
            else
            {
                // Default Selection
                for (int k = 0; k < 50; k++)
                {
                    if (selectedTypeActor.Difficulty <= budget) break;
                    selectedTypeActor = typeTable.SelectItem();
                }
            }

            // 0, 0.2, 0.4, 0.6, 0.8
            // 2
            // 0, 0.1, 0.2, 0.3, 0.4
            // 1

            // Spawn Actor
            float cost = selectedTypeActor.Difficulty + 0.1f * (encounterCount).ClampMin(0);// + 0.2f * (i).ClampInt(0, 1);// 0.1f * (i).ClampMin(0); // 0.25f;
            budget -= cost;
            encounterCount += selectedTypeActor.EncounterCount;
            //Debug.Log("Spawning " + selectedTypeActor.gameObject.name + " for " + cost.ToString());
            Vector2 spawnPos = SpawnSystem.GetRandomEmptyPosAvoidingCircle(Vector2.zero, 1f, playerPos, 5f);
            var actor = Instantiate(selectedTypeActor, spawnPos, Quaternion.identity, DungeonManager.I.DungeonTransform).GetComponent<Actor>();
            newEnemiesList.Add(actor);

            // Encounter Tag Bias
            actor.Tags.AddTags(encounterTagBias);

            // Selected boss
            if (_isFinalBoss && encounterCount == 0)
            {
                spawnedBossList.Add(actor);
            }

            // Brain Difficulty
            {
                var brain = actor.GetComponent<SimpleNPCBrain>();
                if (brain != null)
                {
                    brain.Difficulty = 0.9f;
                    brain.Difficulty *= DungeonManager.I.MainDungeonData.RunTier.Remap(1f, 3f, 1f, 1.25f);
                }
            }

            // Base Upgrade
            var upgrades = UpgradeManager.I.GetUpgradeOptions(actor);
            //Debug.Log("Base Upgrade " + upgrades[0].GetTitle());
            if (upgrades.Count > 0) upgrades[0].ApplyUpgrade();
        }
        //
        // Select Boss
        WeightedList<Actor> _upgradeAffinityList = new();
        bool selectedBoss = _spawnNum > 1;
        newEnemiesList.ForEach(enemy =>
        {
            bool isBoss = spawnedBossList.Contains(enemy) || ((_isBoss || _isFinalBoss) && !selectedBoss);
            float affinityMult = isBoss ? 10f : 1f;
            if (isBoss && !selectedBoss)
            {
                selectedBoss = true;
                enemy._initScale *= 1.25f;
                enemy.Stats.HealthMax.AddModifier(new Kryz.Stats.StatModifier(0.5f, Kryz.Stats.StatModType.PercentMult, new string[] { "Boss" }));
                enemy.Stats.SetHealthPercent(1f);
                enemy.IsBoss = true;
                Debug.Log($"BOSS: {enemy.GetName()}");

                // Brain Update
                var brain = enemy.GetComponent<SimpleNPCBrain>();
                if (brain != null)
                {
                    brain.Difficulty *= 1.25f;
                }                
            }
            _upgradeAffinityList.Add(enemy, affinityMult * enemy.UpgradeAffinity);
        });
        //
        // Upgrade Enemies
        while (budget > 0)
        {
            if(budget < 1)
            {
                Random.InitState(System.DateTime.Now.Ticks.GetHashCode());
                var randVal = Random.value;
                //Debug.Log($"Enemy Budget Bonus? {randVal} < {budget} (budget) Floor {DungeonManager.I.Data.Coordinate.y}");
                if(!(randVal < budget))
                {
                    break;
                }
                else
                {
                    Debug.Log($"!!! Enemy Upgrade Bonus!!!");
                }
            }

            var enemyToUpgrade = _upgradeAffinityList.SelectItem();

            // Upgrade
            float upgradeCost = 1f;
            float rarityFlip = Random.value < 0.25f ? 10f : 0f;
            float newSkillMult = Random.value < 0.5f ? 1000f : 1f;
            var upgrades = UpgradeManager.I.GetUpgradeOptions(enemyToUpgrade, rarityFlip: rarityFlip, newSkillMult: newSkillMult);
            if (upgrades.Count > 0)
            {
                if (upgrades[0].SourceSkill.Slot == Skill.SlotEnum.Item) upgradeCost = 0.5f;
                //Debug.Log("Applying Upgrade " + upgrades[0].GetTitle());
                upgrades[0].ApplyUpgrade();
            }

            // Hp
            //enemyToUpgrade.Stats.HealthMax.BaseValue += Constants.ActorStats.HealthGain;
            //enemyToUpgrade.Stats.SetHealthPercent(1f);

            
            

            budget -= upgradeCost;
        }

        newEnemiesList.ForEach(enemy =>
        {
            enemy.Stats.SetHealthPercent(1f);
        });

        _enemyList.AddRange(newEnemiesList);
        _enemyList.ForEach(enemy =>
        {
            _enemyBrainList.Add(enemy.GetComponent<SimpleNPCBrain>());
        });

        // TEST: Boss Intro
        if(DungeonManager.I.MainDungeonData.IsBoss || DungeonManager.I.MainDungeonData.IsFinalBoss)
        {
            StartCoroutine(BossIntroCo());
            IEnumerator BossIntroCo()
            {
                yield return null;

                // Disable Actors
                List<Actor> bossActors = new();
                var actors = FindObjectsByType<Actor>(FindObjectsSortMode.None);
                foreach (var actor in actors)
                {
                    actor.IsActive = false;
                    if (actor.IsBoss) bossActors.Add(actor);
                }
                var boss = bossActors[0];
                yield return new WaitForSecondsRealtime(0.75f);

                // Camera to boss
                CameraManager.I.OverrideTarget = boss.transform;
                CameraManager.I.Zoom(0.75f, this);
                yield return new WaitForSecondsRealtime(1f);

                // Intro Flourish / Roar
                boss.SFX.PlayAudio();
                yield return new WaitForSecondsRealtime(2f);

                // Resume Normal Gameplay
                foreach (var actor in actors)
                {
                    actor.IsActive = true;
                }
                CameraManager.I.OverrideTarget = null;
                CameraManager.I.Zoom(1f, this);
                yield return null;
            }
        }
    }

    float _spawnTick;
    float _spawnTime = 30f;
    int _spawnNum = 0;

    bool _isBoss;
    bool _isFinalBoss;

    private void Start()
    {
        _isBoss = DungeonManager.I.MainDungeonData.IsBoss;
        _isFinalBoss = DungeonManager.I.MainDungeonData.IsFinalBoss;

        LoadTables();
        SpawnEncounter();
        DungeonManager.I.CombatEncounter = this;
    }

    void LoadTables()
    {
        _enemyTable.AddRange(Resources.LoadAll<Actor>("Actor/Enemy"), 1f);
        _bossTable.AddRange(Resources.LoadAll<Actor>("Actor/Boss"), 1f);
    }

    private void FixedUpdate()
    {
        var dungeonData = DungeonManager.I.MainDungeonData;

        // Boss Defeat all on Death
        if(!IsEncounterOver && _enemyList.Count > 0)
        {
            if(DungeonManager.I.MainDungeonData.IsBoss || DungeonManager.I.MainDungeonData.IsFinalBoss)
            {
                bool isBossAlive = false;
                for (int i = 0; i < _enemyList.Count; i++)
                {
                    if (_enemyList[i].IsBoss)
                    {
                        isBossAlive = true;
                        break;
                    }
                }

                if (!isBossAlive)
                {
                    foreach (var enemy in _enemyList)
                    {
                        enemy.Kill();
                    }
                }
            }
        }

        // Wave Spawner
        if (!IsEncounterOver && _enemyList.Count > 0)
        {
            bool isPlayersDetected = _enemyBrainList.FindAll(enemyBrain => enemyBrain.State != "Idle").Count > 0;
            float reinforcementSpeed = isPlayersDetected ? 1f : 0.25f;
            float reinforcementTime = 59f + (DungeonManager.I?.MainDungeonData?.Coordinate.y ?? 0f);

            _spawnTick += reinforcementSpeed * Time.fixedDeltaTime;
            _spawnTime = reinforcementTime;// (_spawnNum).Remap(1f, 3f, reinforcementTime, reinforcementTime * 0.5f);
            if (_spawnTick >= _spawnTime)
            {
                _spawnTick = 0f;
                var difMult = (_spawnNum).Remap(1f, 5f, 0.1f, 1f, false);
                SpawnEncounter(difMult);
            }
        }

        for(int i = 0; i < _enemyList.Count; i++)
        {
            if(_enemyList[i] == null || !_enemyList[i].IsAlive)
            {
                _enemyList.RemoveAt(i);
                _enemyBrainList.RemoveAt(i);
                i--;
            }
        }

        if(_enemyList.Count == 0 && !IsEncounterOver)
        {
            IsEncounterOver = true;
            DungeonManager.I.SpawnPortals();
            this.DelayedInvoke(0.5f, () =>
            {
                if (DungeonManager.I.IsGameOver || PlayerManager.I.AreAllPlayersDead()) return;
                foreach (var player in PlayerManager.I.PlayerList)
                {
                    if (player && player.Actor) player.Actor.Rest();
                }
            });

            if(_isFinalBoss && !DungeonManager.I.GetHasCollectedRelic())
            {
                var biome = DungeonManager.I.MainDungeonData.Biome;
                var tier = DungeonManager.I.MainDungeonData.RunTier;
                DungeonManager.IncreaseMaxTier(biome);
                DungeonManager.I.BeatMap();
                //DungeonManager.SetHasCollectedRelic(biome, tier);
                //Player.PlayerData.Relics += 1;
            }

            if (!_playedWinAudio && (_isBoss || _isFinalBoss))
            {
                this.DelayedInvoke(0.375f, () =>
                {
                    var clip = _bossWinAudio;
                    if (DungeonManager.I.MainDungeonData.IsFinalBoss) clip = _finalBossWinAudio;
                    AudioSpawner.PlayAudio(clip);
                    _playedWinAudio = true;
                });
            }
        }
    }
}
