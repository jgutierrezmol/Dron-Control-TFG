using UnityEngine;
using UnityEngine.SceneManagement;

public class MainTitle : MonoBehaviour
{
    void Start()
    {
        AudioManager.PlayMenuMusic();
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
