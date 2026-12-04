using UnityEngine;
using UnityEngine.InputSystem;

public class SignalLostPopup : MonoBehaviour
{
    public static SignalLostPopup Instance { get; private set; }

    [SerializeField] GameObject panel;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        panel.SetActive(false);
    }

    public static void Show()
    {
        if (Instance == null) { Debug.LogWarning("No SignalLostPopup in the scene."); return; }
        Instance.Open();
    }

    void Open()
    {
        if (panel.activeSelf) return;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var pc = FindFirstObjectByType<PlayerController>();
        var pi = FindFirstObjectByType<PlayerInteractor>();
        if (pc) pc.enabled = false;
        if (pi) pi.enabled = false;

        panel.SetActive(true);
    }

    // press 'ESC' to exit game
    void Update()
    {
        if (!panel.activeSelf || Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}