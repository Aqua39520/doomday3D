
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance { get; private set; }

    [Header("Mission Settings")]
    public int missionNumber = 1;
    public string missionTitle = "Escape the Laboratory";
    public string objective = "Eliminate the infected";

    [Min(1)]
    public int requiredKills = 1;

    public string nextObjective = "Proceed to the exit portal";

    [Header("UI References")]
    public TMP_Text chapterText;
    public TMP_Text missionTitleText;
    public TMP_Text objectiveText;
    public TMP_Text progressText;
    public TMP_Text portalStatusText;

    [Header("Progress Bar")]
    public Transform progressBar;
    public GameObject segmentPrefab;

    [Header("UI Colors")]
    public Color activeColor =
        new Color32(184, 117, 255, 255);

    public Color inactiveColor =
        new Color32(41, 38, 49, 255);

    public Color borderColor =
        new Color32(101, 87, 114, 255);

    public Color titleColor =
        new Color32(212, 176, 255, 255);

    public Color normalColor =
        new Color32(242, 242, 244, 255);

    public Color completedColor =
        new Color32(156, 222, 180, 255);

    public Color lockedColor =
        new Color32(204, 119, 119, 255);

    private int currentKills = 0;
    private bool missionCompleted = false;

    private List<Image> segmentFills = new List<Image>();
    private List<Image> segmentBorders = new List<Image>();

    public bool IsMissionCompleted => missionCompleted;

    public int Progress => currentKills;
    public void RegisterTerminal()
    {
        if (missionNumber == 3) Advance();
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        requiredKills = Mathf.Max(1, requiredKills);

        currentKills = 0;
        missionCompleted = false;

        if (!chapterText) return; // Campaign uses the shared GuardianHUD.
        chapterText.text = $"MISSION / {missionNumber:00}";
        missionTitleText.text = missionTitle;

        CreateProgressBar();
        UpdateMissionUI();
    }

    private void CreateProgressBar()
    {
        segmentFills.Clear();
        segmentBorders.Clear();

        foreach (Transform child in progressBar)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < requiredKills; i++)
        {
            GameObject segment =
                Instantiate(segmentPrefab, progressBar);

            segment.name = $"Segment_{i + 1:00}";

            Image border = segment.GetComponent<Image>();

            Image fill = segment.transform
                .Find("Fill").GetComponent<Image>();

            segmentBorders.Add(border);
            segmentFills.Add(fill);
        }
    }

    public void RegisterKill()
    {
        if (missionNumber == 3) return;
        Advance();
    }

    void Advance()
    {
        if (missionCompleted) return;

        currentKills++;

        currentKills = Mathf.Clamp(
            currentKills, 0, requiredKills
        );

        if (currentKills >= requiredKills)
        {
            missionCompleted = true;

            Debug.Log("Mission Completed!");
        }

        if (chapterText) UpdateMissionUI();
        if (GuardianRun.Active) GuardianRun.Active.ProgressChanged();
    }

    private void UpdateMissionUI()
    {
        progressText.text =
            $"{currentKills:00} / {requiredKills:00}";

        for (int i = 0; i < segmentFills.Count; i++)
        {
            bool isFilled = i < currentKills;

            segmentFills[i].color = isFilled
                ? activeColor
                : inactiveColor;

            segmentBorders[i].color = isFilled
                ? titleColor
                : borderColor;
        }

        if (missionCompleted)
        {
            objectiveText.text = nextObjective;
            objectiveText.color = completedColor;

            progressText.color = completedColor;

            portalStatusText.text =
                "EXIT PORTAL UNLOCKED";

            portalStatusText.color = completedColor;

            foreach (Image fill in segmentFills)
            {
                fill.color = completedColor;
            }

            foreach (Image border in segmentBorders)
            {
                border.color = completedColor;
            }
        }
        else
        {
            objectiveText.text = objective;
            objectiveText.color = normalColor;

            progressText.color = titleColor;

            portalStatusText.text =
                "EXIT PORTAL LOCKED";

            portalStatusText.color = lockedColor;
        }
    }

    [ContextMenu("Test Kill")]
    private void TestKill()
    {
        if (Application.isPlaying)
        {
            RegisterKill();
        }
    }
}
