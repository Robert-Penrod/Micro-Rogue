using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-150)] // Consume Escape before menu Back and Next input.
public class PauseMenu : SimpleMenu
{
    static PauseMenu _pauseOwner;
    StartButton _preRun;
    GameObject _selection;
    float _previousTimeScale;
    public static bool IsPaused { get { return _pauseOwner != null; } }
    int _openedFrame = -1;

    protected override void Awake()
    {
        base.Awake();
        OnOpenChanged += open => { if (open) _openedFrame = Time.frameCount; };
    }

    protected override void Update()
    {
        base.Update();

        // Settings owns Back while paused, including the frame it returns here.
        if (IsPaused && (!IsOpen || _openedFrame == Time.frameCount)) return;

        var keyboard = PlayerManager.MenuDevice(Keyboard.current);
        var gamepad = PlayerManager.MenuDevice(Gamepad.current);
        // Escape leaves setup even when a gamepad player owns the menus.
        if (!IsPaused && DungeonManager.I != null && !DungeonManager.I.IsRunActive &&
            Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            var next = FindFirstObjectByType<StartButton>(FindObjectsInactive.Include);
            if (next && next.CanPause)
            {
                next.ReturnToMainMenu();
                return;
            }
        }

        if (keyboard?.escapeKey.wasPressedThisFrame == true || gamepad?.startButton.wasPressedThisFrame == true)
        {
            TogglePause();
        }
    }

    void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;
        if (DungeonManager.I != null && !DungeonManager.I.IsRunActive)
        {
            var next = FindFirstObjectByType<StartButton>(FindObjectsInactive.Include);
            if (!next || !next.CanPause) return;
            _preRun = next;
            _selection = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
            _preRun.SuspendMenus(true);
        }
        _previousTimeScale = Time.timeScale;
        _pauseOwner = this;
        Time.timeScale = 0.00001f;
        SetOpen(true);
    }

    public void Resume()
    {
        ReleasePause();
        SetOpen(false);
        if (_preRun)
        {
            _preRun.SuspendMenus(false);
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(_selection);
            _preRun = null;
            _selection = null;
        }
    }

    public void EndRun()
    {
        Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        // A scene reload can bypass EndRun, including while Settings is open.
        ReleasePause();
    }

    void ReleasePause()
    {
        if (_pauseOwner != this) return;
        _pauseOwner = null;
        Time.timeScale = _previousTimeScale;
    }
}
