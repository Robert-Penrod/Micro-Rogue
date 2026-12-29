using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

[DefaultExecutionOrder(-100)] // Handle Next before the EventSystem submits the focused item.
[RequireComponent(typeof(SimpleButton))]
public class StartButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] SimpleMenu _startModal;

    [SerializeField] SimpleMenu _hubMenu;
    [SerializeField] SimpleMenu _gridMenu;
    [SerializeField] SimpleMenu _questMenu;
    [SerializeField] SimpleButton _questsButton;
    [SerializeField] CanvasGroup _signGroup;

    [SerializeField] SimpleMenu _mapMenu;

    [Header("Menu navigation")]
    [SerializeField] TMPro.TMP_Text _nextLabel;
    [SerializeField] RectTransform _backSign;
    [SerializeField] SimpleButton _backButton;
    [SerializeField] MenuPrompt _nextPrompt;
    [SerializeField] MenuPrompt _questsPrompt;
    [SerializeField] MenuPrompt _backPrompt;
    [SerializeField] MenuDirection _left;
    [SerializeField] MenuDirection _back;
    [SerializeField] MenuDirection _right;
    InputDevice _promptDevice;
    System.IDisposable _buttonListener;
    bool _stickActive;

    const string SelectedMapKey = "SelectedMap";
    MapButton[] _maps;
    MapButton _selectedMap;
    int _mapSelectionFrame;
    CharacterSelectMenu _characterMenu;
    Button _button;
    SimpleButton _simpleButton;
    string _nextText;
    bool _starting;

    public UnityEvent OnSubmitEvent;

    public enum ScreenState { Closed, Unlock, Quest, CharacterSelect, MapSelect }

    public ScreenState CurrentScreen
    {
        get
        {
            if (!isActiveAndEnabled || _starting || _startModal.IsOpen) return ScreenState.Closed;
            if (_mapMenu.IsOpen) return ScreenState.MapSelect;
            if (_characterMenu && _characterMenu.IsOpen) return ScreenState.CharacterSelect;
            if (_questMenu.IsOpen) return ScreenState.Quest;
            if (_gridMenu.IsOpen) return ScreenState.Unlock;
            return ScreenState.Closed;
        }
    }

    public bool CanPause => !_starting && !_startModal.IsOpen &&
        (_gridMenu.IsOpen || _questMenu.IsOpen || (_characterMenu && _characterMenu.IsOpen) || _mapMenu.IsOpen);

    public void ReturnToMainMenu()
    {
        // The upgrade grid's Back event also unjoins the pre-run players.
        _gridMenu.GoBack();
    }

    public void SuspendMenus(bool suspended)
    {
        _hubMenu.SetSuspended(suspended);
        _gridMenu.SetSuspended(suspended);
        _questMenu.SetSuspended(suspended);
        if (_characterMenu) _characterMenu.SetSuspended(suspended);
        _mapMenu.SetSuspended(suspended);
        _signGroup.interactable = !suspended && _button.interactable;
        _signGroup.blocksRaycasts = !suspended;
    }

    private void Awake()
    {
        _button = GetComponent<Button>();
        _simpleButton = GetComponent<SimpleButton>();
        _nextText = _nextLabel.text;
        _simpleButton.LeftClickOnly = true;
        _questsButton.LeftClickOnly = true;
        // Route right-click and B through Left so the destination cannot also go back this frame.
        _gridMenu.HandleRightClickAndGamepadBack = false;
        _mapMenu.HandleRightClickAndGamepadBack = false;
        _questsButton.OnSubmit += OpenQuests;
        _backButton.LeftClickOnly = true;
        _backButton.OnSubmit += GoBack;
        _hubMenu.OnOpenChanged += OnHubMenuChanged;
        _mapMenu.OnOpenChanged += OnMapMenuChanged;
        ConfigureNext(false, true);
        _maps = _mapMenu.GetComponentsInChildren<MapButton>(true);
        foreach (var map in _maps)
            map.Selected += SelectMap;

        _simpleButton.OnSubmit += () =>
        {
            if (!CanNavigate || _starting || _startModal.IsOpen || !_button.IsInteractable()) return;
            if (_questMenu.IsOpen)
            {
                CloseQuests();
                return;
            }
            if (_mapMenu.IsOpen)
            {
                StartSelectedMap();
                return;
            }
            if (_characterMenu)
            {
                _characterMenu.AdvanceToMap();
                return;
            }

            _starting = true;

            this.DelayedInvoke(0.375f, () =>
            {
                _starting = false;
                OnSubmitEvent?.Invoke();
            });
        };
    }

    SimpleMenu ActiveBackMenu()
    {
        if (_starting || _startModal.IsOpen) return null;
        if (_questMenu.IsOpen) return _questMenu;
        if (_mapMenu.IsOpen) return _mapMenu;
        if (_characterMenu && _characterMenu.IsOpen) return _characterMenu;
        return null;
    }

    static Player FirstPlayer => PlayerManager.I && PlayerManager.I.PlayerList.Count > 0
        ? PlayerManager.I.PlayerList[0] : null;

    static bool CanNavigate => !FirstPlayer || PlayerManager.I.CurrentUIOwner == FirstPlayer;

    void GoBack()
    {
        if (!CanNavigate) return;
        var menu = ActiveBackMenu();
        if (menu == _questMenu) CloseQuests();
        else if (menu) menu.GoBack();
    }

    void CloseQuests()
    {
        _questMenu.SetOpen(false);
        _hubMenu.SetOpen(true);
        _gridMenu.SetOpen(true);
    }

    void OpenQuests()
    {
        if (_starting || _startModal.IsOpen || !_hubMenu.IsOpen || !_gridMenu.IsOpen) return;
        _gridMenu.SetOpen(false);
        _hubMenu.SetOpen(false);
        _questMenu.SetOpen(true);
        ConfigureNext(true, true);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    void OnHubMenuChanged(bool open)
    {
        if (!_characterMenu && !_mapMenu.IsOpen) ConfigureNext(false, true);
    }

    void OnMapMenuChanged(bool open)
    {
        if (_selectedMap) _selectedMap.ShowSelection(false);
        _selectedMap = null;
        if (!_characterMenu) ConfigureNext(open, !open);
        if (!open) return;

        var savedId = PlayerPrefs.GetString(SelectedMapKey, string.Empty);
        foreach (var map in _maps)
        {
            if (!map || !map.CanChoose || map.BaseId != savedId) continue;
            ApplyMapSelection(map);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(map.gameObject);
            break;
        }
    }

    void SelectMap(MapButton map)
    {
        if (!_mapMenu.IsOpen || !map.CanChoose) return;
        ApplyMapSelection(map);
        var id = map.BaseId;
        if (PlayerPrefs.GetString(SelectedMapKey, string.Empty) == id) return;
        PlayerPrefs.SetString(SelectedMapKey, id);
        PlayerPrefs.Save();
    }

    void ApplyMapSelection(MapButton map)
    {
        if (_selectedMap) _selectedMap.ShowSelection(false);
        _selectedMap = map;
        _selectedMap.ShowSelection(true);
        _mapSelectionFrame = Time.frameCount;
        ConfigureNext(true, true);
    }

    void StartSelectedMap()
    {
        if (!_selectedMap || !_selectedMap.CanChoose || Time.frameCount == _mapSelectionFrame) return;
        var dungeon = DungeonManager.I;
        dungeon.MainDungeonData.Biome = _selectedMap.Biome;
        dungeon.MainDungeonData.RunTier = _selectedMap.Tier;
        _mapMenu.SetOpen(false);
        dungeon.StartGame();
    }

    public void SetCharacterMenu(CharacterSelectMenu menu, bool ready)
    {
        if (menu) menu.HandleRightClickAndGamepadBack = false;
        _characterMenu = menu;
        bool allowBack = CanNavigate;
        _backButton.enabled = _backButton.CanSubmit = allowBack;
        _backButton.GetComponent<Button>().interactable = allowBack;
        var manager = PlayerManager.I;
        _nextLabel.text = menu && manager && manager.PlayerList.Count > 1
            ? ready ? "P1 Next" : $"P{manager.PlayerList.IndexOf(manager.CurrentUIOwner) + 1} Pick"
            : _nextText;
        if (!_mapMenu.IsOpen) ConfigureNext(menu != null, ready);
        if (menu && ready && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    void ConfigureNext(bool shared, bool ready)
    {
        // The sign is a sibling of the fading hub content on the same canvas.
        ready &= CanNavigate;
        bool visible = shared || _hubMenu.IsOpen;
        _signGroup.alpha = visible ? (ready ? 1f : 0.4f) : 0f;
        _signGroup.blocksRaycasts = visible;
        _signGroup.interactable = visible && ready;
        _button.interactable = visible && ready;
        _simpleButton.enabled = _simpleButton.CanSubmit = visible && ready;
        var navigation = _button.navigation;
        navigation.mode = shared ? Navigation.Mode.Automatic : Navigation.Mode.None;
        _button.navigation = navigation;
    }

    void OnEnable()
    {
        if (FirstPlayer) UpdatePromptDevice();
        else ShowPrompts(Gamepad.current ?? (InputDevice)Keyboard.current);
        _buttonListener = InputSystem.onAnyButtonPress.Call(control =>
        {
            if ((!PlayerManager.I || !PlayerManager.I.CurrentUIOwner) &&
                control.device is Gamepad or Keyboard or Mouse) ShowPrompts(control.device);
        });
    }

    void OnDisable()
    {
        _buttonListener?.Dispose();
        _promptDevice = null;
    }

    void ShowPrompts(InputDevice device)
    {
        if (_promptDevice != null && _promptDevice == device) return;
        _promptDevice = device;
        _nextPrompt.Show(_right, device);
        _questsPrompt.Show(_left, device);
        _backPrompt.Show(_back, device);
    }

    void UpdatePromptDevice()
    {
        var first = FirstPlayer;
        if (first)
        {
            ShowPrompts(PlayerManager.DeviceFor<Gamepad>(first) ??
                (InputDevice)PlayerManager.DeviceFor<Keyboard>(first));
            return;
        }
        var pad = Gamepad.current;
        bool moving = pad != null && pad.leftStick.ReadValue().sqrMagnitude > 0.25f;
        if (moving && !_stickActive) ShowPrompts(pad);
        else if (_promptDevice is Gamepad && (!_promptDevice.added ||
            (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f)))
            ShowPrompts(Keyboard.current);
        _stickActive = moving;
    }

    int _submitFrame = -1;

    private void Update()
    {
        UpdatePromptDevice();
        if (_starting || _startModal.IsOpen || PauseMenu.IsPaused) return;
        bool selecting = _characterMenu && _characterMenu.IsOpen;
        // P1 keeps Back while another player owns the character cursor.
        if (selecting && ActiveBackMenu() == _characterMenu && _back.Pressed(owner: FirstPlayer))
        {
            _characterMenu.GoBack();
            return;
        }
        if (selecting && _characterMenu.HandleDeselections(_left)) return;

        if (!selecting && CanNavigate && _back.Pressed(usePrimaryKey: ActiveBackMenu() != null) && CanPause)
        {
            if (ActiveBackMenu()) GoBack();
            else ReturnToMainMenu();
            return;
        }

        // Left remains available even when Next is waiting for a selection.
        if (!selecting && (_left.Pressed() || PlayerManager.MenuDevice(Mouse.current)?.rightButton.wasPressedThisFrame == true))
        {
            if (_questMenu.IsOpen) CloseQuests();
            else if (ActiveBackMenu()) _backButton.TriggerSubmit();
            else if (_hubMenu.IsOpen && _gridMenu.IsOpen) _questsButton.TriggerSubmit();
            return;
        }
        if (!CanNavigate || !_button.IsInteractable() || !_right.Pressed()) return;

        // Enter can also submit a focused character or map. Keep the next
        // screen closed until the EventSystem has processed this press.
        if ((_characterMenu || _mapMenu.IsOpen || _questMenu.IsOpen) && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(null);
        _submitFrame = Time.frameCount;
    }

    private void LateUpdate()
    {
        var menu = ActiveBackMenu();
        bool showBack = menu != null && menu != _questMenu;
        if (_backSign.gameObject.activeSelf != showBack)
            _backSign.gameObject.SetActive(showBack);

        if (_submitFrame != Time.frameCount) return;
        if (_button.IsInteractable()) _simpleButton.TriggerSubmit();
    }
}
