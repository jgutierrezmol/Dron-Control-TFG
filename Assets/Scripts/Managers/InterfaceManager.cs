using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class InterfaceManager : MonoBehaviour
{
    public static InterfaceManager Instance { get; private set; }

    [SerializeField] Image[] fleetSlots;
    [SerializeField] Sprite freeSprite;
    [SerializeField] Sprite lockedSprite;
    [SerializeField] Sprite repairingSprite;
    [SerializeField] Sprite flyingSprite;
    [SerializeField] Sprite stoppedSprite;

    [SerializeField] GameObject matchMenu;
    [SerializeField] GameObject pauseTitle;
    [SerializeField] GameObject victoryTitle;
    [SerializeField] GameObject defeatTitle;
    [SerializeField] Image[] scoreIcons;
    [SerializeField] GameObject seguirButton;

    [SerializeField] string flyingLabel;
    [SerializeField] string stoppedLabel;
    [SerializeField] string repairingLabel;
    [SerializeField] string freeLabel;
    [SerializeField] string lockedLabel;

    [SerializeField] GameObject introPanel;
    [SerializeField] TextMeshProUGUI introText;
    [SerializeField] TextMeshProUGUI introButtonLabel;
    [SerializeField] string[] introLines;
    int introIndex;


    [SerializeField] TextMeshProUGUI clockText;
    int shownSecond = -1;

    public bool MenuOpen => matchMenu.activeSelf;
    public bool IntroOpen => introPanel.activeSelf;

    bool endShown;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        introIndex = 0;
        introText.text = introLines[0] + "\n" + introLines[1];
    }

    void Update()
    {
        RefreshClock();

        MatchState state = GameManager.Instance.State;
        if (!endShown && (state == MatchState.Victory || state == MatchState.Defeat))
        {
            endShown = true;
            ShowEnd(state);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
            OnEscape();

    }

    void OnEscape()
    {
        MatchState state = GameManager.Instance.State;
        if (state == MatchState.Victory || state == MatchState.Defeat)
            return;

        if (MenuOpen)
        {
            Resume();
            return;
        }

        if (RouteManager.Instance.CancelDraft())
            return;

        OpenPause();
    }

    public void OpenPause()
    {
        GameManager.Instance.OpenPauseMenu();
        ShowTitle(pauseTitle);
        seguirButton.SetActive(true);
        HideScores();
        matchMenu.SetActive(true);
    }

    public void Resume()
    {
        matchMenu.SetActive(false);
        if (IntroOpen)
            return;

        GameManager.Instance.Resume();
    }

    public void Repeat()
    {
        TimeManager.Instance.Apply(1f);
        SceneManager.LoadScene("Game");
    }

    public void Return()
    {
        TimeManager.Instance.Apply(1f);
        SceneManager.LoadScene("MainTitle");
    }

    void ShowEnd(MatchState state)
    {
        seguirButton.SetActive(false);
        HideScores();
        matchMenu.SetActive(true);

        if (state == MatchState.Defeat) 
        { 
            ShowTitle(defeatTitle);
            AudioManager.Instance.Fail();
            return;
        }

        ShowTitle(victoryTitle);
        AudioManager.Instance.Victory();
        StartCoroutine(ShowScore());
    }

    IEnumerator ShowScore()
    {
        int count = GameManager.Instance.Score();
        for (int i = 0; i < scoreIcons.Length && i < count; i++)
        {
            scoreIcons[i].gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(0.35f);
        }
    }

    void HideScores()
    {
        for (int i = 0; i < scoreIcons.Length; i++)
            scoreIcons[i].gameObject.SetActive(false);
    }

    public void RefreshFleet()
    {
        int flying = 0;
        int stopped = 0;
        for (int i = 0; i < DroneManager.Instance.Drones.Count; i++)
        {
            if (DroneManager.Instance.Drones[i].IsStopped)
                stopped++;
            else
                flying++;
        }

        int repairing = DroneManager.Instance.Repairing;
        int available = DroneManager.Instance.Available;

        for (int indexFleet = 0; indexFleet < fleetSlots.Length; indexFleet++)
        {
            Sprite sprite;
            string label;

            if (indexFleet < flying)
            {
                sprite = flyingSprite;
                label = flyingLabel;
            }
            else if (indexFleet < flying + stopped)
            {
                sprite = stoppedSprite;
                label = stoppedLabel;
            }
            else if (indexFleet < flying + stopped + repairing)
            {
                sprite = repairingSprite;
                label = repairingLabel;
            }
            else if (indexFleet < flying + stopped + repairing + available)
            {
                sprite = freeSprite;
                label = freeLabel;
            }
            else
            {
                sprite = lockedSprite;
                label = lockedLabel;
            }

            if (fleetSlots[indexFleet] != null)
            {
                fleetSlots[indexFleet].sprite = sprite;
                var caption = fleetSlots[indexFleet].GetComponentInChildren<TextMeshProUGUI>();
                if (caption != null)
                    caption.text = label;
            }
        }
    }

    void ShowTitle(GameObject active)
    {
        pauseTitle.SetActive(active == pauseTitle);
        victoryTitle.SetActive(active == victoryTitle);
        defeatTitle.SetActive(active == defeatTitle);
    }

    void RefreshClock()
    {
        int shown = GameManager.Instance.RemainingSeconds;
        if (shown == shownSecond)
            return;

        shownSecond = shown;
        int minutes = shown / 60;
        int seconds = shown % 60;
        clockText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
    }

    public void NextIntro()
    {
        introIndex += 2;
        if (introIndex >= introLines.Length)
        {
            introPanel.SetActive(false);
            GameManager.Instance.Resume();
            return;
        }

        introText.text = introLines[introIndex] + "\n" + introLines[introIndex + 1];

        if (introIndex + 2 >= introLines.Length) 
            introButtonLabel.text = "Començar";
    }

}
