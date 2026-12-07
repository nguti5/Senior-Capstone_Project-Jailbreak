using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResumePoint : MonoBehaviour
{
    [Header("Checkpoint popup")]
    [SerializeField] private GameObject panel;
    [SerializeField] private float delay = 1f;
    [SerializeField] private float showSeconds = 3f;

    private void Awake() { if (panel != null) panel.SetActive(false); }
    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    [Tooltip("Rooms where the checkpoint popup should not appear (the room is still saved)")]
    [SerializeField] private string[] noPopupScenes = { "Tutorial" };

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;   // ignore battles

        StopAllCoroutines();
        if (panel != null) panel.SetActive(false);

        StartCoroutine(Record(scene.name));
    }

    private IEnumerator Record(string sceneName)
    {
        yield return null;

        // only save if the room has a player
        if (FindAnyObjectByType<PlayerController>() == null) yield break;

        SaveManager.SetResumeScene(sceneName);

        if (System.Array.IndexOf(noPopupScenes, sceneName) >= 0) yield break;  // skip popups in list

        if (panel == null || !SaveManager.HasSave(SaveManager.CurrentSlot)) yield break;

        yield return new WaitForSecondsRealtime(delay);
        panel.SetActive(true);
        yield return new WaitForSecondsRealtime(showSeconds);
        panel.SetActive(false);
    }
}