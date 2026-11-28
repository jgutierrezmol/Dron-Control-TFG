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
    public GameObject infoPanel;
    public TextMeshProUGUI infoText;
    public Button stopButton;
    public TextMeshProUGUI stopLabel;

    public GameObject matchMenu;
    public TextMeshProUGUI title;
    public Image[] scoreIcons;
    public GameObject seguirButton;

    public bool MenuOpen => matchMenu.activeSelf;

    DroneController selectedDrone;
    CityController selectedCity;
    ProductionController selectedProduction;
    bool endShown;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        infoPanel.SetActive(false);
        matchMenu.SetActive(false);
        stopButton.onClick.AddListener(ToggleSelected);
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
            if (Input.GetKeyDown(KeyCode.S))
                ToggleSelected();
            if (Input.GetKeyDown(KeyCode.Tab))
                CycleDrone();
            if (Input.GetMouseButtonDown(0) && !PointerOverUi())
                SelectFromWorld();
        }

        RefreshInfo();
    }

    void OnEscape()
    {
        MatchState state = GameManager.Instance.State;
        if (state == MatchState.Victory || state == MatchState.Defeat)
            return;

        if (MenuOpen)
        {
            Seguir();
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

    public void Seguir() 
    {
        matchMenu.SetActive(false);
        GameManager.Instance.Seguir();
    }

    public void Repetir()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }

    public void Tornar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainTitle");
    }

    public void ToggleSelected()
    {
        if (selectedDrone == null)
            return;

        selectedDrone.ToggleStop();
        RefreshInfo();
    }

    void ShowEnd(MatchState state)
    {
        infoPanel.SetActive(false);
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

    void SelectFromWorld()
    {
        Vector3 world = MouseWorld();
        DroneController[] drones = FindObjectsOfType<DroneController>();
        for (int i = 0; i < drones.Length; i++)
        {
            if (Vector2.Distance(world, drones[i].transform.position) <= 0.71f)
            {
                selectedDrone = drones[i];
                selectedCity = null;
                selectedProduction = null;
                infoPanel.SetActive(true);
                return;
            }
        }

        Collider2D[] hits = Physics2D.OverlapPointAll(world);
        for (int i = 0; i < hits.Length; i++)
        {
            CityController city = hits[i].GetComponent<CityController>();
            if (city != null)
            {
                selectedCity = city;
                selectedDrone = null;
                selectedProduction = null;
                infoPanel.SetActive(true);
                return;
            }
        }

        for (int i = 0; i < hits.Length; i++)
        {
            ProductionController production = hits[i].GetComponent<ProductionController>();
            if (production != null)
            {
                selectedProduction = production;
                selectedDrone = null;
                selectedCity = null;
                infoPanel.SetActive(true);
                return;
            }
        }
    }

    void CycleDrone()
    {
        DroneController[] drones = FindObjectsOfType<DroneController>();
        if (drones.Length == 0)
            return;

        int index = 0;
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i] == selectedDrone)
            {
                index = (i + 1) % drones.Length;
                break;
            }
        }

        selectedDrone = drones[index];
        selectedCity = null;
        selectedProduction = null;
        infoPanel.SetActive(true);
    }

    void RefreshInfo()
    {
        if (!infoPanel.activeSelf)
            return;

        if (selectedDrone != null)
        {
            int percent = Mathf.CeilToInt(selectedDrone.Battery);
            infoText.text = "Dron\nBateria " + percent + "\n" + selectedDrone.Status();
            stopButton.gameObject.SetActive(true);
            stopLabel.text = selectedDrone.IsStopped ? "Reprèn" : "Atura";
            return;
        }

        stopButton.gameObject.SetActive(false);

        if (selectedCity != null)
        {
            string name = selectedCity.pointId == "cityB" ? "Ciutat B" : "Ciutat A";
            infoText.text = name
                + "\nNivell " + selectedCity.level
                + "\nGra " + selectedCity.Grain + "/" + selectedCity.GrainNeed
                + "\nCarbó " + selectedCity.Coal + "/" + selectedCity.CoalNeed;
            return;
        }

        if (selectedProduction != null)
        {
            string name = selectedProduction.resource == ResourceKind.Coal ? "Carbó" : "Gra";
            infoText.text = name + "\nEstoc " + selectedProduction.Stock + "/3";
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