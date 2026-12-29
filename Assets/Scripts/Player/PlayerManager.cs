using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

[RequireComponent(typeof(PlayerInputManager))]
public class PlayerManager : PersistantSingleton<PlayerManager>
{
    [SerializeField] AudioClip _levelUpSound;
    public void HandleLevelUp(Actor actor)
    {
        Player.PlayerData.Gems += 5 * (Player.PlayerData.Level - 1);
        AudioSpawner.PlayAudio(_levelUpSound);
        if (actor == null) return;
        var position = actor.transform.position;
        SymbolPopup2DManager.I.NotificationPopup(position, "Level Up!", c: Color.green.SetSaturation(0.7f));
        var flourish = Resources.Load<GameObject>("Level Up Flourish");
        if (flourish)
            Instantiate(flourish, position, Quaternion.identity, actor.transform);
    }

    [SerializeField] List<string> _joinSceneNames = new();
    public List<Player> PlayerList = new();
    [SerializeField] List<InputDevice> _inputDeviceList = new();

    PlayerInputManager _playerInputManager;
    StartButton _menus;
    IDisposable _buttonListener;
    ButtonControl _lastButton;
    ButtonControl _playButton;
    int _firstPlayerFrame = -1;
    bool _gameScene;
    PlayerJoinBehavior _defaultJoinBehavior;
    public bool CanJoin => _playerInputManager && _playerInputManager.joiningEnabled &&
        (_playerInputManager.maxPlayerCount < 0 || PlayerList.Count < _playerInputManager.maxPlayerCount);

    [SerializeField] List<Color> _playerColors = new();

    public Action<Player> OnPlayerJoin;
    public Action<Player> OnPlayerLeave;

    Player _turnOwner;
    public Player CurrentUIOwner => _turnOwner && !PauseMenu.IsPaused
        ? _turnOwner : PlayerList.Count > 0 ? PlayerList[0] : null;

    // Before Play, any device can operate the main menu.
    public static T MenuDevice<T>(T fallback) where T : InputDevice
    {
        var owner = I ? I.CurrentUIOwner : null;
        if (!owner) return fallback;
        return DeviceFor<T>(owner);
    }

    public static T DeviceFor<T>(Player owner) where T : InputDevice
    {
        if (!owner) return null;
        var input = owner.PlayerInput ? owner.PlayerInput : owner.GetComponent<PlayerInput>();
        foreach (var device in input.devices)
            if (device is T match) return match;
        return null;
    }

    public InputDevice LastInputDevice => _lastButton?.device;

    void OnButtonPress(InputControl control)
    {
        // onAnyButtonPress runs before the event updates the device. Ignore held buttons.
        if (control is not ButtonControl button || button.isPressed) return;
        if (button.device is Gamepad pad && button == pad.selectButton) return;
        _lastButton = button;
        if (!_gameScene || !CanJoin || Time.frameCount == _firstPlayerFrame) return;
        if (_playButton != null && _playButton.device.added && _playButton.isPressed) return;

        var device = button.device;
        if (device is not (Gamepad or Keyboard) || PlayerInput.FindFirstPairedToDevice(device)) return;
        _playerInputManager.JoinPlayer(pairWithDevice: device);
    }

    public void JoinPlayerByLastInputDevice()
    {
        UpdateCanJoin();
        if (CanJoin) CreateFirstPlayer();
    }

    // Play creates P1 before opening the hub. Only later joins require an open lobby.
    public void CreateFirstPlayer(InputControl source = null)
    {
        if (PlayerList.Count != 0) return;
        _firstPlayerFrame = Time.frameCount;
        source ??= _lastButton;
        _playButton = source as ButtonControl;
        var device = source?.device;
        if (device != null && !device.added) device = null;
        var input = _playerInputManager.JoinPlayer(pairWithDevice: device);
        if (input && _gameScene) input.neverAutoSwitchControlSchemes = true;
    }

    public void GatherPlayersInValidSpace(float size = 1.5f)
    {
        float random = 0.5f;
        Vector2 basePos = SpawnSystem.GetRandomEmptyPos(size);
        PlayerList.ForEach(player =>
        {
            player.transform.position = (Vector3)(basePos + random * Random.insideUnitCircle) + Vector3.forward * player.transform.position.z;
        });
    }

    public void UnjoinAllPlayers()
    {
        // Destruction and the corresponding leave notification can be deferred.
        for (int i = PlayerList.Count - 1; i >= 0; i--)
            if (PlayerList[i]) Destroy(PlayerList[i].gameObject);
    }

    // A null turn returns navigation to the first remaining player.
    public void SetUIOwner(Player player)
    {
        _turnOwner = player && PlayerList.Contains(player) ? player : null;
    }

    public bool AreAllPlayersDead()
    {
        if (PlayerList.Count == 0) return false;

        foreach(var player in PlayerList)
        {
            if(player?.Actor == null) return false;
            if (player.Actor.Stats.Health > 0) return false;
        }

        return true;
    }

    

    protected override void Awake()
    {
        // Init
        base.Awake();
        if (I != this) return;
        _playerInputManager = GetComponent<PlayerInputManager>();
        _defaultJoinBehavior = _playerInputManager.joinBehavior;
        _buttonListener = InputSystem.onAnyButtonPress.Call(OnButtonPress);
        // Player Join/Leave
        _playerInputManager.onPlayerJoined += OnPlayerJoined;
        _playerInputManager.onPlayerLeft += OnPlayerLeft;
        ConfigureJoining();
    }

    /*
    private void Update()
    {
        PlayerList.ForEach(player => {
            CameraManager.I.Zoom(player.Actor.Body.linearVelocity.magnitude.Remap(0f, 2f * Constants.ActorStats.MoveSpeed.Default, 1f, 1.05f), this);
        });
    }
    */


    public Color GetPlayerColor(int index) =>
        index >= 0 && index < _playerColors.Count ? _playerColors[index] : Color.white;

    void OnPlayerJoined(PlayerInput playerInput)
    {
        Player player = playerInput.GetComponentInParent<Player>();
        if (player == null || PlayerList.Contains(player)) return;
        int slot = 0;
        while (PlayerList.Any(active => active && active.Data.Index == slot)) slot++;
        // Draw from vacant slots only, keeping active players' colors in place.
        var freeSlots = Enumerable.Range(0, _playerColors.Count)
            .Where(i => !PlayerList.Any(active => active && active.Data.Index == i))
            .ToList();
        if (freeSlots.Count > 1)
        {
            int draw = freeSlots[Random.Range(0, freeSlots.Count)];
            (_playerColors[slot], _playerColors[draw]) = (_playerColors[draw], _playerColors[slot]);
        }
        player.Data.Index = slot;
        player.Data.Color = GetPlayerColor(slot);
        PlayerList.Add(player);
        if (playerInput.devices.Count > 0)
        {
            if (!_inputDeviceList.Contains(playerInput.devices[0])) _inputDeviceList.Add(playerInput.devices[0]);
            Debug.Log("Adding Device " + playerInput.devices[0].displayName);
        }
        OnPlayerJoin?.Invoke(player);

        this.DelayedInvoke(-1, () =>
        {
            if (SceneManager.GetActiveScene().name == "Game")
            {
                player.Actor.transform.position = Vector2.down * 100f;
            }
        });
    }

    void OnPlayerLeft(PlayerInput playerInput)
    {
        Player player = playerInput.GetComponentInParent<Player>();
        if (player == null || !PlayerList.Contains(player)) return;
        PlayerList.Remove(player);
        if (_turnOwner == player) SetUIOwner(null);
        if (playerInput.devices.Count > 0) _inputDeviceList.Remove(playerInput.devices[0]);
        OnPlayerLeave?.Invoke(player);
    }

    private void OnLevelWasLoaded(int level)
    {
        if (I != this) return;
        SetUIOwner(null);
        Player.PlayerData.OnGemChange = null;
        Player.CampUpgradeData.OnCampDataChange = null;
        ConfigureJoining();
        PlayerList.RemoveAll(x => x == null);
        OnPlayerJoin = null;
        OnPlayerLeave = null;

        UnjoinAllPlayers();
        _inputDeviceList.RemoveAll(x => x == null);
        /*
        // Auto rejoin players
        foreach(InputDevice inputDevice in _inputDeviceList)
        {
            _playerInputManager.JoinPlayer(pairWithDevice: inputDevice);
        }
        */
    }

    void ConfigureJoining()
    {
        var scene = SceneManager.GetActiveScene().name;
        _gameScene = scene == "Game";
        SetCanJoin(false);
        _playerInputManager.joinBehavior = _gameScene
            ? PlayerJoinBehavior.JoinPlayersManually
            : _defaultJoinBehavior;
        _menus = _gameScene ? FindFirstObjectByType<StartButton>(FindObjectsInactive.Include) : null;
        SetCanJoin(!_gameScene && _joinSceneNames.Contains(scene));
    }

    void LateUpdate()
    {
        if (_playButton != null && (!_playButton.device.added || !_playButton.isPressed))
            _playButton = null;

        // Menu suspension and resume can change IsOpen without firing OnOpenChanged.
        if (_gameScene) UpdateCanJoin();
    }

    void UpdateCanJoin()
    {
        if (!_gameScene) return;
        var screen = _menus ? _menus.CurrentScreen : StartButton.ScreenState.Closed;
        bool allowed = screen is StartButton.ScreenState.Unlock or StartButton.ScreenState.Quest
            or StartButton.ScreenState.CharacterSelect;
        bool full = _playerInputManager.maxPlayerCount >= 0 && PlayerList.Count >= _playerInputManager.maxPlayerCount;
        SetCanJoin(allowed && !full && !PauseMenu.IsPaused && !(DungeonManager.I && DungeonManager.I.IsRunStarted));
    }

    void SetCanJoin(bool allowed)
    {
        if (_playerInputManager.joiningEnabled == allowed) return;
        if (allowed) _playerInputManager.EnableJoining();
        else _playerInputManager.DisableJoining();
    }

    void OnDestroy()
    {
        _buttonListener?.Dispose();
        if (!_playerInputManager) return;
        _playerInputManager.onPlayerJoined -= OnPlayerJoined;
        _playerInputManager.onPlayerLeft -= OnPlayerLeft;
    }
}
