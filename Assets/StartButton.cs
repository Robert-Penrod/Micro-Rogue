using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SimpleButton))]
public class StartButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] SimpleMenu _startModal;

    SimpleButton _simpleButton;
    bool _starting;

    public UnityEvent OnSubmitEvent;

    private void Awake()
    {
        _simpleButton = GetComponent<SimpleButton>();
        _simpleButton.OnSubmit += () =>
        {
            if (_starting || _startModal.IsOpen) return;
            _starting = true;

            this.DelayedInvoke(0.375f, () =>
            {
                _starting = false;
                OnSubmitEvent?.Invoke();
            });
        };
    }

    private void Update()
    {
        // Input
        if (_simpleButton._button.IsInteractable())
        {
            if (Input.GetKeyDown(KeyCode.Return))
            {
                _simpleButton.TriggerSubmit();
            }

            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                if (gamepad.buttonWest.wasPressedThisFrame)
                {
                    _simpleButton.TriggerSubmit();
                }
            }
        }
    }
}
