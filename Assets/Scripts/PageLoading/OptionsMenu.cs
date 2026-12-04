using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OptionsMenu : MonoBehaviour
{
    public void Back()
    {
        SceneManager.LoadScene("TitlePage");
    }

    [SerializeField] private Slider volumeSlider;   // range 0 to 1
    [SerializeField] private Toggle muteToggle;
    [SerializeField] private TMP_Text volumeLabel;  // optional, shows a percentage

    private void Awake()
    {
        volumeSlider.onValueChanged.AddListener(v =>
        {
            GameAudio.MasterVolume = v;
            UpdateLabel(v);
        });
        muteToggle.onValueChanged.AddListener(m => GameAudio.Muted = m);
    }

    private void OnEnable()
    {
        volumeSlider.SetValueWithoutNotify(GameAudio.MasterVolume);
        muteToggle.SetIsOnWithoutNotify(GameAudio.Muted);
        UpdateLabel(GameAudio.MasterVolume);
    }

    private void OnDisable() => PlayerPrefs.Save();

    private void UpdateLabel(float v)
    {
        if (volumeLabel != null)
            volumeLabel.text = "Volume " + Mathf.RoundToInt(v * 100f) + "%";
    }
}