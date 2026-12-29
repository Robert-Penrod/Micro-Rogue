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

        public static int XP => PlayerPrefs.GetInt("XP", 0);

        public static void AddXP(int amount, Actor actor)
        {
            var newValue = XP + amount;
            if(newValue >= XpPerLevel)
            {
                // Level Up
                newValue -= XpPerLevel;
                Level++;
                LevelShard++;

                PlayerManager.I.HandleLevelUp(actor);
            }

            var oldValue = XP;
            PlayerPrefs.SetInt("XP", newValue);
            OnXpChange?.Invoke(newValue - oldValue);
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

        const string RevealedCharacters = "RevealedCharacters";
        const string UnlockedCharacters = "UnlockedCharacters";

        static List<string> CharacterNames(string key)
        {
            string defaults = key == RevealedCharacters ? "Hero, Knight, Mage, Rogue" : "Hero";
            var names = new List<string>();
            foreach (string entry in PlayerPrefs.GetString(key, defaults).Split(','))
            {
                string name = entry.Trim();
                if (name.Length > 0) names.Add(name);
            }
            return names;
        }

        public static List<string> GetRevealedCharacterList() => CharacterNames(RevealedCharacters);
        public static List<string> GetUnlockedCharacterList() => CharacterNames(UnlockedCharacters);

        static void AddCharacter(string key, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            var names = CharacterNames(key);
            if (names.Exists(item => string.Equals(item, name, StringComparison.OrdinalIgnoreCase))) return;
            names.Add(name);
            PlayerPrefs.SetString(key, string.Join(",", names));
        }

        // Pass Actor.GetName() so prefab variant suffixes never become part of the save.
        public static void RevealCharacter(string name) => AddCharacter(RevealedCharacters, name);

        public static void UnlockCharacter(string name)
        {
            RevealCharacter(name);
            AddCharacter(UnlockedCharacters, name);
        }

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
    InputAction _leave, _move, _dash, _toggleAuto;
    SimpleNPCBrain _brain;
    public bool AutoMode { get; private set; }
    public InputAction Submit { get; private set; }

    public Actor Actor { get; private set; }

    public Portal SelectedPortal;
    public event Action<Actor, Actor> OnActorChanged;

    // Replace the body while keeping this player's input, data and UI ownership.
    public bool SwapActor(Actor actorPrefab)
    {
        if (!actorPrefab || !Actor || !actorPrefab.GetComponent<ActorMoveController>() ||
            !actorPrefab.GetComponent<ActorSenses>() || !actorPrefab.GetComponentInChildren<ScentSystem>(true) ||
            !actorPrefab.GetComponentInChildren<ActorSkillSystem>(true))
        {
            Debug.LogError("Actor swap requires a player body and a prefab with movement, senses, scent and skills.", this);
            return false;
        }

        var previous = Actor;
        if (previous == actorPrefab) return true;

        // Instantiate under an inactive parent so Awake sees the player configuration.
        var staging = new GameObject("Actor setup");
        staging.SetActive(false);
        var next = Instantiate(actorPrefab, staging.transform, false);
        next.gameObject.SetActive(false);
        next.gameObject.tag = "Player";
        next.gameObject.layer = previous.gameObject.layer;
        next.Faction = Actor.FactionType.Player;
        next.IsBoss = false;
        next.IsActive = true;
        foreach (var brain in next.GetComponents<ActorBrain>()) brain.enabled = false;
        if (next.TryGetComponent<ActorLootDropper>(out var loot)) loot.enabled = false;
        foreach (var bubbles in next.GetComponentsInChildren<ActorThoughtBubbles>(true))
            bubbles.gameObject.SetActive(false);

        var movement = next.GetComponent<ActorMoveController>();
        movement.enabled = true;
        if (next.Stats.MoveSpeed.BaseValue <= 0f)
        {
            next.Stats.MoveSpeed.BaseValue = Constants.ActorStats.MoveSpeed.Default;
            movement.MoveType = ActorMoveController.MoveTypeEnum.Walk;
        }

        if (!next.TryGetComponent<ActorPickupSystem>(out var pickup))
        {
            pickup = next.gameObject.AddComponent<ActorPickupSystem>();
            if (previous.TryGetComponent<ActorPickupSystem>(out var original))
            {
                pickup.Range = original.Range;
                pickup.PickupRange = original.PickupRange;
                pickup.Force = original.Force;
            }
        }
        pickup.enabled = true;
        next.transform.SetParent(transform, false);
        Destroy(staging);
        next.transform.SetPositionAndRotation(previous.transform.position, previous.transform.rotation);
        next.transform.SetSiblingIndex(previous.transform.GetSiblingIndex());

        previous.gameObject.SetActive(false);
        Actor = next;
        BindBrain();
        next.gameObject.SetActive(true);
        Destroy(previous.gameObject);
        OnActorChanged?.Invoke(previous, next);
        return true;
    }

    private void Awake()
    {
        PlayerInput = GetComponent<PlayerInput>();
        _leave = PlayerInput.actions["Player/Leave"];
        _leave.performed += Disconnect;
        Submit = PlayerInput.actions["Submit"];

        _move = PlayerInput.actions["Player/Move"];
        _dash = PlayerInput.actions["Player/Dash"];
        _toggleAuto = PlayerInput.actions["Player/ToggleAuto"];
        Actor = GetComponentInChildren<Actor>(true);
        BindBrain();

        // Place Actor in spawn pos
        Vector2 spawnPos =  SpawnSystem.GetRandomEmptyPos(2f);
        Actor.transform.position = (Vector3)spawnPos + Vector3.forward * Actor.transform.position.z;
    }

    void BindBrain()
    {
        _brain = Actor.GetComponent<SimpleNPCBrain>();
        if (!_brain)
        {
            AutoMode = false;
            return;
        }
        _brain.CanThink = CanAutoControl;
        _brain.enabled = AutoMode;
    }

    bool GameplayActive => Actor && !Actor.IsInUI && !PauseMenu.IsPaused && (DungeonManager.I == null || DungeonManager.I.IsRunActive);

    bool CanAutoControl() => GameplayActive && !_dash.IsPressed() &&
        !_toggleAuto.WasPressedThisFrame() && _move.ReadValue<Vector2>() == Vector2.zero;

    private void Update()
    {
        if (!GameplayActive || !Actor.MoveController) return;
        var movement = Actor.MoveController;
        if (_brain && _toggleAuto.WasPressedThisFrame())
        {
            AutoMode = !AutoMode;
            _brain.enabled = AutoMode;
            if (!AutoMode) movement.Ctrl_Move(_move.ReadValue<Vector2>());
        }

        if (_dash.IsPressed())
        {
            var direction = _move.ReadValue<Vector2>();
            if (direction != Vector2.zero) movement.Ctrl_Move(direction);
            movement.Ctrl_Dodge(movement.MoveDir);
            if (AutoMode && direction == Vector2.zero) movement.Ctrl_Move(Vector2.zero);
        }
    }

    private void FixedUpdate()
    {
        if (!GameplayActive || !Actor.MoveController) return;
        var direction = _move.ReadValue<Vector2>();
        // Keep the brain's heading available for a dodge without stick input.
        if (AutoMode && direction == Vector2.zero) return;
        Actor.MoveController.Ctrl_Move(direction);
    }

    void OnDestroy()
    {
        if (_leave != null) _leave.performed -= Disconnect;
    }

    void Disconnect(InputAction.CallbackContext ctx)
    {
        // PlayerInput.OnDisable notifies the roster before unpairing the devices.
        Destroy(gameObject);
    }
}
