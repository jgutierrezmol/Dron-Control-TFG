using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Splash : MonoBehaviour
{
    [SerializeField] GameObject universityPanel;
    [SerializeField] GameObject titlePanel;
    [SerializeField] float seconds = 2.5f;

    void Start()
    {
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        yield return new WaitForSeconds(seconds);

        universityPanel.SetActive(false);
        titlePanel.SetActive(true);
        yield return new WaitForSeconds(seconds);

        SceneManager.LoadScene("MainTitle");
    }

}
