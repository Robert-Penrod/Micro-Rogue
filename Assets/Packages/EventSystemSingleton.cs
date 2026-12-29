using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(500)] // Apply roster changes after the menus finish their turns.
public class EventSystemSingleton : PersistantSingleton<EventSystemSingleton>
{
    InputActionAsset _menuActions;
    public InputAction Submit { get; private set; }
    public InputControl SubmitControl { get; private set; }

    // A short press may already be released when the EventSystem dispatches Submit.
    void RecordSubmit(InputAction.CallbackContext context) => SubmitControl = context.control;

    void Start()
    {
        if (!TryGetComponent<InputSystemUIInputModule>(out var module) || !module.actionsAsset) return;
        // The player prefab uses this asset too. Filter only the EventSystem's copy.
        _menuActions = Instantiate(module.actionsAsset);
        module.actionsAsset = _menuActions;
        Submit = module.submit?.action;
        if (Submit != null) Submit.performed += RecordSubmit;
    }

    void LateUpdate()
    {
        if (!_menuActions) return;
        var owner = PlayerManager.I ? PlayerManager.I.CurrentUIOwner : null;
        // Apply handoffs after the current click/submit has finished dispatching.
        if (owner && owner.PlayerInput) _menuActions.devices = owner.PlayerInput.devices;
        else _menuActions.devices = null;
    }

    void OnDestroy()
    {
        if (Submit != null) Submit.performed -= RecordSubmit;
        if (_menuActions) Destroy(_menuActions);
    }

    GameObject _currentSelected;
    public GameObject _lastSelected { get; private set; }

    public Action OnSelectionChange;

    private void Update()
    {
        _currentSelected = EventSystem.current.currentSelectedGameObject;
        if(_currentSelected != _lastSelected && _currentSelected != null)
        {
            OnSelectionChange?.Invoke();
        }

        
        if(_currentSelected == null && _lastSelected != null)
        {
            this.DelayedInvoke(-1f, () =>
            {
                if (!EventSystem.current || EventSystem.current.currentSelectedGameObject || !_lastSelected) return;
                _currentSelected = _lastSelected;
                EventSystem.current.SetSelectedGameObject(_lastSelected);
            });
        }
        

        if (_currentSelected != null)
        {
            _lastSelected = _currentSelected;
        }
    }

    public void ClearSelection()
    {
        _lastSelected = _currentSelected = null;
        EventSystem.current.SetSelectedGameObject(null);
    }
}
