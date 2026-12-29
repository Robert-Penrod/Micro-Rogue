using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class DungeonManager : Singleton<DungeonManager>
{
    [field: SerializeField] public int BossesDefeated { get; private set; }
    [field: SerializeField] public int FinalBossesDefeated { get; private set; }

    [SerializeField] Transform _hub;
    [SerializeField] GameObject _roomGeneratorPrefab;
    [SerializeField] GameObject _encounterGeneratorPrefab;
    [SerializeField] GameObject _portalPrefab;

    public CombatEncounterObject CombatEncounter = null;

    [SerializeField] Material _wallMat;
    [SerializeField] Material _floorMat;

    public bool IsEncounterOver { get; private set; }
    public bool IsRunStarted { get; private set; }
    public bool IsGameOver;
    public bool IsRunActive => IsRunStarted && !IsGameOver;
    
    public Transform DungeonTransform { get; private set; }
    PlayerManager _playerManager;

    bool _isPortalVoteReady => _playerManager.PlayerList.Exists(p => p.Actor && p.Actor.IsAlive) &&
        !_playerManager.PlayerList.Exists(p => p.Actor && p.Actor.IsAlive && p.SelectedPortal == null);

    public Portal SelectedPortal { get; private set; }
    public float PortalPercent { get; private set; }

    [SerializeField] AudioClip _portalFinishSound;

    // Events
    public Action OnDungeonDataChanged;
    public Action OnPortalTransitionStart;
    public Action OnGenerateLevel;

    public enum BiomeEnum { Forest = 1, Cave = 2, Dungeon = 3 }
    public Sprite WildsIcon;
    public Sprite UndergroundIcon;
    public Sprite DungeonIcon;
    public BiomeData _wildsData;
    public BiomeData _undergroundData;
    public BiomeData _dungeonData;
    public BiomeData GetBiomeData()
    {
        return MainDungeonData.Biome switch
        {
            BiomeEnum.Forest => _wildsData,
            BiomeEnum.Cave => _undergroundData,
            BiomeEnum.Dungeon => _dungeonData,
            _ => null
        };
    }

    public Sprite GetBiomeSprite(BiomeEnum biome)
    {
        Sprite sprite = biome switch
        {
            BiomeEnum.Forest => WildsIcon,
            BiomeEnum.Cave => UndergroundIcon,
            BiomeEnum.Dungeon => DungeonIcon,
            _ => null
        };
        return sprite;
    }
    public Color GetBiomeColor(BiomeEnum biome)
    {
        Color c = biome switch
        {
            BiomeEnum.Forest => Color.green,
            BiomeEnum.Cave => Color.grey,
            BiomeEnum.Dungeon => Color.blue,
            _ => Color.black
        };
        c = c.SetSaturation(0.7f * c.GetSaturation());
        return c;
    }

    [System.Serializable]
    public class RunInfo
    {
        public int GemsCollected = 0;
        public float RunTime;
    }
    public RunInfo RunInfoData = new();
    public bool IsRunTimerRunning()
    {
        bool isTimerRunning = IsRunStarted;
        isTimerRunning = isTimerRunning && !UpgradeManager.I.IsUpgrading;
        isTimerRunning = isTimerRunning && !(CombatEncounter != null && CombatEncounter.AreEnemiesDefeated());
        isTimerRunning = isTimerRunning && !PlayerManager.I.AreAllPlayersDead();
        return isTimerRunning;
    }

    public float GetLootMult()
    {
        int biomeIndex = (int)MainDungeonData.Biome;
        int tier = MainDungeonData.RunTier;
        float lootMult = 1f;
        lootMult *= biomeIndex.Remap(1f, 2f, 1f, 1.1f, false);
        lootMult *= tier.Remap(1f, 2f, 1f, 1.1f, false);
        return lootMult;
    }

    public int GetLoopRoomCount()
    {
        return MainDungeonData.RunTier.ClampMin(1) * 5;
    }

    public float GetLoopPercent()
    {
        int loopCount = GetLoopRoomCount();
        float remainder = MainDungeonData.Coordinate.y % loopCount;
        return remainder == 0? 1f : (remainder / loopCount);
    }

    public void SetBiomeWilds()
    {
        MainDungeonData.Biome = BiomeEnum.Forest;
        GenerateRandomizedRoom();
    }
    public void SetBiomeUnderground()
    {
        MainDungeonData.Biome = BiomeEnum.Cave;
        GenerateRandomizedRoom();
    }
    public void SetBiomeDungeon()
    {
        MainDungeonData.Biome = BiomeEnum.Dungeon;
        GenerateRandomizedRoom();
    }

    void GenerateRandomizedRoom()
    {
        StartCoroutine(GenerateLevel_Co(System.DateTime.Now.Ticks.GetHashCode()));
    }

    public DungeonData MainDungeonData;
    public DungeonData PreviousData;

    private void Start()
    {
        UpdateBiomeTextures();
        Player.PlayerData.OnGemChange += (delta) =>
        {
            if (IsRunStarted)
            {
                RunInfoData.GemsCollected += delta;
            }
        };
        //GenerateRandomizedRoom();
    }

    public static int GetMaxTier(BiomeEnum biomeType)
    {
        return PlayerPrefs.GetInt($"MaxTier_{biomeType}", 1);
    }
    public static void IncreaseMaxTier(BiomeEnum biomeType)
    {
        int maxTier = GetMaxTier(biomeType) + 1;
        if (maxTier > 3) maxTier = 3;
        PlayerPrefs.SetInt($"MaxTier_{biomeType}", maxTier);
        PlayerPrefs.SetInt("SelectedTier", maxTier);
    }
    public static bool GetHasCollectedRelic(BiomeEnum biomeType, int tier, int bossIndex)
    {
        return PlayerPrefs.GetInt($"Relic_{biomeType}_{tier}_{bossIndex}", 0) > 0;
    }
    public int GetLoopsToNextRelic()
    {
        if (IsRelicInCurrentLoop())
        {
            Debug.Log("There is relic in loop: " + DungeonManager.I.MainDungeonData.RunLoop);
            return 0;
        }

        int loops = 0;
        for(int i = 1; i < 100; i++)
        {
            loops++;
            bool collectedRelic = GetHasCollectedRelic(MainDungeonData.Biome, MainDungeonData.RunTier, DungeonManager.I.MainDungeonData.RunLoop + i);
            if (!collectedRelic) break;
        }
        return loops;
    }
    public bool GetHasCollectedRelic()
    {
        return GetHasCollectedRelic(MainDungeonData.Biome, MainDungeonData.RunTier, DungeonManager.I.FinalBossesDefeated);
    }
    public bool IsRelicInCurrentLoop()
    {
        return !GetHasCollectedRelic(MainDungeonData.Biome, MainDungeonData.RunTier, DungeonManager.I.MainDungeonData.RunLoop);
    }
    public void SetHasCollectedRelic(int bossIndex)
    {
        SetHasCollectedRelic(MainDungeonData.Biome, MainDungeonData.RunTier, bossIndex);
    }
    public static void SetHasCollectedRelic(BiomeEnum biomeType, int tier, int bossIndex)
    {
        PlayerPrefs.SetInt($"Relic_{biomeType}_{tier}_{bossIndex}", 1);
    }

    public static BiomeEnum SampleBiome(int seed, Vector2Int coord, int runTier)
    {
        return runTier switch
        {
            1 => BiomeEnum.Forest,
            2 => BiomeEnum.Cave,
            3 => BiomeEnum.Dungeon,
            _ => BiomeEnum.Forest
        };

        int biomeIndex = ((5 * (runTier-1)) + (coord.y - 1)) % 15; // (1, 15, 30) -> (1, 1, 0)
        if(biomeIndex <= 4)
        {
            return BiomeEnum.Forest;
        }
        else if(biomeIndex <= 9)
        {
            return BiomeEnum.Cave;
        }
        else
        {
            return BiomeEnum.Dungeon;
        }

        Random.InitState(seed.GetHashCode());
        int bossFloor = 5;
        int size = 16;      // resolution (keep low, gizmos are expensive)
        float scale = 6f;   // noise scale
        float offset = 1000 * Random.Range(1f, 5f);

        float wildsValue = Mathf.PerlinNoise(
                    (offset + coord.x) / (float)size * scale,
                    (offset + coord.y) / (float)size * scale
                );
        float undergroundValue = Mathf.PerlinNoise(
                    (offset * 0.25f + coord.x) / (float)size * scale,
                    (offset * 4.25f + coord.y) / (float)size * scale
                );
        float dungeonValue = Mathf.PerlinNoise(
                    (offset * 9.45f + coord.x) / (float)size * scale,
                    (offset * 3.15f + coord.y) / (float)size * scale
                );
        undergroundValue *= coord.y.Remap(1f, bossFloor, 0f, 1f);
        dungeonValue *= coord.y.Remap(1f, 2f * bossFloor, 0f, 1f);
        float maxValue = Mathf.Max(wildsValue, undergroundValue, dungeonValue);

        if(wildsValue == maxValue)
        {
            return BiomeEnum.Forest;
        }
        else if(undergroundValue == maxValue)
        {
            return BiomeEnum.Cave;
        }
        else if(dungeonValue == maxValue)
        {
            return BiomeEnum.Dungeon;
        }

        return BiomeEnum.Forest;
    }

    #region GenerateLevel()
    /*
    public void GenerateLevel()
    {
        if(_hub != null) _hub.gameObject.SetActive(false);
        StartCoroutine(GenerateLevel_Co());
    }
    */

    public void UpdateBiomeTextures()
    {
        Random.InitState(MainDungeonData.GetSeed());
        var biomeData = MainDungeonData.Biome switch
        {
            BiomeEnum.Forest => _wildsData,
            BiomeEnum.Cave => _undergroundData,
            BiomeEnum.Dungeon => _dungeonData
        };

        int textureIndex = (((5 * (MainDungeonData.RunTier - 1).ClampMin(0)) + (MainDungeonData.Coordinate.y).ClampMin(0)) / 5);
        //Debug.Log("TEXTUREINDEX: " + textureIndex);
        int wallIndex = textureIndex % biomeData._textures.Count;
        int floorIndex = (textureIndex + 1) % biomeData._textures.Count;
        _wallMat.SetTexture("_Texture", biomeData._textures[wallIndex].texture);
        _wallMat.SetVector("_Offset", new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
        _floorMat.SetTexture("_Texture", biomeData._textures[floorIndex].texture);
        _floorMat.SetVector("_Offset", new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
    }

    IEnumerator GenerateLevel_Co(int seed = 0)
    {
        //Debug.Log("Generating Level?");
        if(DungeonTransform == null) DungeonTransform = new GameObject("Dungeon").transform;

        PlayerPrefs.SetInt("LastBiomeIndex", (int)MainDungeonData.Biome);
        //Debug.Log("Saving Last Biome: " + Data.Biome);

        // Clear Dungeon
        foreach (Transform t in DungeonTransform)
            Destroy(t.gameObject);

        // Texture
        UpdateBiomeTextures();

        // Generator Instantiations
        Random.InitState(MainDungeonData.GetSeed());
        Instantiate(_roomGeneratorPrefab, DungeonTransform);
        yield return new WaitForFixedUpdate();

        OnGenerateLevel?.Invoke();
    }
    #endregion

    #region Init
    protected override void Awake()
    {
        base.Awake();
        _playerManager = PlayerManager.I;
        if (DungeonTransform == null) DungeonTransform = new GameObject("Dungeon").transform;
        MainDungeonData.Biome = (BiomeEnum)PlayerPrefs.GetInt("LastBiomeIndex", 1);
    }
    #endregion
    
    void OnDrawGizmos()
    {
        // For dev preview only: Running this seeds randomness to same value every frame
        /*
        int size = 16;      // resolution (keep low, gizmos are expensive)
        float scale = 6f;   // noise scale
        float spacing = 0.3f;
        float offset = 1000;

        for (int y = 0; y < size * 2; y++)
            for (int x = -size; x < size; x++)
            {
                Color c = Color.white;
                var biome = DungeonManager.SampleBiome(DungeonManager.I?.Data.Seed ?? 0, new Vector2Int(x, y));
                switch (biome)
                {
                    case BiomeEnum.Wilds:
                        c = Color.green;
                        break;
                    case BiomeEnum.Underground:
                        c = Color.grey;
                        break;
                    case BiomeEnum.Dungeon:
                        c = Color.blue;
                        break;
                }

                if(y > 0)
                {
                    if(y % 5 == 0)
                    {
                        c = c.Lerp(Color.red, 0.5f);
                    }
                }
                else
                {
                    c = c.Lerp(Color.white, 0.75f);
                }

                Gizmos.color = c;

                Gizmos.DrawCube(
                    transform.position + new Vector3(x * spacing, y * spacing, 0),
                    Vector3.one * spacing
                );
            }
        */
    }

    private void Update()
    {
        HandlePortalTick();
        if(IsRunTimerRunning()) RunInfoData.RunTime += Time.deltaTime;
    }

    public void StartGame()
    {
        MainDungeonData.DungeonSeed = System.DateTime.Now.Ticks.GetHashCode();

        CameraManager.I.LockOnCamera();

        if (PlayerManager.I.PlayerList.Count == 0)
        {
            PlayerManager.I.CreateFirstPlayer();
        }

        // TROVE Upgrade
        int troveValue = 10;
        int troveUpgradeCount = Player.GetUnlockedStringsList().FindAll(x => x.Equals("Trove")).Count;
        int startingGold = troveValue * troveUpgradeCount;
        PlayerManager.I.PlayerList.ForEach(player =>
        {
            player.Data.Gold += startingGold;
            player.Actor.InitUpgradeStrings();
        });

        this.DelayedInvoke(-1, () =>
        {
            if (IsRunStarted) return;

            // Starting Gold
            PlayerManager.I.PlayerList.ForEach(player =>
            {
                player.Data.Gold += Player.CampUpgradeData.HordeStartingGold;
            });

            Debug.Log("Starting Game");
            IsRunStarted = true;
            IsGameOver = false;

            Debug.Log("DM Used Portal");
            TravelPortal();

            PlayerPrefs.SetInt("IsInvDirty", 1);

            OnDungeonDataChanged?.Invoke();
        });
    }



    #region Portal
    public void SpawnPortals()
    {
        // Boss Tracking
        BossesDefeated += MainDungeonData.BossTier + MainDungeonData.FinalBossTier;
        FinalBossesDefeated += MainDungeonData.FinalBossTier;

        // Init/Coroutine
        IsEncounterOver = true;
        StartCoroutine(SpawnPortals_Co());
        IEnumerator SpawnPortals_Co()
        {
            // Init
            Random.InitState(MainDungeonData.GetSeed());
            var portalList = new List<Portal>();
            int portalCount = 1;

            // Roll for more than 1 portal
            if (MainDungeonData.Coordinate.y >= 3 && Random.value < 0.5f) portalCount++;

            // Handle randomized x offset on even number of portals
            int offset = portalCount % 2 != 0 ? 0 : -Random.Range(0, 2);

            // TODO: Outdated boss detection?, limit portals to 1 when next encounter is garaunteed boss
            if ((MainDungeonData.Coordinate.y + 1) % 5 == 0) portalCount = 1; // Boss Portal

            // Spawn Portal Loop
            for (int i = 0; i < portalCount; i++)
            {
                Random.InitState($"{MainDungeonData.GetSeed()}_{i}".GetHashCode());
                Vector2 spawnPos = SpawnSystem.GetRandomEmptyPos(1f);
                var portal = Instantiate(_portalPrefab, spawnPos, Quaternion.identity, DungeonTransform).GetComponent<Portal>();
                portalList.Add(portal);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
            }

            // Sort portals by x position
            portalList.Sort((a, b) => (int)(b.transform.position.x - a.transform.position.x).Sign());

            // Set data of Portals
            for (int i = 0; i < portalList.Count; i++)
            {
                // Init
                var portal = portalList[i];
                var portalDungeonData = I.MainDungeonData.Clone();

                // Coordinate
                portalDungeonData.Coordinate.x = portalDungeonData.Coordinate.x + ((portalCount / 2) - i);
                if (portalCount % 2 == 0) portalDungeonData.Coordinate.x += offset;// On evens have random chance to sheft left to keep left right traversal balanced
                Debug.Log($"Spawning Portal: {portalDungeonData.Coordinate.x}, {portalDungeonData.Coordinate.y}");
                
                // Portal UpgradeCount
                int portalSkipUpgradeCount = Player.GetUnlockedStringsList().FindAll(x => x.Equals("Portal Skip")).Count;
                int upgradeCount = 1;
                for (int k = 0; k < portalSkipUpgradeCount; k++)
                {
                    if (Random.value < 0.2f) upgradeCount++;
                }
                portalDungeonData.UpgradeCount = upgradeCount;


                // MODIFIERS
                int projectedFloor = portalDungeonData.Coordinate.y + portalDungeonData.UpgradeCount;
                int finalBossFloorCount = GetLoopRoomCount();
                int bossFloorCount = 5;
                //
                // Final Boss
                portalDungeonData.FinalBossTier = (projectedFloor / ((1 + FinalBossesDefeated) * finalBossFloorCount)).ClampMin(0);
                //
                // Boss
                portalDungeonData.BossTier = portalDungeonData.FinalBossTier > 0? 0 : (projectedFloor / ((1 + BossesDefeated) * bossFloorCount)).ClampMin(0);
                //
                // Elite
                portalDungeonData.EliteTier = (portalDungeonData.FinalBossTier > 0 || portalDungeonData.BossTier > 0) ? 0 : i;

                // Set Data
                this.DelayedInvoke(-1, () =>
                {
                    portal.SetData(portalDungeonData);
                });
            }
        }
    }

    internal void BeatMap()
    {
        PlayerPrefs.SetInt($"{MainDungeonData.Biome}_{MainDungeonData.RunTier}_beaten", 1);
    }

    void TravelPortal()
    {
        //Debug.Log("Traveling Portal");
        IsEncounterOver = false;
        StartCoroutine(Coroutine());
        IEnumerator Coroutine()
        {
            // Get Info
            SelectedPortal = GetPlayerVotePortal();

            // Step data
            PreviousData = MainDungeonData.Clone();
            if (SelectedPortal != null)
            {
                MainDungeonData = SelectedPortal.DungeonData.Clone();
                OnDungeonDataChanged?.Invoke();
            }

            // Remove Prior Drops / Skill Instances
            var lootList = FindObjectsByType<Loot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Loot loot in lootList)
            {
                Destroy(loot.gameObject);
            }
            var skillInstanceList = FindObjectsByType<SkillInstance>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (SkillInstance skillInstance in skillInstanceList)
            {
                Destroy(skillInstance.gameObject);
            }

            // Destroy Portals
            foreach (Portal p in FindObjectsByType<Portal>(FindObjectsSortMode.None))
            {
                Destroy(p.gameObject);
            }

            // Floor/Upgrade
            while (MainDungeonData.UpgradeCount > 0)
            {
                yield return UpgradeManager.I.UpgradePlayers_Co();
                MainDungeonData.Coordinate.y++;
                MainDungeonData.UpgradeCount--;
                OnDungeonDataChanged?.Invoke();
            }
            //Debug.Log($"newY: {MainDungeonData.Coordinate.y}");

            // Generate Level
            if (_hub != null) _hub.gameObject.SetActive(false);
            yield return GenerateLevel_Co();

            // Teleport Players
            int seed = MainDungeonData.GetSeed();
            Random.InitState(seed);
            Vector2 spawnPos = SpawnSystem.GetRandomEmptyPos();
            Debug.DrawLine(spawnPos, (Vector3)spawnPos + Vector3.up * 10f, Color.red, 10000f);
            foreach (var player in _playerManager.PlayerList)
            {
                // Clear Scent
                player.Actor.transform.position = spawnPos;// (Vector3)SpawnSystem.GetRandomEmptyPos(spawnPos, 2f) + Vector3.forward * player.Actor.transform.position.z;
                player.SelectedPortal = null;
                player.Actor.SetInPortal(false);
                player.Actor.GetComponentInChildren<ScentSystem>(true).ClearScentSystem();

                // Shuffle Cooldowns
                new List<Skill>(player.Actor.GetComponentsInChildren<Skill>()).ForEach(playerSkill =>
                {
                    playerSkill.ShuffleCooldown();
                });
            }

            // Generate Encounter
            yield return new WaitForFixedUpdate();
            Random.InitState(MainDungeonData.GetSeed());
            Instantiate(_encounterGeneratorPrefab, DungeonTransform);
            yield return new WaitForFixedUpdate();

            // Extra
            //Debug.Log("Portaled!");
            AudioSpawner.PlayAudioWithRandPitch(_portalFinishSound, 0.2f, 1f, 1f);

            OnDungeonDataChanged?.Invoke();
        }
    }

    float _portalTick;
    void HandlePortalTick()
    {
        PortalPercent = _portalTick / Constants.DungeonStats.PortalTime;

        if (_isPortalVoteReady)
        {
            if(_portalTick == 0)
            {
                OnPortalTransitionStart?.Invoke();
            }

            SelectedPortal = GetPlayerVotePortal();
            _portalTick += Time.deltaTime;
            if(_portalTick >= Constants.DungeonStats.PortalTime)
            {
                //Debug.Log("Walked Through Portal");
                TravelPortal();
            }
        }
        else
        {
            _portalTick = 0f;
        }
    }
    Portal GetPlayerVotePortal()
    {
        if (!_isPortalVoteReady)
            return null;

        // Group by portal and compute counts
        var groups = _playerManager.PlayerList
            .Where(p => p.Actor && p.Actor.IsAlive)
            .GroupBy(p => p.SelectedPortal)
            .Select(g => new { Portal = g.Key, Count = g.Count() })
            .ToList();

        if (groups == null) return null;

        // Find the highest vote count
        int maxCount = groups.Max(g => g.Count);

        // Get all portals that have the highest count
        var topPortals = groups
            .Where(g => g.Count == maxCount)
            .Select(g => g.Portal)
            .ToList();

        int seed = MainDungeonData.GetSeed();
        foreach (var portal in topPortals)
        {
            if (portal == null) continue;
            seed = HashCode.Combine(seed, portal.name);  // or any stable property
        }
        Random.InitState(seed);

        // If only one, return it; if multiple, choose random
        return topPortals[Random.Range(0, topPortals.Count)];
    }
    #endregion
}
