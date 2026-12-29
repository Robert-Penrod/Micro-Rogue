using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class SimpleButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, ISubmitHandler, IPointerDownHandler, IPointerUpHandler, IPointerMoveHandler
{
    #region Vars
    [Header("State")]
    [field: SerializeField]
    public bool CanSubmit = true;
    [SerializeField] bool _createFirstPlayer;
    public bool LeftClickOnly { get; set; }
    [SerializeField] float _pressTime;
    public float PressPercent => _holdTime > 0 ? _held / _holdTime : _pressTick.Remap(0f, _pressTime, 0f, 1f, false);

    [Header("Hold to confirm (zero for instant submit)")]
    [SerializeField, Min(0)] float _holdTime;
    [SerializeField] AudioClip _chargeSound;
    [SerializeField] Transform _content;
    AudioSource _chargeSource;
    bool _pointerHeld;
    bool _holding;
    float _held;
    float _pressTick;
    public bool IsSelected { get; private set; }
    public bool IsHovered { get; private set; }

    [Header("Events")]
    public Action OnSubmit;
    public UnityEvent OnSubmitEvent;

    [Header("Audio")]
    [SerializeField] AudioClip SelectSound;
    [SerializeField] AudioClip HoverSound;
    [SerializeField] AudioClip SubmitSound;
    float _lastHoverTime;

    [Header("Reference")]
    public Button _button;
    float _selectionTime;
    public bool KeepSiblingIndex { get; set; }
    public bool IsSubmitedOnPointerSelect = true;
    bool _wasSelectedThisFrame => _selectionTime == Time.unscaledTime;
    public Image BG;
    #endregion



    private void Awake()
    {
        _button = GetComponent<Button>();
        if (_holdTime > 0 && _chargeSound)
        {
            _chargeSource = AudioSpawner.AddSfxSource(gameObject);
            _chargeSource.playOnAwake = false;
            _chargeSource.clip = _chargeSound;
            _chargeSource.loop = true;
        }
    }

    private void Update()
    {
        if (_pressTick > 0f) _pressTick = Mathf.Max(0, _pressTick * (1 - Time.unscaledDeltaTime));
        if (_holdTime <= 0) return;

        var submit = IsSelected && EventSystemSingleton.I ? EventSystemSingleton.I.Submit : null;
        if (!CanSubmit || !_button.IsInteractable() || (!_pointerHeld && !(submit?.IsPressed() ?? false)))
        {
            CancelHold();
            return;
        }

        // Require a fresh press so opening a menu with Submit held cannot confirm a purchase.
        if (submit?.WasPressedThisFrame() == true) BeginHold();
        if (!_holding) return;
        _held = Mathf.Min(_holdTime, _held + Time.deltaTime);
        if (_chargeSource) _chargeSource.pitch = Mathf.Lerp(0.72f, 0.88f, PressPercent);
        if (_content) _content.localScale = Vector3.one * (1 + 0.05f * PressPercent);
        if (_held < _holdTime) return;

        _holding = false;
        if (_chargeSource) _chargeSource.Stop();
        HandleSubmit();
    }

    void BeginHold()
    {
        if (_holding || _held > 0 || !CanSubmit || !_button.IsInteractable()) return;
        _holding = true;
        if (_chargeSource) _chargeSource.Play();
    }

    void CancelHold()
    {
        _pointerHeld = false;
        if (!_holding && _held == 0) return;
        _holding = false;
        _held = 0;
        if (_chargeSource) _chargeSource.Stop();
        if (_content) _content.localScale = Vector3.one;
    }

    void OnDisable()
    {
        CancelHold();
        IsHovered = IsSelected = false;
        _pressTick = 0;
    }

    public void SetActive(bool state)
    {
        if(_button != null) _button.enabled = state;
        this.enabled = state;
    }

    #region Select
    public void OnSelect(BaseEventData eventData)
    {
        IsSelected = true;
        PlayAudio(SelectSound, 0.75f);
        _selectionTime = Time.unscaledTime;
        if (_holdTime <= 0 && !KeepSiblingIndex) transform.SetAsLastSibling();
    }
    public void OnDeselect(BaseEventData eventData)
    {
        IsSelected = false;
        CancelHold();
    }
    #endregion

    #region Hover
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_holdTime > 0 && CanSubmit && _button.IsInteractable())
            EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnPointerMove(PointerEventData eventData)
    {
        if(!IsHovered)
        {
            if(Time.time - _lastHoverTime >= 0.1f) PlayAudio(HoverSound, 0.25f);
            _lastHoverTime = Time.time;
        }
        IsHovered = true;
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        IsHovered = false;
        if (_pointerHeld) CancelHold();
    }
    #endregion

    #region Submit
    public void TriggerSubmit()
    {
        HandleSubmit();
    }
    void ISubmitHandler.OnSubmit(BaseEventData eventData)
    {
        if (_holdTime <= 0) HandleSubmit(EventSystemSingleton.I?.SubmitControl);
    }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (LeftClickOnly && eventData.button != PointerEventData.InputButton.Left) return;
        if (_holdTime > 0)
        {
            _pointerHeld = true;
            BeginHold();
            return;
        }
        if(IsSubmitedOnPointerSelect || !_wasSelectedThisFrame)
        {
            var pointer = eventData as ExtendedPointerEventData;
            HandleSubmit(pointer?.device is Mouse mouse ? mouse.leftButton : pointer?.control);
        }
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (LeftClickOnly && eventData.button != PointerEventData.InputButton.Left) return;
        if (_pointerHeld) CancelHold();
    }
    void HandleSubmit(InputControl source = null)
    {
        if (!CanSubmit) return;
        if (_createFirstPlayer) PlayerManager.I.CreateFirstPlayer(source);
        _pressTick += _pressTime;
        OnSubmit?.Invoke();
        OnSubmitEvent?.Invoke();
        PlayAudio(SubmitSound);
    }
    #endregion

    void PlayAudio(AudioClip clip, float vol = 1f)
    {
        AudioSpawner.PlayAudioWithRandPitch(clip, 0.2f, 1f, vol);
    }
}
