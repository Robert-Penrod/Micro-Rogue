using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class Player : MonoBehaviour
{
    public static List<string> GetUnlockedStringsList() => new(GetUnlockedStringsArray());
    public static string[] GetUnlockedStringsArray()
    {
        return GetUnlockedString().Split(",");
    }

    public static int GetUnlockedStringCount(string s)
    {
        return new List<string>(GetUnlockedStringsArray()).FindAll(x => x.ToLower().Equals(s.ToLower())).Count;
    }

    public static string GetUnlockedString()
    {
        return PlayerPrefs.GetString("UpgradeNodeStrings", string.Empty);
    }

    public static void UnlockString(string stringToSave)
    {
        var unlockedNodeStrings = PlayerPrefs.GetString("UpgradeNodeStrings", string.Empty);
        var newString = unlockedNodeStrings;
        if (newString.Length > 0) newString += ",";
        newString += stringToSave;
        PlayerPrefs.SetString("UpgradeNodeStrings", newString);
    }

    [System.Serializable]
    public class PlayerData
    {
        public int Index;
        public Color Color;
        public int Gold
        {
            get
            {
                return _gold;// PlayerPrefs.GetInt($"{Index}_Gold", 0);
                //return _coin;
            }
            set
            {
                //PlayerPrefs.SetInt($"{Index}_Gold", value);
                _gold = value;
                OnCoinChange?.Invoke();
            }
        }
        int _gold;
        public Action OnCoinChange;
        public static int Gems
        {
            get
            {
                return PlayerPrefs.GetInt("Gems", 0);
                //return _gem;
            }
            set
            {
                var oldValue = _gem;
                _gem = value;
                PlayerPrefs.SetInt("Gems", _gem);
                OnGemChange?.Invoke(_gem - oldValue);
            }
        }
        static int _gem;
        public static Action<int> OnGemChange;
        
        public static int Relics
        {
            get
            {
                return PlayerPrefs.GetInt("Relics", 0);
            }
            set
            {
                var oldValue = _relic;
                _relic = value;
                PlayerPrefs.SetInt("Relics", value);
                OnRelicChange?.Invoke(_relic - oldValue);
            }
        }
        static int _relic;
        public static Action<int> OnRelicChange;

        public static int XP
        {
            get
            {
                return PlayerPrefs.GetInt("XP", 0);
            }
            set
            {
                var newValue = value;
                if(newValue >= XpPerLevel)
                {
                    // Level Up
                    newValue -= XpPerLevel;
                    Level++;
                    LevelShard++;

                    PlayerManager.I.HandleLevelUp();
                }

                var oldValue = XP;
                PlayerPrefs.SetInt("XP", newValue);
                OnXpChange?.Invoke(newValue - oldValue);
            }
        }
        public static Action<int> OnXpChange;
        public static float XpPercent => (float)XP / XpPerLevel;

        public static int Level
        {
            get
            {
                return PlayerPrefs.GetInt("Level", 1);
            }
            set
            {
                var oldValue = Level;
                PlayerPrefs.SetInt("Level", value);
                OnLevelChange?.Invoke(Level - oldValue);
            }
        }
        public static Action<int> OnLevelChange;
        public static int XpPerLevel => Level * 5; // 5

        public static int LevelShard
        {
            get
            {
                return PlayerPrefs.GetInt("LevelShard", 0);
            }
            set
            {
                var oldValue = _levelShard;
                _levelShard = value;
                PlayerPrefs.SetInt("LevelShard", value);
                OnLevelShardChange?.Invoke(_levelShard - oldValue);
            }
        }
        public static int _levelShard;
        public static Action<int> OnLevelShardChange;

        public static List<string> GetUnlockedSkillList()
        {
            return new(GetUnlockedSkillString().Split(", "));
        }
        public static void UnlockSkill(string skillName)
        {
            PlayerPrefs.SetString("UnlockedSkills", GetUnlockedSkillString() + ", " + skillName);
        }
        static string GetUnlockedSkillString()
        {
            return PlayerPrefs.GetString("UnlockedSkills", "Sword, Dagger, Growth Tome, Vitality");
        }
    }
    public PlayerData Data;

    public static class CampUpgradeData
    {
        public static Action OnCampDataChange;

        static int _startingSlotCount = (DemoManager.I?.IsDemo ?? false) ? 1 : 0;

        public static int MainSlotCount
        {
            get
            {
                return PlayerPrefs.GetInt("MainSlot", 1);
            }
            set
            {
                PlayerPrefs.SetInt("MainSlot", value);
            }
        }

        public static int PassiveSlotCount
        {
            get
            {
                return PlayerPrefs.GetInt("PassiveSlot", 1);
            }
            set
            {
                PlayerPrefs.SetInt("PassiveSlot", value);
            }
        }

        public static int LootLevel
        {
            get
            {
                return PlayerPrefs.GetInt("LootLevel", 0);
            }
            set
            {
                PlayerPrefs.SetInt("LootLevel", value);
                OnCampDataChange?.Invoke();
            }
        }
        public static float LootMultiplier => 1f + (0.12f * LootLevel);

        public static int HordeLevel
        {
            get
            {
                return PlayerPrefs.GetInt("HordeLevel", 0);
            }
            set
            {
                PlayerPrefs.SetInt("HordeLevel", value);
                OnCampDataChange?.Invoke();
            }
        }
        public static int HordeStartingGold => 20 * HordeLevel;
    }


    public PlayerInput PlayerInput { get; private set; }
    InputAction _leave;
    public InputAction Submit { get; private set; }

    public Actor Actor { get; private set; }

    public Portal SelectedPortal;

    private void Awake()
    {
        PlayerInput = GetComponent<PlayerInput>();
        _leave = PlayerInput.actions.FindAction("Leave", false);
        if(_leave != null) _leave.performed += Disconnect;
        Submit = PlayerInput.actions["Submit"];

        Actor = GetComponentInChildren<Actor>(true);
        Data.Index = PlayerManager.I?.PlayerList?.Count-1 ?? -1;
        Data.Color = PlayerManager.I.GetPlayerColor(Data.Index);

        // Place Actor in spawn pos
        Vector2 spawnPos =  SpawnSystem.GetRandomEmptyPos(2f);
        Actor.transform.position = (Vector3)spawnPos + Vector3.forward * Actor.transform.position.z;
    }

    private void Update()
    {
        if (DungeonManager.I != null && !DungeonManager.I.IsRunStarted) return;
        if(PlayerInput.actions.FindAction("Dash").IsPressed()) Actor.MoveController.Ctrl_Dodge(Actor.MoveController.MoveDir);
    }

    private void FixedUpdate()
    {
        if (DungeonManager.I != null && !DungeonManager.I.IsRunStarted) return;
        if (Actor == null || Actor.MoveController == null) return;
        Actor.MoveController.Ctrl_Move(PlayerInput.actions.FindAction("Move").ReadValue<Vector2>());
    }

    void OnDestroy()
    {
        if (_leave != null) _leave.performed -= Disconnect;
    }

    public void Disconnect(InputAction.CallbackContext ctx)
    {
        PlayerInput.DeactivateInput();
        if (PlayerInput.user.valid) PlayerInput.user.UnpairDevicesAndRemoveUser();
        if(gameObject != null) Destroy(gameObject);
    }
}
