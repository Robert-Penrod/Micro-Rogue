using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class SimpleMenu : MonoBehaviour
{
    [SerializeField] bool StartOpen;
    [SerializeField] bool _doPreviousSelectionCache;
    [SerializeField] Button _selectOnOpen;
    [SerializeField] protected SimpleMenu _prevMenu;
    float _lerpSpeed = 12f;
    public bool IsOpen { get; private set; }
    bool _suspended;
    int _resumeFrame = -1;

    // Preserve menu state without firing close/open callbacks during pause.
    public void SetSuspended(bool suspended)
    {
        if (_suspended == suspended || (suspended && !IsOpen)) return;
        _suspended = suspended;
        IsOpen = !suspended;
        _canvasGroup.interactable = _canvasGroup.blocksRaycasts = IsOpen;
        if (!suspended) _resumeFrame = Time.frameCount;
    }

    public bool HandleEscape { get; set; } = true;
    public bool HandleRightClickAndGamepadBack { get; set; } = true;
    bool _wentBackThisFrame = false;

    CanvasGroup _canvasGroup;

    public UnityEvent OnGoBack;
    public Action<bool> OnOpenChanged;
    public UnityEvent OnOpen;

    float _deltaTime => Time.unscaledDeltaTime;

    public void ExitGame()
    {
        // If we are running in the Unity Editor
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            // If we are running in a standalone build
            Application.Quit();
#endif
    }

    public void JoinPlayerByLastInput()
    {
        PlayerManager.I.JoinPlayerByLastInputDevice();
    }

    public void UnjoinAllPlayers()
    {
        PlayerManager.I.UnjoinAllPlayers();
    }

    protected virtual void Awake()
    {
        _canvasGroup = gameObject.GetOrAddComponent<CanvasGroup>();
    }

    protected virtual void Start()
    {
        if (StartOpen) SetOpen(true);
        else SetOpen(false);
        _canvasGroup.alpha = IsOpen ? 1f : 0f;

        this.DelayedInvoke(-1, () =>
        {
            if (_selectOnOpen != null && StartOpen && this.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(_selectOnOpen.gameObject);
            }
        });
    }

    protected virtual void Update()
    {
        if (_suspended || _resumeFrame == Time.frameCount) return;
        _canvasGroup.alpha = _canvasGroup.alpha.Lerp(IsOpen ? 1f : 0f, _lerpSpeed * _deltaTime);
        //if (!IsOpen && _canvasGroup.alpha < 0.001f) this.gameObject.SetActive(false); 

        if(IsOpen)
        {
            // Selection Cache
            if (_canvasGroup.interactable && _prevSelectionCache != EventSystem.current.currentSelectedGameObject)
            {
                _prevSelectionCache = EventSystem.current.currentSelectedGameObject;
            }

            // Back
            bool backInput = HandleEscape && PlayerManager.MenuDevice(Keyboard.current)?.escapeKey.wasPressedThisFrame == true ||
                (HandleRightClickAndGamepadBack &&
                    (PlayerManager.MenuDevice(Mouse.current)?.rightButton.wasPressedThisFrame == true ||
                     PlayerManager.MenuDevice(Gamepad.current)?.buttonEast.wasPressedThisFrame == true));

            if (EventSystem.current.sendNavigationEvents && !_wentBackThisFrame && _prevMenu != null && backInput)
            {
                _prevMenu._wentBackThisFrame = true;
                SwitchMenu(_prevMenu);
                OnGoBack?.Invoke();
            }
            else
            {
                _wentBackThisFrame = false;
            }
        }
    }


    GameObject _prevSelectionCache;
    public void SetOpen(bool isOpen)
    {

        if (isOpen)
        {
            this.gameObject.SetActive(true);
            OnOpen?.Invoke();
        }

        bool didOpenChange = true;// this.IsOpen != isOpen;
        this.IsOpen = isOpen;
        _canvasGroup.interactable = _canvasGroup.blocksRaycasts = isOpen;

        if(didOpenChange)
        {
            if(isOpen && this.gameObject.activeInHierarchy)
            {
                if (_doPreviousSelectionCache && _prevSelectionCache != null) EventSystem.current.SetSelectedGameObject(_prevSelectionCache);
                else if(_selectOnOpen != null) EventSystem.current.SetSelectedGameObject(_selectOnOpen.gameObject);
            }

            OnOpenChanged?.Invoke(isOpen);
        }
    }

    public void SwitchMenu(SimpleMenu otherMenu)
    {
        this.SetOpen(false);
        foreach (var menu in FindObjectsByType<SimpleMenu>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) 
        {
            if (!menu._suspended) menu.SetOpen(false);
        }
        otherMenu.SetOpen(true);
    }

    public void GoBack()
    {
        if (_prevMenu == null) return;
        SwitchMenu(_prevMenu);
        OnGoBack?.Invoke();
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
