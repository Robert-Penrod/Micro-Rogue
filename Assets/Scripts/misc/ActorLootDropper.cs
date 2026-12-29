using ManaSprite.EasyPooling;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Actor))]
public class ActorLootDropper : MonoBehaviour
{
    [SerializeField] float _kickForce = 1.5f;
    [SerializeField] float _angularForce = 1f;
    public WeightedList<GameObject> LootPrefabTable = new();
    public GameObject GemPrefab;
    public GameObject XpPrefab;
    public GameObject HealthPrefab;
    public GameObject BossRelicPrefab;

    Actor _actor;

    private void Awake()
    {
        _actor = GetComponent<Actor>();
        if (!_actor.IsPlayer()) _actor.OnDeath += DropLoot;
    }

    void DropLoot(Skill killingSkill)
    {
        int actorLevel = _actor.GetLevel();
        float dropCount = 1f * actorLevel;
        //if (Random.value < 0.5f) dropCount++;

        int lootingLevel = Player.GetUnlockedStringCount("Looting");
        //Debug.Log("Looting: " + lootingLevel);
        dropCount *= 1f + 0.1f * lootingLevel;

        //if (DungeonManager.I.MainDungeonData.IsBoss) dropCount *= 1.25f;
        dropCount *= DungeonManager.I.MainDungeonData.EliteTier.Remap(0, 1, 1, 1.125f);

        dropCount *= DungeonManager.I.GetLootMult();
        dropCount *= killingSkill?.Stats.Looting.Value ?? 1f;

        dropCount *= _actor.IsBoss ? 2f : 1f;

        // Camp Upgrade
        //dropCount *= Player.CampUpgradeData.LootMultiplier;

        //if (DungeonManager.I.Data.IsBoss) dropCount++;
        //dropCount += DungeonManager.I.Data.EliteTier;
        /*
        dropCount += DungeonManager.I.Data.EliteTier;
        dropCount *= DungeonManager.I.Data.EliteTier.Remap(0f, 2f, 1f, 2f);
        dropCount *= DungeonManager.I.Data.IsBoss ? 2f : 1f;
        dropCount *= DungeonManager.I.Data.RunTier.Remap(1f, 3f, 1f, 3f);
        */
        //dropCount = (int)(dropCount * Random.Range(0.5f, 2f));

        //Debug.Log($"Spawning {dropCount} loot");

        int guaranteedDrops = Mathf.FloorToInt(dropCount);
        for (int i = 0; i < guaranteedDrops; i++)
        {
            DoSpawn();
        }


        int xpDropCount = actorLevel;
        xpDropCount = (int)(xpDropCount * (_actor.IsBoss ? 2f : 1f));
        for (int i = 0; i < xpDropCount; i++)
        {
            LootDrop(XpPrefab);
            //LootDrop(HealthPrefab);
        }

        if(_actor.IsBoss && DungeonManager.I.MainDungeonData.IsFinalBoss)
        {
            if(!DungeonManager.I.GetHasCollectedRelic())
            {
                LootDrop(BossRelicPrefab);
                //DungeonManager.SetHasCollectedRelic(DungeonManager.I.MainDungeonData.Biome, DungeonManager.I.MainDungeonData.RunTier);
                //Player.PlayerData.Relics++;
            }
        }

        // Fractional drop count
        if(Random.value < (dropCount - guaranteedDrops)) DoSpawn();
    }

    void LootDrop(GameObject lootPrefab)
    {
        var spawnedLoot = lootPrefab.PooledInstantiate(transform.position);
        spawnedLoot.gameObject.SetActive(true);
        Loot.KickBody(spawnedLoot.GetComponent<Rigidbody2D>(), _kickForce, _angularForce);
    }

    void DoSpawn()
    {
        var selectedItem = ((DungeonManager.I.MainDungeonData.IsBoss && Random.value < 0.2f) || (Random.value < 0.05f * DungeonManager.I.MainDungeonData.EliteTier))? GemPrefab : LootPrefabTable.SelectItem();

        int gemCuttingLevel = Player.GetUnlockedStringCount("Gem Cutting");
        //Debug.Log("Gem Cutting: " + gemCuttingLevel);
        if(Random.value < gemCuttingLevel * 0.1f)
        {
            selectedItem = GemPrefab;
        }

        if (selectedItem == null) return;
        var lootSpawn = selectedItem.PooledInstantiate(transform.position);
        lootSpawn.gameObject.SetActive(true);

       Loot.KickBody(lootSpawn.GetComponent<Rigidbody2D>(), _kickForce, _angularForce);
    }
}
