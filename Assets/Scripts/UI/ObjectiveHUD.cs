using TMPro;
using UnityEngine;

public class ObjectiveHUD : MonoBehaviour
{
    public static ObjectiveHUD Instance { get; private set; }

    public GameObject panel;
    public TMP_Text objectiveText;
    public RectTransform panelRect;

    void Awake() => Instance = this;
}