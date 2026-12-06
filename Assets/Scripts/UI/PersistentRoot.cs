using UnityEngine;

public class PersistentRoot : MonoBehaviour
{
    static PersistentRoot instance;

    // Runs automatically before the first scene loads and spawns the prefab
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Spawn()
    {
        if (instance != null) return;   // already exists

        var prefab = Resources.Load<GameObject>("PersistentUI");
        if (prefab == null)
        {
            Debug.LogError("PersistentUI prefab not found. It must be at Assets/Resources/PersistentUI.prefab");
            return;
        }

        Instantiate(prefab);
        Debug.Log("PersistentUI spawned");
    }

    void Awake()
    {
        if (instance != null) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }
}