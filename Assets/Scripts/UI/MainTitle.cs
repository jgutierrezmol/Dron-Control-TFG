using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainTitle : MonoBehaviour
{
    [SerializeField] GameObject initialMenu;
    [SerializeField] GameObject optionsMenu;
    
    [SerializeField] Slider musicSlider;
    [SerializeField] Toggle musicMute;
    [SerializeField] TextMeshProUGUI musicPercent;
    
    [SerializeField] Slider effectsSlider;
    [SerializeField] Toggle effectsMute;
    [SerializeField] TextMeshProUGUI effectsPercent;

    void Start()
    {
        AudioManager.Instance.MenuMusic();
    }

    public void OpenOptions()
    {
        initialMenu.SetActive(false);
        optionsMenu.SetActive(true);
        
        musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
        musicMute.SetIsOnWithoutNotify(AudioManager.Instance.MusicMuted);
        effectsSlider.SetValueWithoutNotify(AudioManager.Instance.EffectsVolume);
        effectsMute.SetIsOnWithoutNotify(AudioManager.Instance.EffectsMuted);

        ShowMusicPercent(musicSlider.value);
        ShowEffectsPercent(effectsSlider.value);
    }

    public void ShowMusicPercent(float volume)
    {
        musicPercent.text = Mathf.RoundToInt(volume * 100f) + "%";
    }

    public void ShowEffectsPercent(float volume)
    {
        effectsPercent.text = Mathf.RoundToInt(volume * 100f) + "%";
    }

    public void Play()
    {
        SceneManager.LoadScene("Game");
    }

    public void Quit()
    {
        Debug.Log("Sortir");
        Application.Quit();
    }
}
