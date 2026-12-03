using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChapterInfoBehaviour : MonoBehaviour
{
    public TextMeshProUGUI infoTitleTextMesh;
    public TextMeshProUGUI infoDescriptionTextMesh;
    public GameObject fixedCollectiblesParent;
    public GameObject powerUpsParent;

    public TextMeshProUGUI infoTitleText;
    public TextMeshProUGUI infoDescriptionText;

    [Header("Only for chapter spread")]
    public GameObject starParent;
    public GameObject obstaclesParent;
    public GameObject bugTypeParent;
    public GameObject bountyCountParent;
    public TextMeshProUGUI bountyCountText;
    public string bountyCountPrefix;
    public TextMeshProUGUI chaptersInStoryText;
    public TextMeshProUGUI extraChaptersInStoryText;
    public GameObject toadsMessage;

    public Color defaultFrameColor;
    public Color goldFrameColor;

    // Private.
    private List<CollectibleSprites> collectibleSpritesFromDataManager;
    private Sprite questionmarkSpriteFromDataManager;
    private Sprite bigQuestionmarkSpriteFromDataManager;
    private bool setUpMaterials = true;
    string defaultTextColor = "<color=#18191F>";
    string selectedTextColor = "<color=#4e95d7>";

    public void DisplayChapter(Chapter chapterInfo)
    {
        setUpMaterials = DisplayChapterPage(chapterInfo, infoTitleTextMesh, infoDescriptionTextMesh, setUpMaterials, fixedCollectiblesParent, powerUpsParent);
    }

    private bool DisplayFixedCollectibles(Chapter chapterInfo, GameObject fixedCollectiblesParent, bool setUpMarerials, bool useQuestionmarks)
    {
        bool materialsSetUp = false;
        if (setUpMarerials)
        {
            materialsSetUp = SetUpMaterials(fixedCollectiblesParent);
        }
        else
        {
            materialsSetUp = true;
        }

        // Frame should be able to turn gold if we are in the chapter collection book (and we are if useQuestionmarks are true).
        bool frameCanTurnGold = useQuestionmarks;
        int foundCollectibles = 0;

        // If questionmarks are wanted (they are used in the chapter collection book), just show questionmarks if the chapter haven't been played before.
        if (useQuestionmarks)
        {
            if (chapterInfo.attemptCountByCharacters.Count > 0)
            {
                useQuestionmarks = false;
            }
        }

        // Fixed collectibles.
        // Get the chapters fixed collectibles.
        List<FixedCollectible> listOfFixedCollectibles = chapterInfo.chapterData.specialCollectiblesOnTheMap;
        List<Image> fixedCollectibleSlots = fixedCollectiblesParent.GetComponentsInChildren<Image>().ToList();
        fixedCollectibleSlots.RemoveAt(0);
        int slot = 0;

        foreach (FixedCollectible fixedCollectible in listOfFixedCollectibles)
        {
            Image fixedCollectibleSlot = fixedCollectibleSlots[slot];

            // Sprite.
            if (chapterInfo.chapterID == "[CH_ENDING_TOAD]")
            {
                // Hide the fixed collectibles (because it is not possible to get them if the player didn't when playing this chapter the one time they can play it.
                fixedCollectibleSlot.sprite = null;
                fixedCollectibleSlot.material.SetInt("_Found", 1); // Found.
            }
            else
            {
                if (useQuestionmarks)
                {
                    fixedCollectibleSlot.sprite = questionmarkSpriteFromDataManager;
                    fixedCollectibleSlot.transform.rotation = new Quaternion(0, 0, 0, 0);
                }
                else
                {
                    switch (fixedCollectible.collectibleType)
                    {
                        case FixedCollectibleType.STATS_ITEM:
                            fixedCollectibleSlot.sprite = fixedCollectible.collectibleStatItemData.icon;
                            fixedCollectibleSlot.transform.rotation = new Quaternion(0, 0, 0, 0);
                            break;
                        case FixedCollectibleType.WEAPON_ITEM:
                            fixedCollectibleSlot.sprite = fixedCollectible.collectibleWeaponItemData.icon;
                            fixedCollectibleSlot.transform.rotation = new Quaternion(0, 0, 0, 0);
                            break;
                        case FixedCollectibleType.HAT:
                            fixedCollectibleSlot.sprite = DataManager.instance.GetSpriteForHat(fixedCollectible.collectibleHatType);
                            fixedCollectibleSlot.transform.rotation = new Quaternion(0, 0, 180, 0);
                            break;
                        case FixedCollectibleType.FRIEND:
                            fixedCollectibleSlot.sprite = DataManager.instance.GetSpriteForFriend(fixedCollectible.collectibleFriendType);
                            fixedCollectibleSlot.transform.rotation = new Quaternion(0, 0, 0, 0);
                            break;
                        default:
                            break;
                    }
                }

                // Found/not found.
                if (useQuestionmarks || chapterInfo.fixedCollectiblesFoundList.Contains(chapterInfo.fixedCollectiblesFoundList.FirstOrDefault(x => x.collectibleIdentifier.Equals(FixedCollectibleFound.GetIdentifierFromCoordinates(fixedCollectible.tileCoordinates)))))
                {
                    fixedCollectibleSlot.material.SetInt("_Found", 1); // Found.
                    if (!useQuestionmarks) foundCollectibles++;
                }
                else
                {
                    fixedCollectibleSlot.material.SetInt("_Found", 0); // Not found.
                }
            }

            slot++;
            fixedCollectibleSlot.SetNativeSize();
        }

        // Turn fram gold.
        if (!useQuestionmarks && (foundCollectibles == slot || chapterInfo.chapterID == "[CH_ENDING_TOAD]"))
        {
            fixedCollectiblesParent.GetComponent<Image>().color = goldFrameColor;
        }
        else
        {
            fixedCollectiblesParent.GetComponent<Image>().color = defaultFrameColor;
        }

        // Empty the unused slots and set shader to found (no overlay).
        while (slot < fixedCollectibleSlots.Count)
        {
            fixedCollectibleSlots[slot].sprite = null;
            fixedCollectibleSlots[slot].material.SetInt("_Found", 1);
            slot++;
        }

        return materialsSetUp;
    }

    private void DisplayCollectiblesAndPowerUps(Chapter chapterInfo, GameObject powerUpsParent, bool useQuestionmarks)
    {
        // If questionmarks are wanted (they are used in the chapter collection book), just show questionmarks if the chapter haven't been played before.
        if (useQuestionmarks)
        {
            if (chapterInfo.attemptCountByCharacters.Count > 0)
            {
                useQuestionmarks = false;
            }
        }

        if (collectibleSpritesFromDataManager == null)
        {
            collectibleSpritesFromDataManager = DataManager.instance.collectibleSprites;
        }

        // Collectibles and power-ups.
        List<CollectibleSpawnFrequency> powerUps = chapterInfo.chapterData.otherCollectibleSpawnFrequenciesList;
        List<Image> powerUpSlots = powerUpsParent.GetComponentsInChildren<Image>().ToList();
        powerUpSlots.RemoveAt(0);
        int slot = 0;

        if (chapterInfo.chapterData.coinsSpawnFrequency != SpawnFrequency.NONE)
        {
            if (useQuestionmarks)
            {
                powerUpSlots[slot].sprite = questionmarkSpriteFromDataManager;
            }
            else
            {
                powerUpSlots[slot].sprite = collectibleSpritesFromDataManager.Find(x => x.collectibleType == CollectibleType.FROINS && x.frequency == chapterInfo.chapterData.coinsSpawnFrequency).collectibleSprite;
            }
            slot++;
        }

        if (chapterInfo.chapterData.levelUpSpawnFrequency != SpawnFrequency.NONE)
        {
            if (useQuestionmarks)
            {
                powerUpSlots[slot].sprite = questionmarkSpriteFromDataManager;
            }
            else
            {
                powerUpSlots[slot].sprite = collectibleSpritesFromDataManager.Find(x => x.collectibleType == CollectibleType.LEVEL_UP && x.frequency == chapterInfo.chapterData.levelUpSpawnFrequency).collectibleSprite;
            }
            slot++;
        }

        if (chapterInfo.chapterData.healthSpawnFrequency != SpawnFrequency.NONE)
        {
            if (useQuestionmarks)
            {
                powerUpSlots[slot].sprite = questionmarkSpriteFromDataManager;
            }
            else
            {
                powerUpSlots[slot].sprite = collectibleSpritesFromDataManager.Find(x => x.collectibleType == CollectibleType.HEALTH && x.frequency == chapterInfo.chapterData.healthSpawnFrequency).collectibleSprite;
            }
            slot++;
        }

        foreach (CollectibleSpawnFrequency powerUp in powerUps)
        {
            Image powerUpSlot = powerUpSlots[slot];

            if (powerUp.Frequency != SpawnFrequency.NONE)
            {
                if (powerUp.Type == CollectibleType.FROINS || powerUp.Type == CollectibleType.LEVEL_UP || powerUp.Type == CollectibleType.HEALTH)
                {
                    if (useQuestionmarks)
                    {
                        powerUpSlot.sprite = questionmarkSpriteFromDataManager;
                    }
                    else
                    {
                        powerUpSlot.sprite = collectibleSpritesFromDataManager.Find(x => x.collectibleType == powerUp.Type && x.frequency == powerUp.Frequency).collectibleSprite;
                    }
                    slot++;
                }
                else if (!BuildManager.instance.demoBuild)
                {
                    if (useQuestionmarks)
                    {
                        powerUpSlot.sprite = questionmarkSpriteFromDataManager;
                    }
                    else
                    {
                        powerUpSlot.sprite = collectibleSpritesFromDataManager.Find(x => x.collectibleType == powerUp.Type).collectibleSprite;
                    }
                    slot++;
                }

                if (slot >= powerUpSlots.Count)
                {
                    break;
                }
            }
        }

        while (slot < powerUpSlots.Count)
        {
            powerUpSlots[slot].sprite = null;
            slot++;
        }
    }

    private void DisplayChapterText(Chapter chapterInfo, TextMeshProUGUI infoTitleText, TextMeshProUGUI infoDescriptionText)
    {
        // Set chapter info
        infoTitleText.SetText(chapterInfo.chapterData.chapterTitle);
        // Find a frog name to use in the description.
        string frogName = "";

        // First look for if the chapter can only be played by a specific characater and use their name.
        foreach (ChapterConditionsChunk chunk in chapterInfo.chapterData.conditions)
        {
            foreach (ChapterCondition condition in chunk.conditionsList)
            {
                if (condition.conditionType == ChapterConditionType.CHARACTER)
                {
                    frogName = condition.characterData.characterName;
                    break;
                }
            }
            if (frogName != "") break;
        }

        // If the chapter is not tied to a specific character get the name of the latest played frog, if there is one.
        if (RunManager.instance.currentPlayedCharacter.characterData != null && frogName == "")
        {
            frogName = RunManager.instance.currentPlayedCharacter.characterData.characterName;
        }

        // If no frog name was found, use "Frog" as default.
        if (frogName == "")
        {
            frogName = "Frog";
        }

        infoDescriptionText.SetText(chapterInfo.chapterData.GetDescription(frogName));
    }

    private void DisplayUnplayedChapterText(TextMeshProUGUI infoTitleText, TextMeshProUGUI infoDescriptionText, bool partOfDemo)
    {
        // Set chapter info
        if (BuildManager.instance.demoBuild && !partOfDemo)
        {
            infoDescriptionText.SetText("This chapter isn't part of the demo unfortunatly.");
        }
        else
        {
            infoDescriptionText.SetText("???");
        }
        
        infoTitleText.SetText("???");
    }

    // Used for displaying info when picking chapter and looking at the chapter on the pause screen.
    public bool DisplayChapterPage(Chapter chapterInfo, TextMeshProUGUI infoTitleText, TextMeshProUGUI infoDescriptionText, bool setUpMaterials, GameObject fixedCollectiblesParent, GameObject powerUpsParent)
    {
        DisplayChapterText(chapterInfo, infoTitleText, infoDescriptionText);
        bool materialsSetUp = DisplayFixedCollectibles(chapterInfo, fixedCollectiblesParent, setUpMaterials, false);
        DisplayCollectiblesAndPowerUps(chapterInfo, powerUpsParent, false);

        return materialsSetUp;
    }

    // Used for displaying chapter info in the chapter collection book.
    public bool DisplayChapterSpread(Chapter chapterInfo, bool setUpMaterials)
    {
        bool useQuestionmarks = true;
        if (questionmarkSpriteFromDataManager == null)
        {
            questionmarkSpriteFromDataManager = DataManager.instance.questionmarkSprite;
        }

        if (bigQuestionmarkSpriteFromDataManager == null)
        {
            bigQuestionmarkSpriteFromDataManager = DataManager.instance.bigQuestionmarkSprite;
        }

        if (chapterInfo.attemptCountByCharacters.Count > 0) // This chapter has been played.
        {
            DisplayChapterText(chapterInfo, infoTitleText, infoDescriptionText);
            useQuestionmarks = false;
        }
        else // This chapter has not been played.
        {
            DisplayUnplayedChapterText(infoTitleText, infoDescriptionText, chapterInfo.chapterData.partOfDemo);
        }

        DisplayChaptersInThisStory(chapterInfo, chaptersInStoryText, extraChaptersInStoryText);
        toadsMessage.SetActive(false);
        DisplayStars(chapterInfo, starParent);
        DisplayObstaclesInfo(chapterInfo, obstaclesParent, useQuestionmarks);
        DisplayBugTypes(chapterInfo, bugTypeParent, useQuestionmarks);
        DisplayBountyCount(chapterInfo, useQuestionmarks);

        bool materialsSetUp = DisplayFixedCollectibles(chapterInfo, fixedCollectiblesParent, setUpMaterials, useQuestionmarks);
        DisplayCollectiblesAndPowerUps(chapterInfo, powerUpsParent, useQuestionmarks);

        return materialsSetUp;
    }

    private void DisplayBountyCount(Chapter chapterInfo, bool useQuestionmarks)
    {
        if (useQuestionmarks)
        {
            bountyCountParent.SetActive(false);
        }
        else
        {
            bountyCountParent.SetActive(true);
            bountyCountText.SetText(bountyCountPrefix + chapterInfo.chapterData.bountyBugs.Count);
        }
    }

    private void DisplayBugTypes(Chapter chapterInfo, GameObject bugTypeParent, bool useQuestionmarks)
    {
        List<Image> bugTypeSlots = bugTypeParent.GetComponentsInChildren<Image>().ToList();
        bugTypeSlots.RemoveAt(0);
        int slot = 0;

        if (useQuestionmarks)
        {
            bugTypeSlots[slot].sprite = bigQuestionmarkSpriteFromDataManager;
            slot++;
        }
        else
        {
            List<EnemyType> enemyTypes = new List<EnemyType>();

            foreach (WaveData wave in chapterInfo.chapterData.wavesList)
            {
                foreach (EnemySpawn enemy in wave.enemies)
                {
                    if (enemyTypes.Contains(enemy.enemyType) == false)
                    {
                        enemyTypes.Add(enemy.enemyType);
                        if (enemyTypes.Count >= 6)
                        {
                            break;
                        }
                    }
                }

                if (enemyTypes.Count >= 6)
                {
                    break;
                }
            }

            foreach (EnemyType enemyType in enemyTypes)
            {
                bugTypeSlots[slot].enabled = true;
                bugTypeSlots[slot].sprite = DataManager.instance.bugTypeSprites.Find(x => x.bugType == enemyType).bugTypeSprites;
                slot++;
            }
        }

        while (slot < 6)
        {
            bugTypeSlots[slot].enabled = false;
            slot++;
        }
    }

    private void DisplayObstaclesInfo(Chapter chapterInfo, GameObject obstacleParent, bool useQuestionmarks)
    {
        int amountOfPonds = (int)chapterInfo.chapterData.pondsSpawnFrequency;
        int amountOfRocks = (int)chapterInfo.chapterData.rocksSpawnFrequency;
        List<Image> obstaclesSlots = obstacleParent.GetComponentsInChildren<Image>().ToList();
        obstaclesSlots.RemoveAt(0);
        int slot = 0;

        if (useQuestionmarks)
        {
            obstaclesSlots[slot].sprite = questionmarkSpriteFromDataManager;
            slot++;
            obstaclesSlots[slot].sprite = questionmarkSpriteFromDataManager;
            slot++;
        }
        else
        {
            obstaclesSlots[slot].sprite = DataManager.instance.obstacleSprites.Find(x => x.obstacleName == "Ponds").obstacleSprites[amountOfPonds];
            slot++;
            obstaclesSlots[slot].sprite = DataManager.instance.obstacleSprites.Find(x => x.obstacleName == "Rocks").obstacleSprites[amountOfRocks];
            slot++;
        }

        while (slot < obstaclesSlots.Count)
        {
            obstaclesSlots[slot].sprite = null;
            slot++;
        }
    }

    private void DisplayStars(Chapter chapterInfo, GameObject starParent)
    {
        List<CharacterCount> charactersThatCompletedTheChapter = chapterInfo.completionCountByCharacters;
        List<Image> starSlots = starParent.GetComponentsInChildren<Image>().ToList();
        starSlots.RemoveAt(0);
        int slot = 0;

        // Show the star of each character that have completed the chapter.
        foreach (CharacterCount character in charactersThatCompletedTheChapter)
        {
            Image starSlot = starSlots[slot];

            starSlot.sprite = CharacterManager.instance.GetCharacterData(character.characterIdentifier).characterStarSprite;
            slot++;
        }

        if (chapterInfo.chapterID == "[CH_ENDING_TOAD]")
        {
            if (chapterInfo.attemptCountByCharacters.Count > 0)
            {
                toadsMessage.SetActive(true);
                Sprite toadStarSprite = CharacterManager.instance.GetCharacterData(chapterInfo.attemptCountByCharacters[0].characterIdentifier).characterStarSprite;
                Image starSlot = starSlots[slot];

                starSlot.sprite = toadStarSprite;
                slot++;
            }
        }

        while (slot < starSlots.Count)
        {
            starSlots[slot].sprite = null;
            slot++;
        }

        List<CharacterData> listOfCharactersThatCanPlayThisChapter = new List<CharacterData>();

        // Change the color of the border if all characters that can play this chapter have completed the chapter.
        foreach (ChapterConditionsChunk chunk in chapterInfo.chapterData.conditions)
        {
            foreach (ChapterCondition condition in chunk.conditionsList)
            {
                if (condition.conditionType == ChapterConditionType.CHARACTER)
                {
                    listOfCharactersThatCanPlayThisChapter.Add(condition.characterData);
                }
            }
        }

        // Turn frame gold.
        if (charactersThatCompletedTheChapter.Count == CharacterManager.instance.charactersScriptableObjectsList.Count || (listOfCharactersThatCanPlayThisChapter.Count > 0 && listOfCharactersThatCanPlayThisChapter.Count == charactersThatCompletedTheChapter.Count) || (chapterInfo.chapterID == "[CH_ENDING_TOAD]" && chapterInfo.attemptCountByCharacters.Count > 0))
        {
            starParent.GetComponent<Image>().color = goldFrameColor;
        }
        else
        {
            starParent.GetComponent<Image>().color = defaultFrameColor;
        }
    }

    private void DisplayChaptersInThisStory(Chapter chapterInfo, TextMeshProUGUI chaptersInStoryText, TextMeshProUGUI extraChaptersInStoryText)
    {
        GameObject parent = chaptersInStoryText.transform.parent.gameObject;
        Story thisStory = StoryManager.instance.GetTheStoryThatContainsThisChapter(chapterInfo.chapterData);
        int chapterIndexInStory = thisStory.listOfChaptersInStory.IndexOf(chapterInfo.chapterData);
        string text = "This chapter is part of a story\n\n";


        if (thisStory.listOfChaptersInStory.Count == 1)
        {
            // Hide the note.
            parent.SetActive(false);
        }
        else if (thisStory.nameOfStory == "The riddle") // Because this story has a branch.
        {
            // Show the note.
            parent.SetActive(true);
            // Set size of note game objects.
            chaptersInStoryText.transform.parent.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 214f);

            // Set text for the first chapter and one of the branches.
            for (int chapterIndex = 0; chapterIndex < 3; chapterIndex++)
            {
                Chapter thisChapter = ChapterManager.instance.GetChapterFromID(thisStory.listOfChaptersInStory[chapterIndex].chapterID);
                string displayThisText;
                if (thisChapter.attemptCountByCharacters.Count == 0)
                {
                    if (chapterIndex == chapterIndexInStory)
                    {
                        displayThisText = selectedTextColor + "???" + defaultTextColor;
                    }
                    else
                    {
                        displayThisText = "???";
                    }
                }
                else
                {
                    if (chapterIndex == chapterIndexInStory)
                    {
                        displayThisText = selectedTextColor + thisChapter.chapterData.chapterTitle + defaultTextColor;
                    }
                    else
                    {
                        displayThisText = thisChapter.chapterData.chapterTitle;
                    }
                }

                text += "- " + displayThisText + "\n";

                if (chapterIndex == 0) text += "\n";
            }

            // Show extra text objects and set the text.
            extraChaptersInStoryText.gameObject.SetActive(true);
            string moreChaptersText = "";
            for (int chapterIndex = 3; chapterIndex < 5; chapterIndex++)
            {
                Chapter thisChapter = ChapterManager.instance.GetChapterFromID(thisStory.listOfChaptersInStory[chapterIndex].chapterID);
                string displayThisText;
                if (thisChapter.attemptCountByCharacters.Count == 0)
                {
                    displayThisText = SelectedStoryText("???", chapterIndex == chapterIndexInStory);
                }
                else
                {
                    displayThisText = SelectedStoryText(thisChapter.chapterData.chapterTitle, chapterIndex == chapterIndexInStory);
                }

                moreChaptersText += "- " + displayThisText + "\n";
            }

            extraChaptersInStoryText.SetText(moreChaptersText);
        }
        else
        {
            // Show the note.
            parent.SetActive(true);
            // Set size of note game objects.
            chaptersInStoryText.transform.parent.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 149f);
            // Hide extra text object (used for "the riddle").
            extraChaptersInStoryText.gameObject.SetActive(false);

            // Set text.
            for (int chapterIndex = 0; chapterIndex < thisStory.listOfChaptersInStory.Count; chapterIndex++)
            {
                Chapter thisChapter = ChapterManager.instance.GetChapterFromID(thisStory.listOfChaptersInStory[chapterIndex].chapterID);
                string displayThisText;
                if (thisChapter.attemptCountByCharacters.Count == 0)
                {
                    if (chapterIndex == chapterIndexInStory)
                    {
                        displayThisText = selectedTextColor + "???" + defaultTextColor;
                    }
                    else
                    {
                        displayThisText = "???";
                    }
                }
                else
                {
                    if (chapterIndex == chapterIndexInStory)
                    {
                        displayThisText = selectedTextColor + thisChapter.chapterData.chapterTitle + defaultTextColor;
                    }
                    else
                    {
                        displayThisText = thisChapter.chapterData.chapterTitle;
                    }
                }

                text += "- " + displayThisText + "\n";
            }
        }

        // Update and display list.
        chaptersInStoryText.SetText(text);
    }

    private string SelectedStoryText(string chapterName, bool selectedChaper)
    {
        string displayThisText = "";

        if (selectedChaper)
        {
            displayThisText = selectedTextColor + chapterName + defaultTextColor;
        }
        else
        {
            displayThisText = chapterName;
        }

        return displayThisText;
    }

    private bool SetUpMaterials(GameObject fixedCollectiblesParent)
    {
        List<Image> fixedCollectibleSlots = fixedCollectiblesParent.GetComponentsInChildren<Image>().ToList();
        foreach (Image fixedCollectible in fixedCollectibleSlots)
        {
            Material mat = Instantiate(fixedCollectible.material);
            fixedCollectible.material = mat;
        }

        return true;
    }
}
