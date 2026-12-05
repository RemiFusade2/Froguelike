using Rewired;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The ScoreManager class deals with the score screen and display all relevant information about a Run.
/// These information are provided by the RunManager.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    // Singleton
    public static ScoreManager instance;

    [Header("Settings")]
    public VerboseLevel logsVerboseLevel = VerboseLevel.NONE;

    [Header("Morals")]
    public List<string> possibleMorals;

    [Header("UI")]
    public List<GameObject> scoreLines;
    public List<TextMeshProUGUI> chaptersTextList;
    public List<TextMeshProUGUI> chaptersScoreTextList;
    public List<TextMeshProUGUI> chaptersTimeTextList;
    public TextMeshProUGUI totalScoreText;
    public TextMeshProUGUI totalTimeText;
    public TextMeshProUGUI currencyCollectedText;
    public TextMeshProUGUI moralText;
    [Space]
    public Transform tonguesPanel;
    public GameObject tonguesDisplayPrefab;
    public Transform runItemsPanel;
    public GameObject runItemsDisplayPrefab;
    [Space]
    public AchievementsScrollRect achievementScrollRect;
    public GameObject leftArrow;
    public GameObject rightArrow;
    [Space]
    public CharacterBookmarkInRunInfoBehaviour characterInfoBookmark;
    [Space]
    public GameObject modifiersGO;
    public List<GameObject> modifierIcons;
    public List<GameObject> modifierFrames;
    public float extraHeightInTopOfModifierPanel;
    public float extraHeightInBottomOfModifierPanel;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }


    private string GetRandomMoral()
    {
        return possibleMorals[UnityEngine.Random.Range(0, possibleMorals.Count)];
    }

    /// <summary>
    /// Display the score screen with all information about a Run (provided as parameters)
    /// </summary>
    /// <param name="chaptersPlayed"></param>
    /// <param name="playedCharacter"></param>
    /// <param name="ownedItems"></param>
    public void ShowScores(List<Chapter> chaptersPlayed, int[] chapterKillCounts, PlayableCharacter playedCharacter, List<RunItemInfo> ownedItems, List<Achievement> unlockedAchievements, int playedTimeLatestChapter, int currencyCollected, float runTimeModifier, bool isEndlessMode = false)
    {
        string scoreLog = "";

        // Hide all chapters texts
        foreach (GameObject scoreLine in scoreLines)
        {
            scoreLine.SetActive(false);
        }
        // Display every played chapter and its kill count
        int totalScore = 0;
        int totalTime = 0;
        if (!isEndlessMode)
        {
            for (int i = 0; i < chaptersPlayed.Count; i++)
            {
                if (i < chaptersTextList.Count && i < chaptersScoreTextList.Count)
                {
                    Chapter chapter = chaptersPlayed[i];
                    int enemiesKilledCount = chapterKillCounts[i];
                    int chapterTime = Mathf.FloorToInt(chapter.chapterData.chapterLengthInSeconds * runTimeModifier);
                    scoreLines[i].SetActive(true);

                    // Chapter number and name.
                    chaptersTextList[i].text = "Chapter " + (i + 1) + "\n          " + chapter.chapterData.chapterTitle;

                    // Flies eaten.
                    chaptersScoreTextList[i].text = enemiesKilledCount.ToString();
                    totalScore += enemiesKilledCount;

                    // Chapter time.
                    if (i == chaptersPlayed.Count - 1 && playedTimeLatestChapter != chapterTime)
                    {
                        // For the last chapter if the run was not won.
                        System.TimeSpan thisTime = new System.TimeSpan(0, 0, Mathf.RoundToInt(playedTimeLatestChapter));
                        chaptersTimeTextList[i].text = thisTime >= new System.TimeSpan(1, 0, 0) ? thisTime.ToString("h\\:mm\\:ss") : thisTime.ToString("m\\:ss");
                        totalTime += playedTimeLatestChapter;
                    }
                    else
                    {
                        System.TimeSpan thisTime = new System.TimeSpan(0, 0, Mathf.RoundToInt(chapterTime));
                        chaptersTimeTextList[i].text = thisTime >= new System.TimeSpan(1, 0, 0) ? thisTime.ToString("h\\:mm\\:ss") : thisTime.ToString("m\\:ss");
                        totalTime += chapterTime;
                    }

                    scoreLog += $"Chapter {i} - {chapter.chapterID} - Kills: {enemiesKilledCount}\n";
                }
            }
        }
        else
        {
            // Endless
            scoreLines[0].SetActive(true);

            // Chapter number and name.
            chaptersTextList[0].text = "Chapter 1\n          Endless";

            // Flies eaten.
            chaptersScoreTextList[0].text = chapterKillCounts[0].ToString();

            // Chapter time.
            // For the last chapter if the run was not won.
            System.TimeSpan thisTime = new System.TimeSpan(0, 0, Mathf.RoundToInt(playedTimeLatestChapter));
            chaptersTimeTextList[0].text = thisTime >= new System.TimeSpan(1, 0, 0) ? thisTime.ToString("h\\:mm\\:ss") : thisTime.ToString("m\\:ss");
            totalTime = playedTimeLatestChapter;

            scoreLog += $"Chapter - Endless - Kills: {chapterKillCounts[0]}\n";
        }

        // Display total kill count
        scoreLog += $"-> Total score: {totalScore}\n";
        totalScoreText.text = totalScore.ToString();

        // Display total time.
        System.TimeSpan realTotalTime = new System.TimeSpan(0, 0, Mathf.RoundToInt(totalTime));
        totalTimeText.text = realTotalTime >= new System.TimeSpan(1, 0, 0) ? realTotalTime.ToString("h\\:mm\\:ss") : realTotalTime.ToString("m\\:ss");

        // Display collected currency.
        currencyCollectedText.text = Tools.FormatCurrency(currencyCollected, DataManager.instance.currencySymbol);

        // Pick a random moral to display
        string moral = GetRandomMoral();
        moralText.text = moral;
        scoreLog += $"-> Moral is: {moral}\n";

        // Display all tongues used during this run and their levels

        // Remove previous tongue displays.
        foreach (Transform child in tonguesPanel)
        {
            Destroy(child.gameObject);
        }

        scoreLog += $"Weapons:\n";

        foreach (RunItemInfo itemInfo in ownedItems)
        {
            if (itemInfo is RunWeaponInfo)
            {
                RunWeaponInfo weaponInfo = (itemInfo as RunWeaponInfo);
                scoreLog += $"-> {weaponInfo.weaponItemData.itemName} Lvl {weaponInfo.level} - ate a total of {weaponInfo.killCount.ToString("0.00")} bugs\n";
            }
        }

        int tongueBackgroundIndex = 0;
        foreach (RunItemInfo itemInfo in ownedItems)
        {
            if (itemInfo is RunWeaponInfo)
            {
                GameObject runTongueInfoGo = Instantiate(tonguesDisplayPrefab, tonguesPanel);
                RunItemField runItemField = runTongueInfoGo.GetComponent<RunItemField>();
                RunWeaponInfo weaponInfo = (itemInfo as RunWeaponInfo);
                runItemField.Initialize(weaponInfo, tongueBackgroundIndex);
                tongueBackgroundIndex = tongueBackgroundIndex == 0 ? 1 : 0;
            }
        }

        // Display all items used during this run and their levels

        // Remove previous run item displays.
        foreach (Transform child in runItemsPanel)
        {
            Destroy(child.gameObject);
        }

        scoreLog += $"Stat items:\n";

        foreach (RunItemInfo itemInfo in ownedItems)
        {
            if (itemInfo is RunStatItemInfo)
            {
                RunStatItemInfo statItemInfo = (itemInfo as RunStatItemInfo);
                scoreLog += $"-> {statItemInfo.itemData.itemName} Lvl {statItemInfo.level}\n";
            }
        }

        // Add new run items to display.
        int runItemBackgroundIndex = 0;
        foreach (RunItemInfo itemInfo in ownedItems)
        {
            if (itemInfo is RunStatItemInfo)
            {
                GameObject runItemInfoGo = Instantiate(runItemsDisplayPrefab, runItemsPanel);
                RunItemField runItemField = runItemInfoGo.GetComponent<RunItemField>();
                RunStatItemInfo runItemInfo = (itemInfo as RunStatItemInfo);
                runItemField.Initialize(runItemInfo, runItemBackgroundIndex);
                runItemBackgroundIndex = runItemBackgroundIndex == 0 ? 1 : 0;
            }
        }

        // Display unlocked achievements
        achievementScrollRect.Initialize(unlockedAchievements);
        achievementScrollRect.transform.parent.gameObject.SetActive((unlockedAchievements.Count > 0));
        leftArrow.SetActive(unlockedAchievements.Count > 1);
        rightArrow.SetActive(unlockedAchievements.Count > 1);

        // Display character info.
        characterInfoBookmark.UpdateInRunBookmark();

        // Display modifiers.
        string lastPlayedGameModes = GameManager.instance.GetRetryRunInfoGameModes();
        string lastPlayedHat = GameManager.instance.GetRetryRunInfoHatName();

        if (lastPlayedGameModes != "NONE" || lastPlayedHat != "NONE")
        {
            modifiersGO.SetActive(true);
            int slotIndex = 0;

            // Show icons.
            foreach (GameModeInfo gameModeInfo in DataManager.instance.gameModeInfo)
            {
                if ((Enum.Parse<GameMode>(lastPlayedGameModes) & gameModeInfo.gameMode) == gameModeInfo.gameMode)
                {
                    modifierIcons[slotIndex].SetActive(true);
                    modifierIcons[slotIndex].GetComponent<Image>().sprite = gameModeInfo.modeIcon;
                    modifierFrames[slotIndex].SetActive(true);
                    slotIndex++;
                }
            }

            if (GameManager.instance.GetCurrentSetHatName() != "NONE")
            {
                modifierIcons[slotIndex].SetActive(true);
                modifierIcons[slotIndex].GetComponent<Image>().sprite = DataManager.instance.hatInfoList.Find(x => x.hatType == DataManager.instance.GetTypeOfHatFromString(GameManager.instance.GetCurrentSetHatName())).hatIcon;
                modifierFrames[slotIndex].SetActive(true);
                slotIndex++;
            }

            // Set size of modifiersGO.
            if (slotIndex % 2 == 1)
            {
                modifierIcons[slotIndex].SetActive(true);
                modifierIcons[slotIndex].GetComponent<Image>().sprite = null;
                modifierFrames[slotIndex].SetActive(true);
                slotIndex++;
            }

            Vector2 newPanelSize = new Vector2(modifiersGO.GetComponent<RectTransform>().sizeDelta.x, extraHeightInTopOfModifierPanel + 20 * (slotIndex / 2) + extraHeightInBottomOfModifierPanel);
            modifiersGO.GetComponent<RectTransform>().sizeDelta = newPanelSize;

            while (slotIndex < modifierIcons.Count)
            {
                modifierIcons[slotIndex].SetActive(false);
                modifierIcons[slotIndex].GetComponent<Image>().sprite = null;
                modifierFrames[slotIndex].SetActive(false);
                slotIndex++;
            }
        }
        else
        {
            modifiersGO.SetActive(false);
        }

        // Clear hats.
        RunManager.instance.player.ClearHats();

        // Show the score screen
        UIManager.instance.ShowScoreScreen();

        // Add some froins in the credits screen, for funsies
        if (CreditsScreenBehaviour.instance != null)
        {
            float probabilityOfFroinsInCredits = (totalScore / 100000.0f);
            CreditsScreenBehaviour.instance.RespawnCreditFroins(probabilityOfFroinsInCredits);
        }

        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log("Score screen - " + scoreLog);
        }
    }
}
