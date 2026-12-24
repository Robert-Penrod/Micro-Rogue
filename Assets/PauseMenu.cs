using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : SimpleMenu
{
    static PauseMenu _pauseOwner;
    public static bool IsPaused { get { return _pauseOwner != null; } }
    InputAction _pauseAction;
    int _openedFrame = -1;

    protected override void Awake()
    {
        base.Awake();
        OnOpenChanged += open => { if (open) _openedFrame = Time.frameCount; };
        _pauseAction = InputSystem.actions.FindAction("Pause");
    }

    protected override void Update()
    {
        base.Update();

        if (DungeonManager.I != null && !DungeonManager.I.IsRunActive) return;

        // Settings owns Back while paused, including the frame it returns here.
        if (IsPaused && (!IsOpen || _openedFrame == Time.frameCount)) return;

        if (_pauseAction.WasPressedThisFrame())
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
        _pauseOwner = this;
        Time.timeScale = 0.00001f;
        SetOpen(true);
    }

    public void Resume()
    {
        ReleasePause();
        SetOpen(false);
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
        Time.timeScale = 1f;
    }
}
