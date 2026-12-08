using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class InterfaceManager : MonoBehaviour
{
    public static InterfaceManager Instance { get; private set; }

    public Image[] fleetSlots;
    public Sprite freeSprite;
    public Sprite lockedSprite;
    public Sprite repairingSprite;
    public Sprite flyingSprite;
    public Sprite stoppedSprite;

    public GameObject matchMenu;
    public TextMeshProUGUI title;
    public Image[] scoreIcons;
    public GameObject seguirButton;

    public bool MenuOpen => matchMenu.activeSelf;

    bool endShown;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        matchMenu.SetActive(false);
    }

    void Update()
    {
        RefreshFleet();

        MatchState state = GameManager.Instance.State;
        if (!endShown && (state == MatchState.Victory || state == MatchState.Defeat))
        {
            endShown = true;
            ShowEnd(state);
        }

        if (MenuOpen && state == MatchState.Playing)
            matchMenu.SetActive(false);

        if (Input.GetKeyDown(KeyCode.Escape))
            OnEscape();

        if (!MenuOpen && state != MatchState.Victory && state != MatchState.Defeat)
        {
            if (Input.GetMouseButtonDown(0) && !PointerOverUi())
                HandleDroneClick();
        }
    }

    void OnEscape()
    {
        MatchState state = GameManager.Instance.State;
        if (state == MatchState.Victory || state == MatchState.Defeat)
            return;

        if (MenuOpen)
        {
            Follow();
            return;
        }

        if (RouteManager.Instance.CancelDraft())
            return;

        OpenPause();
    }

    public void OpenPause()
    {
        GameManager.Instance.OpenPauseMenu();
        title.text = "Pausa";
        seguirButton.SetActive(true);
        HideScores();
        matchMenu.SetActive(true);
    }

    public void Follow()
    {
        matchMenu.SetActive(false);
        GameManager.Instance.Follow();
    }

    public void Repeat()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }

    public void Return()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainTitle");
    }

    void ShowEnd(MatchState state)
    {
        seguirButton.SetActive(false);
        HideScores();
        matchMenu.SetActive(true);

        if (state == MatchState.Defeat)
        {
            title.text = "Derrota";
            AudioManager.Defeat();
            return;
        }

        title.text = "Victòria";
        AudioManager.Victory();
        StartCoroutine(ShowScore(GameManager.Instance.ScoreIcons()));
    }

    IEnumerator ShowScore(int count)
    {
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

    void RefreshFleet()
    {
        DroneController[] drones = FindObjectsOfType<DroneController>();
        int enRuta = 0;
        int aturats = 0;
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i].OutOfBattery)
                continue;
            if (drones[i].IsStopped)
                aturats++;
            else
                enRuta++;
        }

        int repairing = DroneManager.Instance.Repairing;
        int available = DroneManager.Instance.Available;
        int used = 0;

        for (int i = 0; i < fleetSlots.Length; i++)
        {
            Sprite sprite;
            string label;

            if (used < enRuta)
            {
                sprite = flyingSprite;
                label = "En ruta";
            }
            else if (used < enRuta + aturats)
            {
                sprite = stoppedSprite;
                label = "Aturat";
            }
            else if (used < enRuta + aturats + repairing)
            {
                sprite = repairingSprite;
                label = "Reparació";
            }
            else if (used < enRuta + aturats + repairing + available)
            {
                sprite = freeSprite;
                label = "Lliure";
            }
            else
            {
                sprite = lockedSprite;
                label = "Bloquejat";
            }

            fleetSlots[i].sprite = sprite;
            TextMeshProUGUI caption = fleetSlots[i].GetComponentInChildren<TextMeshProUGUI>();
            if (caption != null)
                caption.text = label;

            used++;
        }
    }

    void HandleDroneClick()
    {
        Vector3 world = MouseWorld();
        DroneController[] drones = FindObjectsOfType<DroneController>();
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i].HandleClick(world))
                return;
        }
    }

    bool PointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    Vector3 MouseWorld()
    {
        Vector3 screen = Input.mousePosition;
        screen.z = -Camera.main.transform.position.z;
        Vector3 world = Camera.main.ScreenToWorldPoint(screen);
        world.z = 0f;
        return world;
    }
}
