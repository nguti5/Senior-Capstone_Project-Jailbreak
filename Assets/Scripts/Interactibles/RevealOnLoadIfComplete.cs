using UnityEngine;

public class RevealOnLoadIfComplete : MonoBehaviour
{
    [SerializeField] private string objectiveId;
    [SerializeField] private GameObject target;

    private void Start()
    {
        if (target != null && SaveManager.IsComplete(objectiveId))
            target.SetActive(true);
    }
}
