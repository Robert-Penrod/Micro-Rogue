using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

[System.Serializable]
public class MenuDirection
{
    public Key keyboard;
    public Key alternateKey;
    public Sprite keyboardIcon;
    public GamepadButton gamepad;
    public Sprite gamepadIcon;
    public Sprite playStationIcon;

    public bool Pressed(bool usePrimaryKey = true, Player owner = null)
    {
        var keys = owner ? PlayerManager.DeviceFor<Keyboard>(owner) : PlayerManager.MenuDevice(Keyboard.current);
        if (keys != null && ((usePrimaryKey && keyboard != Key.None && keys[keyboard].wasPressedThisFrame) ||
            (alternateKey != Key.None && keys[alternateKey].wasPressedThisFrame))) return true;

        var pad = owner ? PlayerManager.DeviceFor<Gamepad>(owner) : PlayerManager.MenuDevice(Gamepad.current);
        return pad?[gamepad].wasPressedThisFrame == true;
    }

    public Sprite Icon(InputDevice device)
    {
        if (device is DualShockGamepad && playStationIcon) return playStationIcon;
        return device is Gamepad ? gamepadIcon : keyboardIcon;
    }

    public string Caption(InputDevice device)
    {
        if (device is Gamepad pad) return pad[gamepad].shortDisplayName;
        return keyboard == Key.Backspace ? "Bksp" : keyboard.ToString();
    }
}

public sealed class MenuPrompt : MonoBehaviour
{
    [SerializeField] Image _icon;
    [SerializeField] GameObject _key;
    [SerializeField] TMP_Text _caption;

    public void Show(MenuDirection direction, InputDevice device)
    {
        var sprite = direction.Icon(device);
        _icon.enabled = sprite != null;
        _key.SetActive(!sprite);
        if (sprite) _icon.sprite = sprite;
        else _caption.text = direction.Caption(device);
    }
}
