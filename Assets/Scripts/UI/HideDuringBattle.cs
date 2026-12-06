using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Canvas))]
public class HideDuringBattle : MonoBehaviour
{
    [Tooltip("Any scene whose name starts with this counts as a battle")]
    [SerializeField] private string battleScenePrefix = "Battle";

    private Canvas canvas;

    private void Awake() => canvas = GetComponent<Canvas>();

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnLoaded;
        SceneManager.sceneUnloaded += OnUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneUnloaded -= OnUnloaded;
    }

    private void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.StartsWith(battleScenePrefix))
            canvas.enabled = false;          // hide during battle
        else if (mode == LoadSceneMode.Single)
            canvas.enabled = true;           // normal room
    }

    private void OnUnloaded(Scene scene)
    {
        if (scene.name.StartsWith(battleScenePrefix))
            canvas.enabled = true;           // reload after battle
    }
}