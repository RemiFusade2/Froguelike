using FMODUnity;
using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnityEngine.XR;

[System.Flags]
public enum GameMode
{
    NONE = 0,
    HARD = 1, // +50%
    HARDER = 1 << 1, // +100%
    HARDEST = 1 << 2, // +200%
    HARDESTER = 1 << 3, // +400%
    TIME_HALF = 1 << 4,
    TIME_DOUBLE = 1 << 5,
    BUGS_UP = 1 << 6, // All bugs one tier up (if possible)
    BUGS_DOWN = 1 << 7, // All bugs one tier down (if possible)
    BUGS_MAX = 1 << 8, // All bugs tier 5
    BUGS_MIN = 1 << 9, // All bugs tier 1
    POWER_UP_FREEZE = 1 << 10,
    POWER_UP_POISON = 1 << 11,
    POWER_UP_CURSE = 1 << 12,
    POWER_UP_SUPERFROG = 1 << 13,
    POWER_UP_PARTY = 1 << 14,
    POWER_UP_GOOP = 1 << 15,
    POWER_UP_UP = 1 << 16,
    POWER_UP_DOWN = 1 << 17,
    IGNORE_ETERNALS = 1 << 18,
    TIME_ENDLESS = 1 << 19
}

[System.Serializable]
public class RunItemInfo
{
    // Defined at runtime, using RunItemData
    public string itemName;

    [System.NonSerialized]
    public int level; // current level, used only during a Run

    public RunItemData GetRunItemData()
    {
        if (this is RunStatItemInfo)
        {
            return (this as RunStatItemInfo).itemData;
        }
        if (this is RunWeaponInfo)
        {
            return (this as RunWeaponInfo).weaponItemData;
        }
        return null;
    }

    public override bool Equals(object obj)
    {
        bool equ = false;
        if (obj is RunItemInfo)
        {
            equ = (obj as RunItemInfo).itemName.Equals(this.itemName);
        }
        return equ;
    }

    public override int GetHashCode()
    {
        return itemName.GetHashCode();
    }
}

[System.Serializable]
public class RunStatItemInfo : RunItemInfo
{
    public RunStatItemData itemData;
}

[System.Serializable]
public class RunWeaponInfo : RunItemInfo
{
    public RunWeaponItemData weaponItemData;

    public List<GameObject> activeWeaponsList; // current active weapons

    public int killCount;

    public RunWeaponInfo()
    {
        activeWeaponsList = new List<GameObject>();
    }
}


[System.Serializable]
public class UILevelUpChoicePanel
{
    public GameObject parentPanel;

    public CLevelUpChoiceButtonBehaviour choiceButtonBehaviourComponent;

    public Image frame;
    public Image animation;

    public Image background;
    public Image animatedBackground;

    public Animator animator;

    public TextMeshProUGUI title;
    public TextMeshProUGUI level;
    public TextMeshProUGUI description;
    public Image itemIcon;

    public GameObject frusionParentPanel;
    public Image frusionItemIcon1;
    public Image frusionItemIcon2;
    public Image frusionItemIcon3;
    public GameObject frusionAndNewItemParentPanel;
    public GameObject frusionAndNewTongueParentPanel;
    public GameObject frusionAndPermanentParentPanel;

    public GameObject newItemParentPanel;
    public GameObject newTongueParentPanel;
    public GameObject maxLevelParentPanel;
    public GameObject permanentParentPanel;

    private UILevelUpChoicePanelStyle currentStyle;

    /// <summary>
    /// When Choice Panel is initialized, save its style (depends on the type of item it shows)
    /// </summary>
    /// <param name="style"></param>
    public void SetPanelStyle(UILevelUpChoicePanelStyle style)
    {
        currentStyle = style;
        parentPanel.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, currentStyle.buttonHeight);
        choiceButtonBehaviourComponent.SetUILevelUpChoicePanel(this);
    }

    /// <summary>
    /// When Choice Panel changes animation state, set its sub style (colors) (depends on its enabled/selected/pressed status)
    /// </summary>
    /// <param name="substyleName"></param>
    public void SetSubStyle(string substyleName)
    {
        UILevelUpChoicePanelColors panelColors = currentStyle.normal;
        switch (substyleName)
        {
            case "Normal":
                panelColors = currentStyle.normal;
                break;
            case "Pressed":
                panelColors = currentStyle.pressed;
                break;
            case "Highlighted":
                panelColors = currentStyle.highlighted;
                break;
            case "Disabled":
                panelColors = currentStyle.disabled;
                break;
            case "Selected":
                panelColors = currentStyle.selected;
                break;
            case "Banish":
                panelColors = currentStyle.banish;
                break;
        }

        frame.color = panelColors.frameColor;
        background.color = panelColors.backgroundColor;
        animation.color = panelColors.animationColor;
        animatedBackground.gameObject.SetActive(panelColors.useAnimatedBackground);
        if (panelColors.useAnimatedBackground)
            animatedBackground.color = panelColors.animatedBackgroundColor;
    }
}

[System.Serializable]
public class UILevelUpChoicePanelColors
{
    public Color frameColor;
    public Color backgroundColor;
    public Color animationColor;

    public bool useAnimatedBackground;
    public Color animatedBackgroundColor;
}

[System.Serializable]
public class UILevelUpChoicePanelStyle
{
    public int buttonHeight;
    public UILevelUpChoicePanelColors normal;
    public UILevelUpChoicePanelColors highlighted;
    public UILevelUpChoicePanelColors pressed;
    public UILevelUpChoicePanelColors selected;
    public UILevelUpChoicePanelColors banish;
    public UILevelUpChoicePanelColors disabled;
}


public class RunManager : MonoBehaviour
{
    // Singleton
    public static RunManager instance;

    [Header("Settings - Logs")]
    public VerboseLevel logsVerboseLevel = VerboseLevel.NONE;

    [Header("References")]
    public FrogCharacterController player;
    public Transform fliesParent;
    public ParticleSystem levelUpParticleSystem;
    public ParticleSystem confettiParticleSystem;

    [Header("References - UI")]
    public Slider xpSlider;
    public TextMeshProUGUI levelText;
    [Space]
    public TextMeshProUGUI currencyText;
    [Space]
    public string timerPrefix;
    public TextMeshProUGUI timerText;
    [Space]
    public string killCountPrefix;
    public TextMeshProUGUI killCountText;
    [Space]
    public string extraLivesPrefix;
    public TextMeshProUGUI extraLivesCountText;
    [Space]
    public TextMeshProUGUI conditionCountText;
    public Image conditionCountIcon;
    [Space]
    public Transform tongueSlotsBackgroundsParent;
    public Transform tongueSlotsIconsParent;
    public Transform statItemSlotsBackgroundsParent;
    public Transform statItemSlotsIconsParent;
    public GameObject slotBackgroundPrefab;
    public GameObject slotIconPrefab;
    [Space]
    public Transform compassParent;
    public GameObject compassArrowPrefab;

    [Header("References - UI Level Up")]
    public GameObject levelUpPanel;
    public List<UILevelUpChoicePanel> levelUpChoicesPanels;
    public UILevelUpChoicePanelStyle levelUpChoicesPanelStyle_newItem;
    public UILevelUpChoicePanelStyle levelUpChoicesPanelStyle_levelUpItem;
    public UILevelUpChoicePanelStyle levelUpChoicesPanelStyle_maxLevelItem;
    public UILevelUpChoicePanelStyle levelUpChoicesPanelStyle_frusion;
    public UILevelUpChoicePanelStyle levelUpChoicesPanelStyle_permanent;
    public UILevelUpChoicePanelStyle levelUpChoicesPanelStyle_consumable;
    [Space]
    public GameObject rerollPostit;
    public Button rerollButton;
    public TextMeshProUGUI rerollCount;
    public GameObject banishPostit;
    public Button banishButton;
    public TextMeshProUGUI banishCount;
    public GameObject skipPostit;
    public Button skipButton;
    public TextMeshProUGUI skipCount;

    [Header("References - UI Found Fixed Collectible")]
    public GameObject fixedCollectibleFoundPanel;
    public TextMeshProUGUI fixedCollectibleTitleText;
    public TextMeshProUGUI fixedCollectibleNameText;
    public TextMeshProUGUI fixedCollectibleBonusText;
    public Image fixedCollectibleItemIcon;
    public Image fixedCollectibleFriendIcon;
    public Image fixedCollectibleHatIcon;
    [Space]
    public GameObject fixedCollectibleTwoButtonsPanel;
    public Button fixedCollectibleTwoButtonsAcceptButton;
    public TextMeshProUGUI fixedCollectibleTwoButtonsAcceptText;
    public TextMeshProUGUI fixedCollectibleTwoButtonsRefuseText;
    [Space]
    public GameObject fixedCollectibleForceAcceptPanel;
    public TextMeshProUGUI fixedCollectibleForceAcceptDescriptionText;
    public Button fixedCollectibleForceAcceptButton;
    public TextMeshProUGUI fixedCollectibleForceAcceptText;
    [Space]
    public GameObject fixedCollectibleForceRefusePanel;
    public TextMeshProUGUI fixedCollectibleForceRefuseDescriptionText;
    public Button fixedCollectibleForceRefuseButton;
    public TextMeshProUGUI fixedCollectibleForceRefuseText;

    [Header("Settings - In game UI")]
    public Color defaultTextColor;
    public Color highlightedTextColor;

    [Header("Settings - Chapter count")]
    public int maxChaptersInARun = 5;

    [Header("Settings - XP")]
    [Tooltip("This curve is the xp needed per level")]
    public AnimationCurve xpNeededForEachLevelCurve; // curve applied on the xp needed factor
    [Tooltip("This curve will be applied on the earned. Time is the time since last level up.")]
    public AnimationCurve xpFactorRelativeToTimeSinceLastLevelup; // curve applied on the xp needed factor

    [Header("Settings - End of chapter")]
    public float delayAfterEndOfChapter = 5;
    public float enemiesSpeedFactorAfterEndOfChapter = 4;
    public Color timerTextColorDuringChapter;
    public Color timerTextColorAfterEndOfChapter;

    [Header("Runtime - XP")]
    public float xp;
    public int level;
    public float lastLevelUpTime;

    [Header("Runtime - Current played game mode")]
    public GameMode playedGameModes;
    [Space]
    public float gameModeBugHPMultiplier;
    public float gameModeBugSpeedMultiplier;
    public float gameModeBugDamageMultiplier;
    public float gameModeFroinsMultiplier;

    [Header("Runtime - Current played character")]
    public PlayableCharacter currentPlayedCharacter;

    [Header("Runtime - Current played chapter")]
    public List<Chapter> completedChaptersList;
    public int[] playedChaptersKillCounts;
    public int[] playedChaptersBountyEatCounts;
    public Chapter currentChapter;
    public float chapterRemainingTime; // in seconds

    [Header("Runtime - Current played wave")]
    public int currentWaveIndex;
    public float waveRemainingTime; // in seconds

    [Header("Runtime - Collected currency")]
    public long currentCollectedCurrency;

    [Header("Runtime - Run Items")]
    public List<RunItemInfo> ownedItems;

    [Header("Runtime - Leveling Up")]
    public List<RunItemData> selectionOfPossibleRunItemsList;
    public bool levelUpChoiceIsVisible;
    public float nextLevelXp;
    [Space]
    public bool rerollsAvailable;
    public bool banishesAvailable;
    public bool skipsAvailable;
    [Space]
    public List<RunItemData> banishedItemsList;
    public bool isUsingBanishForCurrentItemSelection;

    [Header("Runtime - Fixed collectible")]
    public bool fixedCollectibleFoundPanelIsVisible;
    public FixedCollectible fixedCollectibleInfo;

    [Header("Runtime - Compass")]
    public List<CompassArrowBehaviour> compassArrowsList;

    private float runPlayTime;
    private float runTotalTime; // pause time included
    private float runTimeModifer; // Used to modify a chapters time.
    private bool runIsEndless; // ENDLESS MODE!
    private int endlessModeBountyCount;

    private Coroutine setCurrencyTextMeshColorCoroutine;
    private Coroutine setExtraLivesTextMeshColorCoroutine;

    private WaveData currentWaveEndlessMode;

    #region Unity Callback Methods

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

    void Start()
    {
        HideCollectFixedCollectiblePanel();
        InvokeRepeating("UpdateMap", 0.2f, 0.5f);
    }

    private void Update()
    {
        runPlayTime += Time.deltaTime;
        runTotalTime += Time.unscaledDeltaTime;

        if (GameManager.instance.isGameRunning && (currentChapter != null || IsCurrentRunEndless()) && Time.timeScale > 0)
        {
            // Spawn current wave
            EnemiesManager.instance.TrySpawnWave(GetCurrentWave());

            // Spawn bounties
            if (currentChapter != null)
            {
                int playedTimeThisChapter = Mathf.RoundToInt(currentChapter.chapterData.chapterLengthInSeconds - chapterRemainingTime);
                float delayDuringWhichWeTryToSpawnBounties = 5; // For 5 seconds after bounty spawn time, we try to spawn bounty
                for (int i = 0; i < currentChapter.chapterData.bountyBugs.Count; i++)
                {
                    BountyBug bounty = currentChapter.chapterData.bountyBugs[i];
                    if (playedTimeThisChapter >= bounty.spawnTime && playedTimeThisChapter <= bounty.spawnTime + delayDuringWhichWeTryToSpawnBounties)
                    {
                        EnemiesManager.instance.TrySpawnBounty(i, bounty);
                    }
                }
            }
            else if (IsCurrentRunEndless())
            {
                // In endless mode, we spawn random bounties sometimes. One every 2 minutes
                int playedTime = Mathf.RoundToInt(runPlayTime);
                int equivalentChapterCount = (playedTime / 300) + 1;
                if (playedTime / 120 > endlessModeBountyCount)
                {
                    EnemyType bountyType = EnemyType.PLANT;
                    while (bountyType == EnemyType.PLANT)
                    {
                        bountyType = (EnemyType)Random.Range(0, 6);
                    }

                    EnemyMovePattern bountyMovePattern = new EnemyMovePattern(EnemyMovePatternType.FOLLOW_PLAYER, Random.Range(1.2f, 1.8f));
                    BountyBug randomBounty = new BountyBug(bountyType,
                        overrideHealthMultiplier: false, healthMultiplier: 10,
                        overrideDamageMultiplier: false, damageMultiplier: 5,
                        overrideXpMultiplier: false, xpMultiplier: 10,
                        overrideKnockbackResistance: false, knockbackResistance: 5,
                        movePattern: bountyMovePattern, overrideRewards: false);

                    int bountyTier;
                    bountyTier = Random.Range(1 + (equivalentChapterCount / 2), 1 + (equivalentChapterCount));
                    bountyTier += Random.Range(-1, 2);
                    bountyTier = Mathf.Clamp(bountyTier, 1, 5);
                    randomBounty.tierFormula = bountyTier.ToString();

                    endlessModeBountyCount++;
                    EnemiesManager.instance.TrySpawnBounty(endlessModeBountyCount, randomBounty);
                }
            }

            // Wave remaining time decreases
            waveRemainingTime -= Time.deltaTime;

            if (waveRemainingTime < 0)
            {
                // When wave is finished, move on to the next one
                if (currentChapter != null)
                {
                    currentWaveIndex = (currentWaveIndex + 1) % currentChapter.chapterData.wavesList.Count;
                    EnemiesManager.instance.InitializeWave(GetCurrentWave());
                    waveRemainingTime = GetCurrentWave().duration * runTimeModifer;
                }
                else if (IsCurrentRunEndless())
                {
                    currentWaveIndex++;
                    currentWaveEndlessMode = null;
                    WaveData randomWaveData = GetCurrentWave();
                    EnemiesManager.instance.InitializeWave(randomWaveData);
                    waveRemainingTime = randomWaveData.duration;
                }
            }

            if (currentChapter != null)
            {
                // Update condition counter
                UpdateNextChapterConditionCount();
            }
        }
    }

    #endregion

    #region Accessors

    public bool IsCurrentRunEndless()
    {
        return runIsEndless;
    }

    public float CurrentRunPlayTime()
    {
        return runPlayTime;
    }

    public bool IsCurrentRunWon()
    {
        return completedChaptersList.Count >= maxChaptersInARun;
    }

    private WaveData GetRandomWave()
    {
        WaveData result = new WaveData();
        result.duration = 60;
        result.enemies = new List<EnemySpawn>();
        int playedTime = Mathf.RoundToInt(runPlayTime);
        int equivalentChapterCount = (playedTime / 300) + 1;

        int enemyCount = Random.Range(2 + (equivalentChapterCount / 2), 3 + equivalentChapterCount);
        enemyCount = Mathf.Clamp(enemyCount, 1, 10);
        bool atLeastOneMovingEnemy = false;
        float enemiesPerSecond = 0;
        float minimumEnemiesPerSecond = 7 + (playedTime / 120);
        for (int i = 0; i < enemyCount; i++)
        {
            EnemySpawn enemySpawn = new EnemySpawn();

            EnemyType enemyType = (EnemyType)Random.Range(0, 6);
            if (i == enemyCount-1 && !atLeastOneMovingEnemy && enemyType == EnemyType.PLANT)
            {
                enemyType = EnemyType.FLY;
            }
            enemySpawn.enemyType = enemyType;

            EnemyMovePatternType movePatternType = EnemyMovePatternType.FOLLOW_PLAYER;
            float speedFactor = Random.Range(0.5f, 1.5f);
            float cooldown = Random.Range(0.1f, 1.0f);
            switch (enemyType)
            {
                case EnemyType.BUTTERFLY:
                    movePatternType = (Random.Range(0, 5) == 0) ? EnemyMovePatternType.FOLLOW_PLAYER : EnemyMovePatternType.STRAIGHT_LINE;
                    if (movePatternType == EnemyMovePatternType.STRAIGHT_LINE)
                        speedFactor += 0.5f;
                    atLeastOneMovingEnemy = true;
                    break;
                case EnemyType.MOSQUITO:
                    movePatternType = (Random.Range(0, 5) == 0) ? EnemyMovePatternType.FOLLOW_PLAYER : EnemyMovePatternType.DIRECTIONLESS;
                    if (movePatternType == EnemyMovePatternType.DIRECTIONLESS)
                        speedFactor -= 0.2f;
                    atLeastOneMovingEnemy = true;
                    break;
                case EnemyType.WASP:
                    movePatternType = (Random.Range(0, 5) == 0) ? EnemyMovePatternType.FOLLOW_PLAYER : EnemyMovePatternType.BOUNCE_ON_EDGES;
                    if (movePatternType == EnemyMovePatternType.BOUNCE_ON_EDGES)
                    {
                        speedFactor += 0.2f;
                        cooldown *= 4;
                    }
                    atLeastOneMovingEnemy = true;
                    break;
                case EnemyType.PLANT:
                    movePatternType = EnemyMovePatternType.NO_MOVEMENT;
                    break;
                default:
                    atLeastOneMovingEnemy = true;
                    break;
            }

            enemySpawn.movePattern = new EnemyMovePattern(movePatternType, speedFactor, bouncecount: Random.Range(1,5));

            int tier = 1;
            if (i > 0)
            {
                tier = Random.Range(1 + (playedTime / 300), 2 + (playedTime / 200));
                tier += Random.Range(-1, 2);
                tier = Mathf.Clamp(tier, 1, 5);
            }
            string tierFormula = tier.ToString();
            enemySpawn.tierFormula = tierFormula;

            int patternTypeRandomValue = Random.Range(0, 4);
            int amount = 1;
            SpawnPatternType patternType = SpawnPatternType.RANDOM;
            enemySpawn.spawnPattern = new SpawnPattern();
            if (patternTypeRandomValue <= 1)
            {
                patternType = SpawnPatternType.RANDOM;
                amount = Random.Range(1, 10);
                cooldown *= amount;
            }
            else if (patternTypeRandomValue == 2)
            {
                patternType = SpawnPatternType.CHUNK;
                amount = Random.Range(1, 10);
                cooldown *= amount;
            }
            else if (patternTypeRandomValue == 3)
            {
                patternType = SpawnPatternType.SHAPE;
                SetRandomShape(enemySpawn.spawnPattern);
                amount = enemySpawn.spawnPattern.shapeCenteredOnFrog ? Random.Range(15,50) : Random.Range(5, 10);
                cooldown *= amount;
            }

            cooldown = Mathf.Clamp(cooldown, 0.05f, 30);

            enemiesPerSecond += (amount / cooldown);
            if (i == enemyCount - 1 && enemiesPerSecond < minimumEnemiesPerSecond)
            {
                amount += Mathf.FloorToInt((minimumEnemiesPerSecond - enemiesPerSecond) * cooldown);
            }

            enemySpawn.spawnCooldown = cooldown;
            enemySpawn.spawnPattern.spawnPatternType = patternType;
            enemySpawn.spawnPattern.spawnAmount = amount;

            result.enemies.Add(enemySpawn);
        }

        return result;
    }

    private void SetRandomShape(SpawnPattern pattern)
    {
        pattern.shapeCenteredOnFrog = false;
        pattern.shapeOrientationIsRandomized = true;
        pattern.shapeOrientationMinAngle = Random.Range(0, 90.0f);
        pattern.shapeOrientationMaxAngle = Random.Range(90, 270.0f);
        int shapeRandomValue = Random.Range(0, 4);
        switch(shapeRandomValue)
        {
            case 0:
                pattern.spawnPatternShape = SpawnShape.CIRCLE_ARC;
                pattern.shapeCenteredOnFrog = Random.Range(0,3) == 0;
                pattern.circleArcRadius = pattern.shapeCenteredOnFrog ? Random.Range(20,30) : Random.Range(2, 5);
                pattern.circleArcStartAngle = Random.Range(0, 90);
                pattern.circleArcEndAngle = pattern.circleArcStartAngle + Random.Range(90, 270);
                break;
            case 1:
                pattern.spawnPatternShape = SpawnShape.SPIRAL;
                pattern.shapeCenteredOnFrog = Random.Range(0, 3) != 0;
                pattern.spiralStartRadius = pattern.shapeCenteredOnFrog ? Random.Range(20, 30.0f) : Random.Range(2, 4.0f);
                pattern.spiralRadiusIncreasePerFullRotation = pattern.shapeCenteredOnFrog ? Random.Range(5, 15.0f) : Random.Range(1, 3.0f);
                pattern.spiralStartAngle = Random.Range(0, 360);
                pattern.spiralEndAngle = Random.Range(720, 2000);
                pattern.spiralIsClockwise = Random.Range(0, 2) != 0;
                break;
            case 2:
                pattern.spawnPatternShape = SpawnShape.STRAIGHT_LINE;
                pattern.lineAngle = Random.Range(0, 90.0f);
                pattern.lineLength = Random.Range(2, 8.0f);
                break;
            case 3:
                pattern.spawnPatternShape = SpawnShape.WAVE_LINE;
                pattern.lineAngle = Random.Range(0, 90.0f);
                pattern.lineLength = Random.Range(2, 8.0f);
                pattern.waveLineAmplitude = Random.Range(1, 3.0f);
                pattern.waveLineFrequency = Random.Range(0.5f, 3.0f);
                pattern.waveLineOffset = Random.Range(0, 90);
                break;
            default:
                pattern.spawnPatternShape = SpawnShape.POLYGON;
                pattern.shapeRadius = Random.Range(3, 10.0f);
                pattern.shapeAngle = Random.Range(0, 180.0f);
                pattern.shapePolygonNumberOfSides = Random.Range(3, 8);
                break;
        }
    }

    public WaveData GetCurrentWave()
    {
        WaveData result;
        if (IsCurrentRunEndless() || currentChapter == null)
        {
            if (currentWaveEndlessMode == null)
            {
                // Create random wave data
                currentWaveEndlessMode = GetRandomWave();
            }

            result = currentWaveEndlessMode;
        }
        else
        {
            result = currentChapter.chapterData.wavesList[currentWaveIndex];
        }
        return result;
    }

    public List<RunWeaponInfo> GetOwnedWeapons()
    {
        List<RunWeaponInfo> weapons = new List<RunWeaponInfo>();
        foreach (RunItemInfo runItem in ownedItems)
        {
            if (runItem is RunWeaponInfo)
            {
                weapons.Add(runItem as RunWeaponInfo);
            }
        }
        return weapons;
    }

    public List<RunStatItemInfo> GetOwnedStatItems()
    {
        List<RunStatItemInfo> statItems = new List<RunStatItemInfo>();
        foreach (RunItemInfo runItem in ownedItems)
        {
            if (runItem is RunStatItemInfo)
            {
                statItems.Add(runItem as RunStatItemInfo);
            }
        }
        return statItems;
    }

    public int GetLevelForItem(RunItemData itemData)
    {
        int level = 0;
        foreach (RunItemInfo itemInfo in ownedItems)
        {
            bool foundIt = false;
            if (itemInfo is RunStatItemInfo)
            {
                // Stat
                if ((itemInfo as RunStatItemInfo).itemData.Equals(itemData))
                {
                    foundIt = true;
                }
            }
            if (itemInfo is RunWeaponInfo)
            {
                // Weapon
                if ((itemInfo as RunWeaponInfo).weaponItemData.Equals(itemData))
                {
                    foundIt = true;
                }
            }

            if (foundIt)
            {
                level = itemInfo.level;
                break;
            }
        }
        return level;
    }

    public bool IsChapterTimeOver()
    {
        return chapterRemainingTime <= 0;
    }

    #endregion

    private void SetupModifiers(GameMode gameModes)
    {
        // Difficulty.
        #region
        float hardModifier = RunModifierManager.instance.hardModifier;
        float harderModifier = RunModifierManager.instance.harderModifier;
        float hardestModifier = RunModifierManager.instance.hardestModifier;
        float hardesterModifier = RunModifierManager.instance.hardesterModifier;

        gameModeBugHPMultiplier = 1;
        gameModeBugSpeedMultiplier = 1;
        gameModeBugDamageMultiplier = 1;
        gameModeFroinsMultiplier = 1;

        if ((gameModes & GameMode.HARD) == GameMode.HARD)
        {
            // Hard mode activated
            gameModeBugHPMultiplier += hardModifier;
            gameModeBugSpeedMultiplier += hardModifier;
            gameModeBugDamageMultiplier += hardModifier;
            gameModeFroinsMultiplier += hardModifier;
        }
        if ((gameModes & GameMode.HARDER) == GameMode.HARDER)
        {
            // Harder mode activated
            gameModeBugHPMultiplier += harderModifier;
            gameModeBugSpeedMultiplier += harderModifier;
            gameModeBugDamageMultiplier += harderModifier;
            gameModeFroinsMultiplier += harderModifier;
        }
        if ((gameModes & GameMode.HARDEST) == GameMode.HARDEST)
        {
            // Hardest mode activated
            gameModeBugHPMultiplier += hardestModifier;
            gameModeBugSpeedMultiplier += hardestModifier;
            gameModeBugDamageMultiplier += hardestModifier;
            gameModeFroinsMultiplier += hardestModifier;
        }
        if ((gameModes & GameMode.HARDESTER) == GameMode.HARDESTER)
        {
            // Hardesest mode activated
            gameModeBugHPMultiplier += hardesterModifier;
            gameModeBugSpeedMultiplier += hardesterModifier;
            gameModeBugDamageMultiplier += hardesterModifier;
            gameModeFroinsMultiplier += hardesterModifier;
        }
        #endregion

        // Power-ups.
        #region
        RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Clear();

        if ((gameModes & GameMode.POWER_UP_FREEZE) == GameMode.POWER_UP_FREEZE)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupFreeze);
        }

        if ((gameModes & GameMode.POWER_UP_POISON) == GameMode.POWER_UP_POISON)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupPoison);
        }

        if ((gameModes & GameMode.POWER_UP_CURSE) == GameMode.POWER_UP_CURSE)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupCurse);
        }

        if ((gameModes & GameMode.POWER_UP_SUPERFROG) == GameMode.POWER_UP_SUPERFROG)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupSuperfrog);
        }

        if ((gameModes & GameMode.POWER_UP_PARTY) == GameMode.POWER_UP_PARTY)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupParty);
        }

        if ((gameModes & GameMode.POWER_UP_GOOP) == GameMode.POWER_UP_GOOP)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupGoop);
        }

        if ((gameModes & GameMode.POWER_UP_UP) == GameMode.POWER_UP_UP)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupUp);
        }

        if ((gameModes & GameMode.POWER_UP_DOWN) == GameMode.POWER_UP_DOWN)
        {
            RunModifierManager.instance.powerUpsModiferSpawnFrequencies.Add(RunModifierManager.instance.powerupDown);
        }
        #endregion

        // Time.
        #region

        runIsEndless = false;

        if ((gameModes & GameMode.TIME_HALF) == GameMode.TIME_HALF)
        {
            runTimeModifer = 0.5f;
        }

        if ((gameModes & GameMode.TIME_DOUBLE) == GameMode.TIME_DOUBLE)
        {
            runTimeModifer = 2;
        }

        if ((gameModes & GameMode.TIME_ENDLESS) == GameMode.TIME_ENDLESS)
        {
            runIsEndless = true;
        }
        #endregion

        // Bug tier.
        #region
        RunModifierManager.instance.bugTierModifier = 0;

        if ((gameModes & GameMode.BUGS_UP) == GameMode.BUGS_UP)
        {
            RunModifierManager.instance.bugTierModifier = 1;
        }

        if ((gameModes & GameMode.BUGS_DOWN) == GameMode.BUGS_DOWN)
        {
            RunModifierManager.instance.bugTierModifier = -1;
        }

        if ((gameModes & GameMode.BUGS_MAX) == GameMode.BUGS_MAX)
        {
            RunModifierManager.instance.bugTierModifier = 5;
        }

        if ((gameModes & GameMode.BUGS_MIN) == GameMode.BUGS_MIN)
        {
            RunModifierManager.instance.bugTierModifier = -5;
        }

        #endregion

        // Ignore eternals.
        #region

        RunModifierManager.instance.ignoreEternals = false;

        if ((gameModes & GameMode.IGNORE_ETERNALS) == GameMode.IGNORE_ETERNALS)
        {
            RunModifierManager.instance.ignoreEternals = true;
        }

        #endregion
    }

    public void StartNewRun(PlayableCharacter character, GameMode gameModes, Chapter startingChapter = null)
    {
        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log("Run Manager - Start a new Run with character: " + character.characterID);
        }

        endlessModeBountyCount = 0;

        // Remove banished items
        banishedItemsList.Clear();

        // Stop playing any looped sound
        SoundManager.instance.StopAllLoops();

        // Setup the player controller using the player data that we have
        currentPlayedCharacter = character;
        player.InitializeCharacter(character);

        // Setup game mode multipliers
        this.playedGameModes = gameModes;
        runTimeModifer = 1;
        RunModifierManager.instance.ResetModifierValues();
        SetupModifiers(gameModes);

        // Add hat.
        RunModifierManager.instance.AddCurrentlySelectedHat();

        InitializeNewRun();

        // Pick all the items this character starts with
        foreach (RunItemData itemData in character.characterData.startingItems)
        {
            PickRunItem(itemData);
        }

        // Reset Chapters Weights
        ChapterManager.instance.ResetChaptersWeights();
        ChapterManager.instance.isFirstChapter = true;

        if (runIsEndless)
        {
            // Immediately start the run without a chapter
            ChapterManager.instance.StartEndless();
        }
        else if (startingChapter == null)
        {
            // Show a selection of Chapters to pick from for the first chapter of the Run
            ChapterManager.instance.ShowChapterSelection(0);
        }
        else
        {
            // Start the first chapter immediately if it was already set
            ChapterManager.instance.StartChapter(startingChapter);
        }
    }

    private void UpdateInGameCurrencyText(long currencyValue, bool highlight)
    {
        currencyText.text = Tools.FormatCurrency(currencyValue, "");
        if (highlight)
        {
            currencyText.color = highlightedTextColor;
            if (setCurrencyTextMeshColorCoroutine != null)
            {
                StopCoroutine(setCurrencyTextMeshColorCoroutine);
            }
            setCurrencyTextMeshColorCoroutine = StartCoroutine(SetTextMeshColor(currencyText, defaultTextColor, 1.0f));
        }
    }

    private IEnumerator SetTextMeshColor(TextMeshProUGUI textMesh, Color color, float delay)
    {
        yield return new WaitForSeconds(delay);
        textMesh.color = color;
    }

    public void IncreaseCollectedCurrency(long currencyValue)
    {
        currentCollectedCurrency += currencyValue;
        UpdateInGameCurrencyText(currentCollectedCurrency, true);
    }

    public void InitializeNewRun()
    {
        currentCollectedCurrency = 0;
        UpdateInGameCurrencyText(currentCollectedCurrency, false);

        levelUpChoiceIsVisible = false;

        // Remove all friends and hats
        FriendsManager.instance.ClearAllFriends();
        // player.ClearHats(); moved to after the score is displayed. Because of the option to choose a hat in the modifiers.

        // Level and XP
        level = 1;
        xp = 0;
        nextLevelXp = xpNeededForEachLevelCurve.Evaluate(level);

        // In-game UI
        UpdateLevelText(level);
        UpdateXPSlider(xp, nextLevelXp);

        // Reset Items
        ClearAllItems();

        // Reset item slots.
        InitializeInRunItemSlots();

        // Reset kill counts
        for (int i = 0; i < playedChaptersKillCounts.Length; i++)
        {
            playedChaptersKillCounts[i] = 0;
        }

        // Reset bounties eaten count.
        for (int i = 0; i < playedChaptersBountyEatCounts.Length; i++)
        {
            playedChaptersBountyEatCounts[i] = 0;
        }

        // Reroll, Banish, Skip
        rerollsAvailable = false;
        if (player.rerolls > 0)
        {
            rerollsAvailable = true;
        }
        banishesAvailable = false;
        if (player.banishs > 0)
        {
            banishesAvailable = true;
        }
        skipsAvailable = false;
        if (player.skips > 0)
        {
            skipsAvailable = true;
        }

        // Reset chapters
        completedChaptersList.Clear();
        playedChaptersKillCounts = new int[6];
        playedChaptersBountyEatCounts = new int[6];
        currentChapter = null;

        // Teleport player to starting position
        player.ResetPosition();

        runPlayTime = 0;
        runTotalTime = 0;
    }

    private void ClearAllItems()
    {
        List<RunWeaponInfo> ownedWeapons = GetOwnedWeapons();
        foreach (RunWeaponInfo weapon in ownedWeapons)
        {
            foreach (GameObject weaponGo in weapon.activeWeaponsList)
            {
                Destroy(weaponGo, 0.1f);
            }
            weapon.activeWeaponsList.Clear();
        }
        ownedWeapons.Clear();
        ownedItems.Clear();
    }

    public void UpdateMap()
    {
        MapBehaviour.instance.GenerateNewTilesAroundPosition(player.transform.position);
        if (IsCurrentRunEndless())
        {
            float distanceFromPlayerToStartDeletingTiles = 100;
            MapBehaviour.instance.RemoveTilesAroundPosition(player.transform.position, distanceFromPlayerToStartDeletingTiles);
        }
    }

    public void IncreaseXP(float moreXP, bool preventXPIncrease = false)
    {
        xp += moreXP;

        // Update XP and Level BEFORE the level up happens
        UpdateXPSlider(xp, nextLevelXp);
        UpdateLevelText(level);

        if (xp >= nextLevelXp)
        {
            // Trigger Level Up Screen!
            LevelUP();

            xp -= nextLevelXp;

            if (!preventXPIncrease)
            {
                /*float levelOn100Ratio = Mathf.Clamp(level / 100.0f, 0, 1);
                float nextLevelFactor = xpNeededForNextLevelMinFactor + (xpNeededForNextLevelMaxFactor - xpNeededForNextLevelMinFactor) * xpNeededForEachLevelCurve.Evaluate(levelOn100Ratio);
                nextLevelXp *= nextLevelFactor;*/

                nextLevelXp = xpNeededForEachLevelCurve.Evaluate(level);
            }
        }
    }

    private void SetTimer(float remainingTime)
    {
        System.TimeSpan time = new System.TimeSpan(0, 0, Mathf.RoundToInt(remainingTime));
        if (remainingTime > 0)
        {
            timerText.color = timerTextColorDuringChapter;
        }
        else
        {
            timerText.color = timerTextColorAfterEndOfChapter;
            time = new System.TimeSpan(0, 0, Mathf.RoundToInt(delayAfterEndOfChapter + remainingTime)); // remainingTime is negative
        }
        timerText.text = timerPrefix + (time >= new System.TimeSpan(1 , 0, 0) ? time.ToString("h\\:mm\\:ss") : time.ToString("m\\:ss"));
    }

    private void SetEatenCount(int eatenBugs)
    {
        killCountText.text = killCountPrefix + eatenBugs.ToString();
    }

    public void SetExtraLives(int reviveCount, bool highlight)
    {
        extraLivesCountText.text = extraLivesPrefix + reviveCount.ToString();
        if (highlight)
        {
            extraLivesCountText.color = highlightedTextColor;
            if (setExtraLivesTextMeshColorCoroutine != null)
            {
                StopCoroutine(setExtraLivesTextMeshColorCoroutine);
            }
            setExtraLivesTextMeshColorCoroutine = StartCoroutine(SetTextMeshColor(extraLivesCountText, defaultTextColor, 1.0f));
        }
    }

    public void SetNextChapterConditionCount(NextChapterConditionCount nextChapterConditionCount)
    {
        Sprite sprite = DataManager.instance.GetNextChapterConditionCountTypeSpriteFromType(nextChapterConditionCount.countType);
        Vector2 noteSize = new Vector2(0, conditionCountIcon.transform.parent.GetComponent<RectTransform>().sizeDelta.y);
        Vector2 textContainerSize = new Vector2(0, 12);

        string countText = "";
        switch (nextChapterConditionCount.countType)
        {
            case NextChapterConditionCountType.EatBounties:
                countText = "0/" + nextChapterConditionCount.goal.ToString();
                noteSize.x = 57;
                textContainerSize.x = 35;
                break;
            case NextChapterConditionCountType.HaveFriends:
                countText = FriendsManager.instance.permanentFriendsList.Count().ToString() + "/" + nextChapterConditionCount.goal.ToString();
                noteSize.x = 57;
                textContainerSize.x = 35;
                break;
            case NextChapterConditionCountType.DistanceFromSpawn:
                if (nextChapterConditionCount.maxDistance) sprite = DataManager.instance.GetNextChapterConditionCountTypeSpriteFromType(nextChapterConditionCount.countType, true);
                noteSize.x = 110;
                textContainerSize.x = 78;
                break;
            case NextChapterConditionCountType.DistanceFromSpawnInDirection:
                noteSize.x = 65;
                textContainerSize.x = 35;
                break;
            default:
                break;
        }

        conditionCountIcon.sprite = sprite;
        conditionCountIcon.SetNativeSize();

        conditionCountText.rectTransform.sizeDelta = textContainerSize;
        conditionCountText.transform.parent.GetComponent<RectTransform>().sizeDelta = noteSize;

        conditionCountText.SetText(countText);
    }

    /// <summary>
    /// Update the counter for current chapter condition.
    /// </summary>
    public void UpdateNextChapterConditionCount()
    {
        // TODO where to trigger this? Both when adding firends and eating bounties? Is there a better way?
        // Remi comment: now that it can also show distance, this counter needs to be updated often (every second or every frame)
        NextChapterConditionCountType type = currentChapter.chapterData.nextChapterConditionCount.countType;
        float distanceFromSpawn = Mathf.Clamp(player.transform.position.magnitude / 10, 0, currentChapter.chapterData.nextChapterConditionCount.goal);
        string countText = "";

        switch (type)
        {
            case NextChapterConditionCountType.EatBounties:
                countText = playedChaptersBountyEatCounts[GetChapterCount() - 1].ToString() + "/" + currentChapter.chapterData.nextChapterConditionCount.goal.ToString();
                break;
            case NextChapterConditionCountType.HaveFriends:
                countText = FriendsManager.instance.permanentFriendsList.Count().ToString() + "/" + currentChapter.chapterData.nextChapterConditionCount.goal.ToString();
                break;
            case NextChapterConditionCountType.DistanceFromSpawn:
                countText = $"{distanceFromSpawn.ToString("0")}/{currentChapter.chapterData.nextChapterConditionCount.goal} hops";
                break;
            case NextChapterConditionCountType.DistanceFromSpawnInDirection:
                if (distanceFromSpawn >= currentChapter.chapterData.nextChapterConditionCount.goal)
                {
                    // display direction
                    float dotRight = Vector2.Dot(player.transform.position, Vector2.right);
                    float dotUp = Vector2.Dot(player.transform.position, Vector2.up);
                    countText = Mathf.Abs(dotRight) > Mathf.Abs(dotUp) ? (dotRight > 0 ? "EAST" : "WEST") : (dotUp > 0 ? "NORTH" : "SOUTH");
                }
                else
                {
                    countText = "-       ";
                }
                break;
        }

        conditionCountText.SetText(countText);
    }

    public void IncreaseKillCount(int kills)
    {
        int chapterCount = GetChapterCount();
        playedChaptersKillCounts[chapterCount - 1] += kills;
        SetEatenCount(GetTotalKillCount());

        // Update all stats that scale with score
        player.UpdateScalingWithScoreStats();
    }

    public int GetCurrentChapterKillCount()
    {
        int killCount = 0;
        int chapterCount = GetChapterCount();
        if (playedChaptersKillCounts != null && chapterCount <= playedChaptersKillCounts.Count())
        {
            killCount = playedChaptersKillCounts[chapterCount - 1];
        }
        return killCount;
    }

    public int GetTotalKillCount()
    {
        int currentScore = 0;
        foreach (int killCount in playedChaptersKillCounts)
        {
            currentScore += killCount;
        }
        return currentScore;
    }

    public void IncreaseBountyEatCount(int amount)
    {
        int chapterCount = GetChapterCount();
        playedChaptersBountyEatCounts[chapterCount - 1] += amount;
    }

    public int GetCurrentChapterBountyEatCount()
    {
        int bountiesEaten = 0;
        int chapterCount = GetChapterCount();
        if (playedChaptersBountyEatCounts != null && chapterCount <= playedChaptersBountyEatCounts.Count())
        {
            bountiesEaten = playedChaptersBountyEatCounts[chapterCount - 1];
        }
        return bountiesEaten;
    }

    public int GetPreviousChapterBountyEatCount()
    {
        int bountiesEaten = 0;
        int previousChapterCount = GetChapterCount() - 1;
        if (playedChaptersBountyEatCounts != null && previousChapterCount <= playedChaptersBountyEatCounts.Count())
        {
            bountiesEaten = playedChaptersBountyEatCounts[previousChapterCount - 1];
        }
        return bountiesEaten;
    }

    public int GetTotalBountyEatCount()
    {
        int totalBountiesEaten = 0;
        foreach (int bountyEatCount in playedChaptersBountyEatCounts)
        {
            totalBountiesEaten += bountyEatCount;
        }
        return totalBountiesEaten;
    }

    public void Respawn()
    {
        GameManager.instance.SetTimeScale(1);

        player.Respawn();
        GameManager.instance.isGameRunning = true;
        player.revivals--;

        UIManager.instance.ShowGameUI();
        SetExtraLives(player.revivals, true);
    }

    public void EatEnemy(float experiencePoints)
    {
        // Increase kill count by 1 and display it
        IncreaseKillCount(1);

        float actualExperiencePoints = experiencePoints * (1 + player.GetExperienceBoost());

        // Increase experience depending on which chapter is played
        actualExperiencePoints *= GetChapterCount();

        IncreaseXP(actualExperiencePoints);

        // Also collect some currency when eating a bug
        float currencyBoost = player.GetCurrencyBoost();
        Vector2 currencyProbabilityMinMax = new Vector2(currencyBoost, (1 + currencyBoost));
        float currencyProba = Random.Range(currencyProbabilityMinMax.x, currencyProbabilityMinMax.y);
        float currencyAmount = Mathf.Floor(currencyProba) + ((Random.Range(Mathf.Floor(currencyProba), Mathf.Ceil(currencyProba)) < currencyProba) ? 1 : 0);
        long currencyAmountLong = (long)Mathf.RoundToInt(currencyAmount);
        if (currencyAmountLong > 0)
        {
            IncreaseCollectedCurrency(currencyAmountLong);
        }
    }

    private void ComputeScore()
    {
        // Stop time & music
        GameManager.instance.SetTimeScale(0);
        MusicManager.instance.StopMusic();
        MusicManager.instance.PlayTitleMusic();
        SoundManager.instance.StopPondAmbience();
        SoundManager.instance.PauseInGameLoopedSFX();

        // Check if this is a win
        if (IsCurrentRunWon())
        {
            // Game is won!
            GameManager.instance.RegisterWin();
            CharacterManager.instance.WonTheGameWithCharacter(currentPlayedCharacter);
        }

        // Compute actual score
        int currentScore = 0;
        foreach (int killCount in playedChaptersKillCounts)
        {
            currentScore += killCount;
        }
        GameManager.instance.RegisterScore(currentScore);

        // Collect currency for good
        GameManager.instance.ChangeAvailableCurrency(currentCollectedCurrency);
        int currencyCollectedInThisRun = Mathf.RoundToInt(currentCollectedCurrency);
        currentCollectedCurrency = 0;

        // Maybe unlock some achievements if conditions are met
        List<Achievement> unlockedAchievements = AchievementManager.instance.GetUnlockedAchievementsForCurrentRun(true, false);

        // Add the current chapter to the list (even if current chapter was not completed)
        List<Chapter> chaptersPlayed = new List<Chapter>(completedChaptersList);
        if (!IsCurrentRunEndless())
        {
            if (currentChapter != null && (chaptersPlayed.Count == 0 || (chaptersPlayed.Count > 0 && !chaptersPlayed[chaptersPlayed.Count - 1].Equals(currentChapter))))
            {
                chaptersPlayed.Add(currentChapter);
            }
        }

        // Game must be saved
        SaveDataManager.instance.isSaveDataDirty = true;

        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log($"Run - Play time is {runPlayTime.ToString("0.00")} seconds. Total time (pause included) is {runTotalTime.ToString("0.00")} seconds");
            Debug.Log("Run - Show scores. " + chapterRemainingTime.ToString("0.00") + " seconds left on the timer");
        }

        int playedTimeThisChapter = 0;
        if (IsCurrentRunEndless())
        {
            playedTimeThisChapter = Mathf.RoundToInt(runPlayTime);
        }
        else
        {
            playedTimeThisChapter = Mathf.RoundToInt(currentChapter.chapterData.chapterLengthInSeconds * runTimeModifer - Mathf.Clamp(chapterRemainingTime, 0, currentChapter.chapterData.chapterLengthInSeconds * runTimeModifer));
        }

        // Display the score screen
        ScoreManager.instance.ShowScores(chaptersPlayed, playedChaptersKillCounts, currentPlayedCharacter, ownedItems, unlockedAchievements, playedTimeThisChapter, currencyCollectedInThisRun, runTimeModifer, isEndlessMode: IsCurrentRunEndless());
    }

    public void EndChapter()
    {
        GameManager.instance.isGameRunning = false;

        // Add current played chapter to the list
        completedChaptersList.Add(currentChapter);

        // Tell ChapterManager to register that the current character completed that chapter
        ChapterManager.instance.CompleteChapter(currentChapter, currentPlayedCharacter);

        // Audio
        player.StopTakeDamageEffect();
        SoundManager.instance.StopAllLoops();

        // Remove damage texts on screen
        EnemiesManager.instance.ClearAllDamageTexts();

        // Stop time
        GameManager.instance.SetTimeScale(0);

        // Reset all tongues
        foreach (RunWeaponInfo weaponInfo in GetOwnedWeapons())
        {
            foreach (GameObject activeWeapon in weaponInfo.activeWeaponsList)
            {
                activeWeapon.GetComponent<WeaponBehaviour>().ResetTongue();
            }
        }

        // Remove all temporary friends and stop friends frenzy
        FriendsManager.instance.ClearAllFriends(onlyTemporary: true);
        StopConfettis();

        // Stop God Mode, Freeze/Poison/Curse & Level up/down all, Super goop
        player.ResetGodMode();
        player.StopAndResetAllExplosionEffects(); // global effects explosions
        EnemiesManager.instance.StopAndResetAllGlobalEffects();

        if (completedChaptersList.Count >= maxChaptersInARun)
        {
            // This was the final chapter
            // Game must end now and display Score
            ComputeScore();
        }
        else
        {
            // This was a chapter before 5th, so we offer a choice for the next chapter
            ChapterManager.instance.ShowChapterSelection(GetChapterCount());
        }
    }

    public void StartEndless()
    {
        runIsEndless = true;

        // Timer starts at zero and increases
        chapterRemainingTime = 0;

        // Remove enemies on screen
        EnemiesManager.instance.ClearAllEnemies();

        // Remove damage texts
        EnemiesManager.instance.ClearAllDamageTexts();

        // Remove collectibles on screen
        CollectiblesManager.instance.ClearAllCollectibles();

        currentChapter = null;

        // Save current selection to Game Manager, for future quick start and stuff
        GameManager.instance.SaveLastPlayedCharacterGameModeStartingChapterAndHat(currentPlayedCharacter.characterID, playedGameModes.ToString(), "Endless", RunModifierManager.instance.selectedHatName);

        StartCoroutine(StartChapterAsync());
    }

    public void StartChapter(Chapter chapter)
    {
        // Set timer
        chapterRemainingTime = chapter.chapterData.chapterLengthInSeconds * runTimeModifer;

        // Remove enemies on screen
        EnemiesManager.instance.ClearAllEnemies();

        // Remove damage texts
        EnemiesManager.instance.ClearAllDamageTexts();

        // Remove collectibles on screen
        CollectiblesManager.instance.ClearAllCollectibles();

        // Register a new attempt if this is the first chapter of that run
        if (GetChapterCount() == 1)
        {
            GameManager.instance.RegisterANewAttempt();

            // Save current selection to Game Manager, for future quick start and stuff

            // EXCEPT IN THE CASE OF TOAD'S CHALLENGE
            if (chapter.chapterID.Equals("[CH_ENDING_TOAD]"))
            {
                GameManager.instance.ClearLastPlayedCharacterGameModeStartingChapterAndHat();
            }
            else
            {
                GameManager.instance.SaveLastPlayedCharacterGameModeStartingChapterAndHat(currentPlayedCharacter.characterID, playedGameModes.ToString(), chapter.chapterID, RunModifierManager.instance.selectedHatName);
            }
        }

        currentChapter = chapter;

        StartCoroutine(StartChapterAsync());
    }

    public int GetChapterCount()
    {
        return completedChaptersList.Count + 1;
    }

    private void ClearCompassArrows()
    {
        foreach (Transform compassChild in compassParent)
        {
            Destroy(compassChild.gameObject, 0.01f);
        }
        compassArrowsList.Clear();
    }

    public CompassArrowBehaviour GetCompassArrowForCollectible(FixedCollectible collectible)
    {
        return compassArrowsList.FirstOrDefault(x => x.collectibleTileCoordinates.Equals(collectible.tileCoordinates));
    }

    public void RemoveCompassArrowForCollectible(FixedCollectible collectible)
    {
        CompassArrowBehaviour arrow = GetCompassArrowForCollectible(collectible);
        if (arrow != null)
        {
            compassArrowsList.Remove(arrow);
            Destroy(arrow.gameObject);
        }
    }

    private IEnumerator StartChapterAsync()
    {
        int chapterCount = GetChapterCount();

        // Show chapter start screen
        ChapterManager.instance.ShowChapterStartScreen(chapterCount, currentChapter);

        // Clear all collectible
        CollectiblesManager.instance.ClearAllCollectibles();

        // Teleport player to starting position
        player.ResetPosition();

        // Set health to what it's supposed to be
        player.healthBar.SetMaxHealth(player.GetMaxHealth());
        player.healthBar.SetHealthRecovery(player.GetHealthRecovery());
        player.healthBar.ResetHealth();

        // Stop God Mode, Freeze/Poison/Curse & Level up/down all, Super goop
        player.ResetGodMode();
        player.StopAndResetAllExplosionEffects(); // global effects explosions
        EnemiesManager.instance.StopAndResetAllGlobalEffects();

        // Clear old map
        MapBehaviour.instance.ClearMap();

        // Prepare compass arrows
        ClearCompassArrows();
        if (currentChapter != null)
        {
            List<FixedCollectible> fixedCollectiblesList = currentChapter.chapterData.specialCollectiblesOnTheMap;
            foreach (FixedCollectible collectible in fixedCollectiblesList)
            {
                if (ChapterManager.instance.IsFixedCollectibleShownByCompassInChapter(currentChapter, collectible, out bool collectibleHasBeenFoundOnce))
                {
                    GameObject arrow = Instantiate(compassArrowPrefab, compassParent);
                    arrow.GetComponent<CompassArrowBehaviour>().SetCollectibleTileCoordinates(collectible.tileCoordinates);
                    arrow.GetComponent<CompassArrowBehaviour>().SetCollectibleHasBeenFound(collectibleHasBeenFoundOnce);
                    arrow.GetComponent<CompassArrowBehaviour>().knownItemSprite.sprite = DataManager.instance.GetSpriteForCollectible(collectible);
                    if (collectible.collectibleType == FixedCollectibleType.HAT)
                    {
                        arrow.GetComponent<CompassArrowBehaviour>().knownItemSprite.transform.rotation = new Quaternion(0, 0, 180, 0);
                    }
                    arrow.GetComponent<CompassArrowBehaviour>().knownItemSprite.SetNativeSize();

                    compassArrowsList.Add(arrow.GetComponent<CompassArrowBehaviour>());
                }
            }
        }

        // Create starting tiles
        UpdateMap();

        // Reinitialize all weapons
        foreach (Transform tongue in player.weaponsParent)
        {
            if (tongue.GetComponent<WeaponBehaviour>() != null)
            {
                tongue.GetComponent<WeaponBehaviour>().ResetTongue();
            }
        }

        // Remove all enemies on screen
        EnemiesManager.instance.ClearAllEnemies();

        // Set current wave
        currentWaveIndex = 0;
        currentWaveEndlessMode = null;
        WaveData currentWave = GetCurrentWave();
        waveRemainingTime = currentWave.duration * runTimeModifer;
        EnemiesManager.instance.InitializeWave(GetCurrentWave());

        // If character is ghost in that chapter, force it to ghost sprite
        if (currentChapter != null)
            player.ForceGhost(currentChapter.chapterData.characterStyleChange == CharacterStyle.GHOST);

        yield return new WaitForSecondsRealtime(2.9f);

        GameManager.instance.SetTimeScale(1);

        // Show current total kill count
        SetEatenCount(GetTotalKillCount());

        // Play level music and ambience
        MusicManager.instance.PlayRunMusic();
        SoundManager.instance.StartPondAmbience();

        // Fade out chapter start screen
        float fadeOutDelay = 0.4f;
        ChapterManager.instance.FadeOutChapterStartScreen(fadeOutDelay);

        // Wait
        yield return new WaitForSecondsRealtime(0.1f);

        // Set up condition count UI.
        if (currentChapter != null)
        {
            SetNextChapterConditionCount(currentChapter.chapterData.nextChapterConditionCount);
            UIManager.instance.ShowCountUI(currentChapter.chapterData.nextChapterConditionCount.countType != NextChapterConditionCountType.None);
        }

        // Show Game UI
        UIManager.instance.ShowGameUI();

        // Start game!
        if (runIsEndless || currentChapter == null)
        {
            chapterRemainingTime = 0;
        }
        else
        {
            chapterRemainingTime = currentChapter.chapterData.chapterLengthInSeconds * runTimeModifer;
        }
        GameManager.instance.hasGameStarted = true;
        GameManager.instance.isGameRunning = true;
        ChapterManager.instance.chapterChoiceIsVisible = false;
    }

    public void EndRun()
    {
        GameManager.instance.isGameRunning = false;

        // Show score screen
        ComputeScore();
    }

    public void UpdateTime(float deltaTime)
    {
        if (IsCurrentRunEndless())
        {
            chapterRemainingTime += Time.deltaTime;
        }
        else
        {
            chapterRemainingTime -= Time.deltaTime;
        }

        if (!IsCurrentRunEndless() && Mathf.RoundToInt(chapterRemainingTime + Time.deltaTime) > 0 && Mathf.RoundToInt(chapterRemainingTime) <= 0)
        {
            SoundManager.instance.PlayChapterEndSound();

            MusicManager.instance.chapterIsEnding = true;
            RuntimeManager.StudioSystem.getParameterByName("Tension Level", out var tensionLevelOut);
            if (tensionLevelOut != 1)
            {
                RuntimeManager.StudioSystem.setParameterByName("Tension Level", tensionLevelOut - 1);
            }
        }

        SetTimer(chapterRemainingTime);

        if (chapterRemainingTime < -(delayAfterEndOfChapter / 2))
        {
            RuntimeManager.StudioSystem.setParameterByName("Tension Level", 1);
        }

        if (chapterRemainingTime < -delayAfterEndOfChapter)
        {
            chapterRemainingTime = 0; // float.MaxValue;

            MusicManager.instance.chapterIsEnding = false;
            EndChapter();
        }
    }

    private void SpawnWeapon(RunWeaponInfo weaponItem)
    {
        RunWeaponItemData weaponItemData = weaponItem.weaponItemData;
        RunWeaponData weaponData = weaponItemData.weaponData;
        GameObject weaponPrefab = weaponData.weaponPrefab;

        // Instantiate weapon from prefab
        Transform weaponParent = player.weaponsParent;
        if (weaponData.weaponType == TongueType.EDGE)
        {
            weaponParent = player.edgeTongueParent;
        }
        if (weaponData.weaponType == TongueType.TONGUEZILLA)
        {
            weaponParent = player.tonguezillaParent;
        }
        GameObject weaponGo = Instantiate(weaponPrefab, player.weaponStartPoint.position, Quaternion.identity, weaponParent);
        weaponGo.name = $"{weaponData.weaponName}_{weaponItem.activeWeaponsList.Count + 1}";

        if (weaponItem.activeWeaponsList.Count > 0)
        {
            // weapon is not the first, we should copy the values from the previous ones
            weaponGo.GetComponent<WeaponBehaviour>().CopyWeaponStats(weaponItem.activeWeaponsList);
        }
        else
        {
            // weapon is the first, we should initialize it from the data we have
            weaponGo.GetComponent<WeaponBehaviour>().Initialize(weaponData, weaponItem.activeWeaponsList);
        }
        // Add the new weapon to the list of active weapons for this RunItem
        weaponItem.activeWeaponsList.Add(weaponGo);
    }

    public void RemoveRunItem(RunItemData removedItemData)
    {
        string log = "Run - Remove a Run item: " + removedItemData.itemName;

        // Get Item Type (weapon, stat boost, or consumable)
        RunItemType pickedItemType = removedItemData.GetItemType();
        switch (pickedItemType)
        {
            case RunItemType.CONSUMABLE:
                break;
            case RunItemType.STAT_BONUS: // Remove this item from the list
                log += " > item is a stat bonus";

                RunStatItemInfo removedStatItemInfo = null;
                // Find the item in the owned items list
                foreach (RunItemInfo ownedItem in ownedItems)
                {
                    RunItemData itemData = ownedItem.GetRunItemData();
                    if (itemData.Equals(removedItemData))
                    {
                        // We own such an item
                        removedStatItemInfo = ownedItem as RunStatItemInfo;
                        log += " (owned, level " + ownedItem.level + ")";

                        break;
                    }
                }

                // Resolve the item removed for the player
                player.RemoveStatItem(removedStatItemInfo);

                // Remove the RunItemInfo object from the list of owned items
                if (removedStatItemInfo != null)
                    ownedItems.Remove(removedStatItemInfo);
                
                break;
            case RunItemType.WEAPON:
                log += " > item is a tongue";

                // We need to despawn any tongue of that type and remove the item itself
                List<RunWeaponInfo> ownedWeapons = GetOwnedWeapons();
                RunWeaponInfo removedWeaponInfo = null;
                foreach (RunWeaponInfo ownedWeapon in ownedWeapons)
                {
                    if (ownedWeapon.weaponItemData.Equals(removedItemData))
                    {
                        // We own such an item and we want to remove it
                        removedWeaponInfo = ownedWeapon;

                        log += $" (owned, level {ownedWeapon.level})";

                        removedWeaponInfo.level = 0; // Set level to zero

                        // We need to destroy all similar active weapons
                        float destroyDelay = 0.03f;
                        foreach (GameObject weaponGo in removedWeaponInfo.activeWeaponsList)
                        {
                            GameObject.Destroy(weaponGo, destroyDelay);
                        }
                        removedWeaponInfo.activeWeaponsList.Clear();

                        if (ownedItems.Contains(removedWeaponInfo))
                            ownedItems.Remove(removedWeaponInfo);                        

                        break;
                    }
                }
                break;
        }

        // Remove run item from UI, free the slot
        FreeRunItemSlot(removedItemData);

        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log(log);
        }
    }

    public void PickRunItem(RunItemData pickedItemData)
    {
        string log = "Run - Pick a Run item: " + pickedItemData.itemName;

        // Get Item Type (weapon, stat boost, or consumable)
        RunItemType pickedItemType = pickedItemData.GetItemType();

        bool itemIsAFrusion = (pickedItemData.frusionRequirementList.Count > 0);
        if (itemIsAFrusion)
        {
            // Remove required items
            foreach (RunItemData requiredItemData in pickedItemData.frusionRequirementList)
            {
                RemoveRunItem(requiredItemData);
            }
        }

        bool itemIsNew = true;
        int level = 0;
        RunItemInfo pickedItemInfo = null;

        switch (pickedItemType)
        {
            case RunItemType.PERMANENT_UPGRADE:
                // Resolve this permanent upgrade once
                log += " > item is a permanent upgrade\n";
                player.ResolvePickedPermanentUpgrade(currentPlayedCharacter, pickedItemData as RunPermanentUpgradeItemData);
                break;
            case RunItemType.CONSUMABLE:
                // Resolve this consumable once
                log += " > item is a consumable\n";
                player.ResolvePickedConsumableItem(pickedItemData as RunConsumableItemData);
                break;
            case RunItemType.STAT_BONUS:
                // Add this item to the list or upgrade the corresponding item level
                log += " > item is a stat bonus";

                // Check if we already have this item
                foreach (RunItemInfo ownedItem in ownedItems)
                {
                    RunItemData itemData = ownedItem.GetRunItemData();
                    if (itemData.Equals(pickedItemData))
                    {
                        // We already own such an item
                        itemIsNew = false;
                        pickedItemInfo = ownedItem;
                        log += " (already owned, level " + ownedItem.level + ")";
                        ownedItem.level++;
                        break;
                    }
                }

                // If we didn't have that item, then create a new RunItemInfo object and store it for future use
                if (itemIsNew && pickedItemInfo == null)
                {
                    // Create item info and add it to owned items
                    RunStatItemInfo newStatItemInfo = new RunStatItemInfo();
                    newStatItemInfo.itemName = pickedItemData.itemName;
                    newStatItemInfo.level = 1;
                    newStatItemInfo.itemData = pickedItemData as RunStatItemData;

                    pickedItemInfo = newStatItemInfo;

                    // If all slots were already filled and the new item creates a new one, then we should increase the slot count
                    int ownedStatItemCount = ownedItems.Count(x => (x is RunStatItemInfo));
                    if (ownedStatItemCount == player.statItemSlotsCount)
                        player.statItemSlotsCount++;

                    ownedItems.Add(pickedItemInfo);

                    // Show the new item in the in run UI.
                    UpdateInRunItemSlots(newStatItemInfo.GetRunItemData());
                }

                // resolve the item picked (according to its current level)
                int levelIndex = pickedItemInfo.level - 1;
                levelIndex = Mathf.Clamp(levelIndex, 0, pickedItemInfo.GetRunItemData().GetMaxLevelCount() - 1);
                RunStatItemLevel levelUpgrades = (pickedItemData as RunStatItemData).statBoostLevels[levelIndex];
                log += " Improve stats: " + levelUpgrades.statUpgrades.ToString();
                player.ResolvePickedStatItemLevel(levelUpgrades);

                break;
            case RunItemType.WEAPON:
                // Add this weapon to the list or upgrade the corresponding weapon level
                // Eventually spawn new weapon(s) if needed
                log += " > item is a weapon";

                // Check if we already have this weapon, and if we do, upgrade all active weapons with the new stats
                List<RunWeaponInfo> ownedWeapons = GetOwnedWeapons();
                foreach (RunWeaponInfo ownedWeapon in ownedWeapons)
                {
                    if (ownedWeapon.weaponItemData.Equals(pickedItemData))
                    {
                        // We already own such an item
                        itemIsNew = false;
                        pickedItemInfo = ownedWeapon;

                        log += $" (already owned, level {ownedWeapon.level})"; // show previous level

                        ownedWeapon.level++; // Increase level

                        // We need to upgrade all similar weapons
                        level = Mathf.Clamp(ownedWeapon.level - 2, 0, ownedWeapon.weaponItemData.GetMaxLevelCount() - 1); // This is level boost index
                        foreach (GameObject weaponGo in ownedWeapon.activeWeaponsList)
                        {
                            if (level >= 0 && level < ownedWeapon.weaponItemData.GetMaxLevelCount())
                            {
                                weaponGo.GetComponent<WeaponBehaviour>().LevelUp(ownedWeapon.weaponItemData.weaponBoostLevels[level]);
                            }
                            else if (level >= ownedWeapon.weaponItemData.GetMaxLevelCount())
                            {
                                // Weapon is maxed out. This code should never be called!
                                weaponGo.GetComponent<WeaponBehaviour>().LevelUp(ownedWeapon.weaponItemData.weaponBoostLevels[level - 1]); // repeat last level upgrade
                            }
                        }

                        break;
                    }
                }

                // Will store how many weapons we need to spawn
                int spawnWeapons = 0;

                if (itemIsNew && pickedItemInfo == null)
                {
                    // If we didn't have that weapon, then create a new RunItemInfo object and store it for future use
                    // Create item info and add it to owned items
                    RunWeaponInfo newWeaponInfo = new RunWeaponInfo();
                    newWeaponInfo.itemName = pickedItemData.itemName;
                    newWeaponInfo.killCount = 0;
                    newWeaponInfo.level = 1;
                    newWeaponInfo.weaponItemData = pickedItemData as RunWeaponItemData;

                    pickedItemInfo = newWeaponInfo;

                    // If all slots were already filled and the new item creates a new one, then we should increase the slot count
                    int ownedWeaponsCount = ownedItems.Count(x => (x is RunWeaponInfo));
                    if (ownedWeaponsCount == player.weaponSlotsCount)
                        player.weaponSlotsCount++;

                    ownedItems.Add(pickedItemInfo);

                    // Also spawn as many weapons as required
                    int firstSpawnCount = 1;
                    TongueStatValue weaponCountStatValue = newWeaponInfo.weaponItemData.weaponData.weaponBaseStats.GetStatValue(TongueStat.COUNT);
                    if (weaponCountStatValue != null)
                    {
                        firstSpawnCount = Mathf.RoundToInt((float)weaponCountStatValue.value);
                    }
                    for (int w = 0; w < firstSpawnCount; w++)
                    {
                        log += " -> Spawn new weapon!";
                        SpawnWeapon(pickedItemInfo as RunWeaponInfo);
                    }

                    // Show the new item in the in run UI.
                    UpdateInRunItemSlots(newWeaponInfo.GetRunItemData());
                }
                else
                {
                    if (level >= 0 && level < pickedItemData.GetMaxLevelCount())
                    {
                        TongueStatValue weaponCountStatValue = (pickedItemData as RunWeaponItemData).weaponBoostLevels[level].weaponStatUpgrades.GetStatValue(TongueStat.COUNT);
                        spawnWeapons = (weaponCountStatValue == null) ? 0 : Mathf.RoundToInt((float)weaponCountStatValue.value);

                        // Spawn as many weapons as needed
                        for (int w = 0; w < spawnWeapons; w++)
                        {
                            log += " -> Spawn new weapon!";
                            SpawnWeapon(pickedItemInfo as RunWeaponInfo);
                        }
                    }
                }

                break;
        }

        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log(log);
        }
    }

    #region Level Up

    private void CloseLevelUp(bool levelWasSkipped)
    {
        HideLevelUpItemSelection();
        levelUpChoiceIsVisible = false;
        GameManager.instance.SetTimeScale(1);
        IncreaseXP(0, levelWasSkipped);
    }

    public void ChooseLevelUpChoice(int index)
    {
        RunItemData pickedItem = selectionOfPossibleRunItemsList[index];

        if (isUsingBanishForCurrentItemSelection)
        {
            // This item was chosen to be BANISHED
            BanishRunItem(pickedItem);
        }
        else
        {
            // This item was chosen to be PICKED
            PickRunItem(pickedItem);
        }

        CloseLevelUp(false);
    }

    public bool IsRunItemBanished(RunItemData runItemData)
    {
        return banishedItemsList.Contains(runItemData);
    }

    public void BanishRunItem(RunItemData pickedItemData)
    {
        banishedItemsList.Add(pickedItemData);
    }

    private void RandomLevelUpItemSelection()
    {
        string log = "Selection of items is:";

        // Pick possible items from a pool
        selectionOfPossibleRunItemsList = RunItemManager.instance.PickARandomSelectionOfRunItems(3, selectionOfPossibleRunItemsList);

        // Find next levels for each of these items
        List<int> itemLevels = new List<int>();
        foreach (RunItemData item in selectionOfPossibleRunItemsList)
        {
            int itemLevel = GetLevelForItem(item);
            itemLevels.Add(itemLevel);
            log += "\n-> " + item.itemName + " - next LVL: " + (itemLevel + 1).ToString();
        }

        // Show item selection
        ShowLevelUpItemSelection(selectionOfPossibleRunItemsList, itemLevels);

        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log(log);
        }
    }

    public void SkipLevelUpItemSelection()
    {
        if (player.skips > 0)
        {
            player.skips--;
            UpdateRerollBanishSkipPostIts();
            if (logsVerboseLevel == VerboseLevel.MAXIMAL)
            {
                Debug.Log("Use Skip on level up item selection");
            }
            CloseLevelUp(true);
        }
    }

    public void RerollLevelUpItemSelection()
    {
        if (player.rerolls > 0)
        {
            if (RunItemManager.instance.ItemRerollSimilarItemsCount(selectionOfPossibleRunItemsList) > 0)
            {
                // Show warning: some options will be the same, even after reroll
                UIManager.instance.ShowRerollWarningConfirmationPanel(true);
            }
            else
            {
                ConfirmRerollLevelUpItemSelection();
            }
        }
    }

    public void ConfirmRerollLevelUpItemSelection()
    {
        player.rerolls--;
        UpdateRerollBanishSkipPostIts();
        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log("Use reroll on level up item selection");
        }
        RandomLevelUpItemSelection();
    }

    public void BanishLevelUpItemSelection()
    {
        if (isUsingBanishForCurrentItemSelection)
        {
            // Banish was active, we toggle it back to OFF
            isUsingBanishForCurrentItemSelection = false;

            player.banishs++;

            // Update post its values
            UpdateRerollBanishSkipPostIts();

            foreach (UILevelUpChoicePanel levelUpChoicePanel in levelUpChoicesPanels)
            {
                levelUpChoicePanel.animator.SetBool("Banish", false);
            }

            // Default select first item
            UIManager.instance.SetSelectedButton(levelUpChoicesPanels[0].parentPanel);

            if (logsVerboseLevel == VerboseLevel.MAXIMAL)
            {
                Debug.Log("Cancel banish on level up item selection");
            }
        }
        else if (player.banishs > 0)
        {
            // Banish was inactive, we toggle it ON
            player.banishs--;

            // Update post its values
            UpdateRerollBanishSkipPostIts();

            // Disable all post-its
            SetRerollBanishSkipPostItsEnable(false);

            // Enable only Banish post-it (in case you want to cancel the banish)
            banishButton.interactable = true;
            banishPostit.GetComponent<CanvasGroup>().blocksRaycasts = true;

            isUsingBanishForCurrentItemSelection = true;
            foreach (UILevelUpChoicePanel levelUpChoicePanel in levelUpChoicesPanels)
            {
                levelUpChoicePanel.animator.SetBool("Banish", true);
            }

            // Default select first item
            UIManager.instance.SetSelectedButton(levelUpChoicesPanels[0].parentPanel);

            if (logsVerboseLevel == VerboseLevel.MAXIMAL)
            {
                Debug.Log("Use banish on level up item selection");
            }
        }
    }

    public void LevelUP()
    {
        lastLevelUpTime = Time.time;
        isUsingBanishForCurrentItemSelection = false;
        foreach (UILevelUpChoicePanel levelUpChoicePanel in levelUpChoicesPanels)
        {
            if (levelUpPanel.activeSelf)
            {
                levelUpChoicePanel.animator.SetBool("Banish", false);
            }
        }
        levelUpChoiceIsVisible = true;
        level++;
        GameManager.instance.SetTimeScale(0);
        levelUpParticleSystem.Play();
        SoundManager.instance.PlayLevelUpSound();

        if (logsVerboseLevel == VerboseLevel.MAXIMAL)
        {
            Debug.Log("Run - Level Up!");

            string weaponLog = "Summary of kill count per tongue:";
            foreach (RunWeaponInfo weaponInfo in GetOwnedWeapons())
            {
                weaponLog += "\n -> " + weaponInfo.weaponItemData.weaponData.weaponName + " ate " + weaponInfo.killCount + " bugs";
            }
            Debug.Log(weaponLog);
            Debug.Log("New level is " + level);
        }

        selectionOfPossibleRunItemsList.Clear();
        RandomLevelUpItemSelection();
    }

    private void UpdateRerollBanishSkipPostIts(bool rerollWouldGiveMoreOptions = true)
    {
        rerollPostit.SetActive(rerollsAvailable);
        rerollButton.interactable = (player.rerolls > 0) && rerollWouldGiveMoreOptions;
        rerollCount.SetText($"x{player.rerolls}");
        rerollPostit.GetComponent<CanvasGroup>().blocksRaycasts = (player.rerolls > 0) && rerollWouldGiveMoreOptions;

        banishPostit.SetActive(banishesAvailable);
        banishButton.interactable = (player.banishs > 0);
        banishCount.SetText($"x{player.banishs}");
        banishPostit.GetComponent<CanvasGroup>().blocksRaycasts = (player.banishs > 0);

        skipPostit.SetActive(skipsAvailable);
        skipButton.interactable = (player.skips > 0);
        skipCount.SetText($"x{player.skips}");
        skipPostit.GetComponent<CanvasGroup>().blocksRaycasts = (player.skips > 0);
    }

    private void SetRerollBanishSkipPostItsEnable(bool enabled)
    {
        rerollButton.interactable = enabled;
        rerollPostit.GetComponent<CanvasGroup>().blocksRaycasts = enabled;
        banishButton.interactable = enabled;
        banishPostit.GetComponent<CanvasGroup>().blocksRaycasts = enabled;
        skipButton.interactable = enabled;
        skipPostit.GetComponent<CanvasGroup>().blocksRaycasts = enabled;
    }

    public void ShowLevelUpItemSelection(List<RunItemData> possibleItems, List<int> itemLevels)
    {
        levelUpPanel.GetComponent<CanvasGroup>().interactable = true;
        EventSystem.current.SetSelectedGameObject(levelUpChoicesPanels[0].parentPanel);

        int similarItemsCountInCaseOfReroll = RunItemManager.instance.ItemRerollSimilarItemsCount(possibleItems);
        UpdateRerollBanishSkipPostIts((similarItemsCountInCaseOfReroll < 3));

        // Audio
        SoundManager.instance.PlaySlideBookSound();
        SoundManager.instance.PauseInGameLoopedSFX();
        // MusicManager.instance.PlayLevelUpMusic(true); for now there is no special music for picking a level up

        UIManager.instance.levelUpPanel.SetActive(true);
        UIManager.instance.levelUpPanelAnimator.SetBool("Visible", true);

        foreach (UILevelUpChoicePanel levelUpChoicePanel in levelUpChoicesPanels)
        {
            GameObject panel = levelUpChoicePanel.parentPanel;
            panel.SetActive(false);
        }

        int index = 0;
        foreach (RunItemData item in possibleItems)
        {
            RunItemType itemType = item.GetItemType();
            int level = itemLevels[index];
            int nextLevel = level + 1;

            levelUpChoicesPanels[index].parentPanel.SetActive(true);

            levelUpChoicesPanels[index].title.text = item.itemName;

            bool newItem = false;
            bool maxLevelItem = false;

            bool frusionItem = (item.frusionRequirementList.Count > 0);
            levelUpChoicesPanels[index].frusionParentPanel.SetActive(frusionItem);
            if (frusionItem)
            {
                levelUpChoicesPanels[index].frusionItemIcon1.gameObject.SetActive(item.frusionRequirementList.Count >= 1);
                if (item.frusionRequirementList.Count >= 1)
                {
                    levelUpChoicesPanels[index].frusionItemIcon1.sprite = item.frusionRequirementList[0].icon;
                }

                levelUpChoicesPanels[index].frusionItemIcon2.gameObject.SetActive(item.frusionRequirementList.Count >= 2);
                if (item.frusionRequirementList.Count >= 2)
                {
                    levelUpChoicesPanels[index].frusionItemIcon2.sprite = item.frusionRequirementList[1].icon;
                }

                levelUpChoicesPanels[index].frusionItemIcon3.gameObject.SetActive(item.frusionRequirementList.Count >= 3);
                if (item.frusionRequirementList.Count >= 3)
                {
                    levelUpChoicesPanels[index].frusionItemIcon3.sprite = item.frusionRequirementList[2].icon;
                }
            }

            UILevelUpChoicePanelStyle buttonStyle = levelUpChoicesPanelStyle_levelUpItem;

            levelUpChoicesPanels[index].newItemParentPanel.SetActive(false);
            levelUpChoicesPanels[index].newTongueParentPanel.SetActive(false);
            levelUpChoicesPanels[index].permanentParentPanel.SetActive(false);
            levelUpChoicesPanels[index].frusionAndNewItemParentPanel.SetActive(false);
            levelUpChoicesPanels[index].frusionAndNewTongueParentPanel.SetActive(false);
            levelUpChoicesPanels[index].frusionAndPermanentParentPanel.SetActive(false);
            switch (itemType)
            {
                case RunItemType.CONSUMABLE:
                    // item without levels
                    levelUpChoicesPanels[index].level.text = "";
                    levelUpChoicesPanels[index].description.text = (item as RunConsumableItemData).description;
                    buttonStyle = levelUpChoicesPanelStyle_consumable;
                    break;
                case RunItemType.WEAPON:
                    newItem = (level == 0);
                    maxLevelItem = (nextLevel >= item.GetMaxLevel());
                    if (frusionItem)
                    {
                        levelUpChoicesPanels[index].frusionAndNewTongueParentPanel.SetActive(newItem);
                    }
                    else
                    {
                        levelUpChoicesPanels[index].newTongueParentPanel.SetActive(newItem);
                    }
                    break;
                case RunItemType.STAT_BONUS:
                    newItem = (level == 0);
                    maxLevelItem = (nextLevel >= item.GetMaxLevelCount());
                    if (frusionItem)
                    {
                        levelUpChoicesPanels[index].frusionAndNewItemParentPanel.SetActive(newItem);
                    }
                    else
                    {
                        levelUpChoicesPanels[index].newItemParentPanel.SetActive(newItem);
                    }
                    break;
                case RunItemType.PERMANENT_UPGRADE:
                    // item without levels
                    levelUpChoicesPanels[index].level.text = "";
                    levelUpChoicesPanels[index].frusionAndPermanentParentPanel.SetActive(true);
                    buttonStyle = levelUpChoicesPanelStyle_permanent;
                    break;
            }


            levelUpChoicesPanels[index].maxLevelParentPanel.SetActive(maxLevelItem && !frusionItem);

            if (itemType != RunItemType.CONSUMABLE)
            {
                if (frusionItem)
                {
                    levelUpChoicesPanels[index].level.text = "";
                    if (itemType != RunItemType.PERMANENT_UPGRADE)
                        buttonStyle = levelUpChoicesPanelStyle_frusion;
                }
                else if (newItem)
                {
                    levelUpChoicesPanels[index].level.text = "";
                    buttonStyle = levelUpChoicesPanelStyle_newItem;
                }
                else if (maxLevelItem)
                {
                    //levelUpChoicesLevels[index].text = $"LVL {nextLevel} (MAX)";
                    //levelUpChoicesPanels[index].level.text = "LVL " + nextLevel.ToString();
                    levelUpChoicesPanels[index].level.text = "";
                    buttonStyle = levelUpChoicesPanelStyle_maxLevelItem;
                }
                else
                {
                    levelUpChoicesPanels[index].level.text = "LVL " + nextLevel.ToString();
                    buttonStyle = levelUpChoicesPanelStyle_levelUpItem;
                }

                // Set description
                string description = "Better?";
                if (newItem)
                {
                    if (itemType == RunItemType.WEAPON)
                    {
                        // New weapon
                        description = (item as RunWeaponItemData).weaponData.description;
                    }
                    else if (itemType == RunItemType.STAT_BONUS)
                    {
                        // New stat bonus item
                        description = (item as RunStatItemData).statBoostLevels[0].description;
                    }
                }
                else if (itemType == RunItemType.WEAPON && (level - 1) < item.GetMaxLevelCount())
                {
                    // Weapon that we already have
                    RunWeaponItemLevel weaponLevel = (item as RunWeaponItemData).weaponBoostLevels[level - 1];
                    if (string.IsNullOrEmpty(weaponLevel.description))
                    {
                        description = weaponLevel.weaponStatUpgrades.GetDescription();
                    }
                    else
                    {
                        description = weaponLevel.description;
                    }
                }
                else if (itemType == RunItemType.STAT_BONUS && level < item.GetMaxLevelCount())
                {
                    // Stat bonus item that we already have
                    description = (item as RunStatItemData).statBoostLevels[level].description;
                }
                else if (itemType == RunItemType.PERMANENT_UPGRADE)
                {
                    // A permanent upgrade
                    description = (item as RunPermanentUpgradeItemData).description;

                    if (description.Contains("[FROGNAME]"))
                    {
                        if (currentPlayedCharacter.characterData.characterID.Equals("MINIFROG"))
                        {
                            description = description.Replace("[FROGNAME]", currentPlayedCharacter.characterData.characterName + ", twice!");
                        }
                        else
                        {
                            description = description.Replace("[FROGNAME]", currentPlayedCharacter.characterData.characterName + " and " + CharacterManager.instance.GetCharacterData("MINIFROG").characterName);
                        }
                    }
                }

                levelUpChoicesPanels[index].description.text = description.Replace("\\n", "\n");
            }

            levelUpChoicesPanels[index].SetPanelStyle(buttonStyle);

            levelUpChoicesPanels[index].itemIcon.sprite = item.icon;
            levelUpChoicesPanels[index].itemIcon.color = (item.icon == null) ? new Color(0, 0, 0, 0) : Color.white;

            index++;
        }

        // Default select first item
        UIManager.instance.SetSelectedButton(levelUpChoicesPanels[0].parentPanel);
    }

    #endregion

    #region UI

    private void UpdateXPSlider(float xp, float maxXp)
    {
        xpSlider.maxValue = maxXp;
        xpSlider.value = xp;
    }

    private void UpdateLevelText(int level)
    {
        levelText.text = "LVL " + level.ToString();
    }

    public void HideLevelUpItemSelection()
    {
        levelUpPanel.GetComponent<CanvasGroup>().interactable = false;
        UIManager.instance.levelUpPanelAnimator.SetBool("Visible", false);
        UIManager.instance.SetSelectedButton(buttonGO: null);
        SoundManager.instance.PlaySlideBookSound();
        SoundManager.instance.UnpauseInGameLoopedSFX();
        // MusicManager.instance.PlayLevelUpMusic(false); for now there is no special level up music
    }

    private void InitializeInRunItemSlots()
    {
        // Remove previous slots.
        DestroyAndDeactivateChildren(tongueSlotsBackgroundsParent);
        DestroyAndDeactivateChildren(tongueSlotsIconsParent);
        DestroyAndDeactivateChildren(statItemSlotsBackgroundsParent);
        DestroyAndDeactivateChildren(statItemSlotsIconsParent);

        // Show as manys slots as the player has.
        for (int slots = 0; slots < player.weaponSlotsCount; slots++) AddNewRunItemSlot(tongueSlotsBackgroundsParent, tongueSlotsIconsParent);
        for (int slots = 0; slots < player.statItemSlotsCount; slots++) AddNewRunItemSlot(statItemSlotsBackgroundsParent, statItemSlotsIconsParent);
    }

    private void DestroyAndDeactivateChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    private void FreeRunItemSlot(RunItemData item)
    {
        // Find the slot occupied by the item
        Transform backgroundParent = null;
        Transform iconParent = null;
        switch (item.GetItemType())
        {
            case RunItemType.WEAPON:
                backgroundParent = tongueSlotsBackgroundsParent;
                iconParent = tongueSlotsIconsParent;
                break;

            case RunItemType.STAT_BONUS:
                backgroundParent = statItemSlotsBackgroundsParent;
                iconParent = statItemSlotsIconsParent;
                break;

            // If an item is not a tongue or a stat item, it should not be displayed.
            default:
                return;
        }

        // Find the child that contains the icon we want to remove
        // Clear that icon then push the empty slot to the end of the hierarchy
        foreach (Transform currentSlot in iconParent)
        {
            GameObject currentIcon = currentSlot.transform.Find("Icon").gameObject;

            if (!currentIcon.activeSelf)
                continue; // The slot we are checking has no active icon (no item)

            Image currentImage = currentIcon.GetComponent<Image>();
            Sprite currentSprite = currentImage.sprite;

            if (currentSprite == item.icon)
            {
                // We found the slot that contains the item we want to remove
                currentImage.sprite = null;
                currentIcon.SetActive(false);
                currentSlot.SetAsLastSibling();
                break;
            }
        }
    }

    private void UpdateInRunItemSlots(RunItemData newItem)
    {
        // Pick the next empty slot.
        Image nextFreeIconSlot = null;
        Transform backgroundParent = null;
        Transform iconParent = null;
        switch (newItem.GetItemType())
        {
            case RunItemType.WEAPON:
                backgroundParent = tongueSlotsBackgroundsParent;
                iconParent = tongueSlotsIconsParent;
                break;

            case RunItemType.STAT_BONUS:
                backgroundParent = statItemSlotsBackgroundsParent;
                iconParent = statItemSlotsIconsParent;
                break;

            // If an item is not a tongue or a stat item, it should not be displayed.
            default:
                return;
        }

        // Look for the first empty slot in the right parent.
        foreach (Transform slot in iconParent)
        {
            if (!slot.gameObject.activeSelf) continue;

            GameObject icon = slot.transform.Find("Icon").gameObject;
            if (!icon.activeSelf)
            {
                nextFreeIconSlot = icon.GetComponent<Image>();
                break;
            }
        }

        // If no empty slot was found, create a new one.
        if (nextFreeIconSlot == null)
        {
            nextFreeIconSlot = AddNewRunItemSlot(backgroundParent, iconParent).Find("Icon").GetComponent<Image>();
        }

        // Set the icon.
        nextFreeIconSlot.gameObject.SetActive(true);
        nextFreeIconSlot.sprite = newItem.icon;
    }

    private Transform AddNewRunItemSlot(Transform backgroundParent, Transform iconParent)
    {
        Instantiate(slotBackgroundPrefab, backgroundParent);
        return Instantiate(slotIconPrefab, iconParent).transform;
    }

    #endregion UI

    #region Collect Collectible

    public void CollectCollectible(CollectibleType collectibleType, float collectibleValue)
    {
        switch (collectibleType)
        {
            case CollectibleType.FROINS:
                int collectedCurrency = Mathf.RoundToInt(collectibleValue);
                IncreaseCollectedCurrency(collectedCurrency);
                SoundManager.instance.PlayPickUpFroinsSound();

                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected " + collectedCurrency + " Froins. Current collected currency is: " + currentCollectedCurrency + " Froins");
                }
                break;
            case CollectibleType.LEVEL_UP:
                IncreaseXP(nextLevelXp - xp);
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected a Level Up");
                }
                break;
            case CollectibleType.XP_BONUS:
                float actualExperiencePoints = collectibleValue * (1 + player.GetExperienceBoost());
                // Increase experience depending on which chapter is played
                actualExperiencePoints *= GetChapterCount();
                // Change experience depending on how long it's been since last level up
                float timeSinceLastLevelUp = Time.time - lastLevelUpTime;
                float xpTimeFactor = xpFactorRelativeToTimeSinceLastLevelup.Evaluate(Mathf.Clamp(timeSinceLastLevelUp, 0,60));
                actualExperiencePoints *= xpTimeFactor;
                if ((xp + actualExperiencePoints) >= nextLevelXp)
                {
                    IncreaseXP(nextLevelXp - xp);
                }
                else
                {
                    IncreaseXP(actualExperiencePoints);
                }
                SoundManager.instance.PlayPickUpXPSound(collectibleValue);
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected a XP Bonus: +" + collectibleValue + "XP");
                }
                break;
            case CollectibleType.HEALTH:
                player.Heal(collectibleValue, cancelDamage: true);
                SoundManager.instance.PlayHealSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected some health. Healing: +" + collectibleValue + "HP");
                }
                break;
            case CollectibleType.POWERUP_FREEZEALL:
                player.TriggerExplosionEffect(CollectibleType.POWERUP_FREEZEALL);
                SoundManager.instance.PlayFreezeAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Freeze power-up");
                }
                break;
            case CollectibleType.POWERUP_POISONALL:
                player.TriggerExplosionEffect(CollectibleType.POWERUP_POISONALL);
                SoundManager.instance.PlayFreezeAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Poison power-up");
                }
                break;
            case CollectibleType.POWERUP_CURSEALL:
                player.TriggerExplosionEffect(CollectibleType.POWERUP_CURSEALL);
                SoundManager.instance.PlayCurseAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Curse power-up");
                }
                break;
            case CollectibleType.POWERUP_GODMODE:
                player.ApplyGodMode(DataManager.instance.powerUpGodModeTotalDuration, DataManager.instance.powerUpGodModeBlinkingDuration, currentPlayedCharacter);
                SoundManager.instance.PlayFreezeAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected God Mode power-up");
                }
                break;
            case CollectibleType.POWERUP_FRIENDSFRENZY:
                // Spawn a bunch of friends around the frog
                // They will behave as "temporary friends" = stick around for a short time and then wander away
                PlayConfettis();
                SoundManager.instance.PlayPartySound();
                for (int i = 0; i < DataManager.instance.powerUpFriendsFrenzyAmount; i++)
                {
                    Vector2 friendPosition = GameManager.instance.player.transform.position;
                    friendPosition += Random.insideUnitCircle.normalized * DataManager.instance.powerUpFriendsFrenzySpawnDistanceFromPlayer;
                    FriendType friendType = FriendType.GHOST; // Default is Ghost
                    if (!currentPlayedCharacter.characterID.Equals("GHOST"))
                    {
                        // If we're not playing as Ghost, then friends can be any frog but ghosts
                        do
                        {
                            friendType = (FriendType)Random.Range(0, System.Enum.GetValues(typeof(FriendType)).Length);
                        } while (friendType == FriendType.GHOST);
                    }

                    FriendsManager.instance.AddActiveFriend(friendType, friendPosition, temporary: true, lifespan: DataManager.instance.powerUpFriendsFrenzyLifespan);
                }
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Friends Frenzy power-up");
                }
                break;
            case CollectibleType.POWERUP_MEGAMAGNET:
                CollectiblesManager.instance.ApplyMegaMagnet();
                SoundManager.instance.PlayGoopSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Mega Magnet power-up");
                }
                break;
            case CollectibleType.POWERUP_LEVELUPBUGS:
                player.TriggerExplosionEffect(CollectibleType.POWERUP_LEVELUPBUGS);
                //EnemiesManager.instance.SwitchTierOfAllEnemies(1);
                SoundManager.instance.PlayFreezeAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Level Up Bugs power-up");
                }
                break;
            case CollectibleType.POWERUP_LEVELDOWNBUGS:
                player.TriggerExplosionEffect(CollectibleType.POWERUP_LEVELDOWNBUGS);
                //EnemiesManager.instance.SwitchTierOfAllEnemies(-1);
                SoundManager.instance.PlayFreezeAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Level Down Bugs power-up");
                }
                break;
            case CollectibleType.POWERUP_TELEPORT:
                player.TeleportToARandomPosition();
                EnemiesManager.instance.ClearAllEnemies(true);
                FriendsManager.instance.ClearAllFriends(onlyTemporary: true);
                SoundManager.instance.PlayFreezeAllSound();
                if (logsVerboseLevel == VerboseLevel.MAXIMAL)
                {
                    Debug.Log("Run - Collected Teleport power-up");
                }
                break;
            default:
                break;
        }
    }

    #endregion

    #region Collect Fixed Collectible

    private void HideCollectFixedCollectiblePanel()
    {
        // Hide UI Panel
        fixedCollectibleFoundPanel.SetActive(false);
        fixedCollectibleFoundPanelIsVisible = false;
        fixedCollectibleInfo = null;
    }

    private void CloseCollectFixedCollectiblePanel()
    {
        // Hide UI Panel
        HideCollectFixedCollectiblePanel();
    }
    public void CollectFixedCollectible(bool accepted)
    {
        if (accepted)
        {
            // Pick up Fixed Collectible
            switch (fixedCollectibleInfo.collectibleType)
            {
                case FixedCollectibleType.FRIEND:
                    Vector2 friendPosition = GameManager.instance.player.transform.position;
                    FriendsManager.instance.AddActiveFriend(fixedCollectibleInfo.collectibleFriendType, friendPosition);
                    break;
                case FixedCollectibleType.HAT:
                    GameManager.instance.player.AddHat(fixedCollectibleInfo.collectibleHatType);
                    break;
                case FixedCollectibleType.STATS_ITEM:
                    PickRunItem(fixedCollectibleInfo.collectibleStatItemData);
                    break;
                case FixedCollectibleType.WEAPON_ITEM:
                    PickRunItem(fixedCollectibleInfo.collectibleWeaponItemData);
                    break;
            }
        }

        // Close UI panel
        CloseCollectFixedCollectiblePanel();

        // If there's no level up happening at the same time, game plays again
        if (!levelUpChoiceIsVisible)
        {
            // Set Time Scale back to 1
            GameManager.instance.SetTimeScale(1);

            // Unpause sounds
            SoundManager.instance.UnpauseInGameLoopedSFX();
        }
        else
        {
            // Select first choice on level up panel
            levelUpPanel.GetComponent<CanvasGroup>().interactable = true;
            EventSystem.current.SetSelectedGameObject(levelUpChoicesPanels[0].parentPanel);
        }
    }

    public void ShowCollectSuperCollectiblePanel(FixedCollectible collectibleInfo, bool allowAccept = true, bool allowRefuse = true, string forceChoiceDescriptionStr = "", string forceChoiceButtonStr = "")
    {
        // Set Time Scale back to 0
        GameManager.instance.SetTimeScale(0);

        // Update title ("you found" for items, "you met" for friends, or whatever you choose)
        string foundCollectibleTitle = string.IsNullOrEmpty(collectibleInfo.foundCollectibleTitle) ? DataManager.instance.GetDefaultFoundCollectibleTitle(collectibleInfo) : collectibleInfo.foundCollectibleTitle;
        fixedCollectibleTitleText.text = foundCollectibleTitle;

        // Update name of the item
        string foundCollectibleName = string.IsNullOrEmpty(collectibleInfo.collectibleName) ? DataManager.instance.GetDefaultFoundCollectibleName(collectibleInfo) : collectibleInfo.collectibleName;
        fixedCollectibleNameText.text = foundCollectibleName;

        // Update bonus of the item
        int currentLevelForItem;
        int maxLevelForItem;
        string descriptionStr;
        string levelStr;
        string bonusText = $"({collectibleInfo.collectibleDescription})";

        if (collectibleInfo.collectibleType == FixedCollectibleType.WEAPON_ITEM || collectibleInfo.collectibleType == FixedCollectibleType.STATS_ITEM)
        {
            // Item is tongue or stat item
            // In that case, description is "level + stats improved"
            // Unless the item is a new, in that case there's a description for it
            RunItemData item = (collectibleInfo.collectibleType == FixedCollectibleType.WEAPON_ITEM) ? collectibleInfo.collectibleWeaponItemData : collectibleInfo.collectibleStatItemData;
            maxLevelForItem = item.GetMaxLevel();
            currentLevelForItem = Mathf.Clamp(GetLevelForItem(item), 0, maxLevelForItem);

            if (currentLevelForItem <= 0)
            {
                levelStr = "NEW";
            }
            else if (currentLevelForItem == maxLevelForItem - 1)
            {
                levelStr = "MAX";
            }
            else if (currentLevelForItem >= maxLevelForItem)
            {
                levelStr = "MAX+";
                currentLevelForItem = maxLevelForItem - 1; // If item is already maxed out, then next upgrade is the same as max upgrade
            }
            else
            {
                levelStr = $"Lvl {currentLevelForItem + 1}";
            }

            if (collectibleInfo.collectibleType == FixedCollectibleType.WEAPON_ITEM && currentLevelForItem <= 0)
            {
                // Item is a new Tongue
                descriptionStr = collectibleInfo.collectibleWeaponItemData.weaponData.description;
            }
            else if (collectibleInfo.collectibleType == FixedCollectibleType.WEAPON_ITEM)
            {
                // Item is a tongue upgrade
                descriptionStr = collectibleInfo.collectibleWeaponItemData.weaponBoostLevels[currentLevelForItem - 1].weaponStatUpgrades.GetDescription().Replace("\n", " & ");
            }
            else
            {
                // Item is a stat item

                if (currentLevelForItem >= maxLevelForItem)
                {
                    currentLevelForItem = maxLevelForItem - 1; // If item is already maxed out, then next upgrade is the same as max upgrade
                }

                descriptionStr = collectibleInfo.collectibleStatItemData.statBoostLevels[currentLevelForItem].description;
            }

            bonusText = $"({levelStr}: {descriptionStr})";
        }
        fixedCollectibleBonusText.text = bonusText;

        // Update icon
        fixedCollectibleItemIcon.enabled = false;
        fixedCollectibleFriendIcon.enabled = false;
        fixedCollectibleHatIcon.enabled = false;
        switch (collectibleInfo.collectibleType)
        {
            case FixedCollectibleType.FRIEND:
                fixedCollectibleFriendIcon.enabled = true;
                fixedCollectibleFriendIcon.sprite = DataManager.instance.GetSpriteForFriend(collectibleInfo.collectibleFriendType);
                break;
            case FixedCollectibleType.HAT:
                fixedCollectibleHatIcon.enabled = true;
                fixedCollectibleHatIcon.sprite = DataManager.instance.GetSpriteForHat(collectibleInfo.collectibleHatType);
                break;
            case FixedCollectibleType.STATS_ITEM:
                fixedCollectibleItemIcon.enabled = true;
                fixedCollectibleItemIcon.sprite = collectibleInfo.collectibleStatItemData.icon;
                break;
            case FixedCollectibleType.WEAPON_ITEM:
                fixedCollectibleItemIcon.enabled = true;
                fixedCollectibleItemIcon.sprite = collectibleInfo.collectibleWeaponItemData.icon;
                break;
        }

        fixedCollectibleTwoButtonsPanel.SetActive(false);
        fixedCollectibleForceAcceptPanel.SetActive(false);
        fixedCollectibleForceRefusePanel.SetActive(false);
        Button defaultSelectedButton = fixedCollectibleTwoButtonsAcceptButton;
        if (allowAccept && allowRefuse)
        {
            // Two buttons situation
            fixedCollectibleTwoButtonsPanel.SetActive(true);
            defaultSelectedButton = fixedCollectibleTwoButtonsAcceptButton;
            // Update "Accept" text
            string foundCollectibleAcceptStr = string.IsNullOrEmpty(collectibleInfo.acceptCollectibleStr) ? DataManager.instance.defaultFoundCollectibleAcceptStr : collectibleInfo.acceptCollectibleStr;
            fixedCollectibleTwoButtonsAcceptText.text = foundCollectibleAcceptStr;
            // Update "Refuse" text
            string foundCollectibleRefuseStr = string.IsNullOrEmpty(collectibleInfo.refuseCollectibleStr) ? DataManager.instance.defaultFoundCollectibleRefuseStr : collectibleInfo.refuseCollectibleStr;
            fixedCollectibleTwoButtonsRefuseText.text = foundCollectibleRefuseStr;
        }
        else if (allowAccept)
        {
            // Force Accept
            fixedCollectibleForceAcceptPanel.SetActive(true);
            defaultSelectedButton = fixedCollectibleForceAcceptButton;
            // Update descriptions text
            fixedCollectibleForceAcceptDescriptionText.text = forceChoiceDescriptionStr;
            // Update "Accept" text
            fixedCollectibleForceAcceptText.text = forceChoiceButtonStr;
        }
        else if (allowRefuse)
        {
            // Force Refuse
            fixedCollectibleForceRefusePanel.SetActive(true);
            defaultSelectedButton = fixedCollectibleForceRefuseButton;
            // Update descriptions text
            fixedCollectibleForceRefuseDescriptionText.text = forceChoiceDescriptionStr;
            // Update "Refuse" text
            fixedCollectibleForceRefuseText.text = forceChoiceButtonStr;
        }
        else
        {
            Debug.LogWarning("Trying to call ShowCollectSuperCollectiblePanel() but neither Accept nor Refuse are accepted options.");
        }

        // Show UI Panel
        fixedCollectibleFoundPanel.SetActive(true);
        fixedCollectibleFoundPanelIsVisible = true;
        fixedCollectibleInfo = collectibleInfo;

        // Select Accept button by default
        fixedCollectibleFoundPanel.GetComponent<CanvasGroup>().interactable = true;
        EventSystem.current.SetSelectedGameObject(defaultSelectedButton.gameObject);
        defaultSelectedButton.Select();

        // Stop sounds
        SoundManager.instance.PauseInGameLoopedSFX();

        // Save that data in the save file: this fixed collectible has been found!
        if (currentChapter != null)
        {
            ChapterManager.instance.FoundFixedCollectible(currentChapter, collectibleInfo);
        }
    }

    #endregion

    /// <summary>
    /// Play the confetti particle effect
    /// </summary>
    public void PlayConfettis()
    {
        confettiParticleSystem.Play();
    }

    public void StopConfettis()
    {
        confettiParticleSystem.Stop();
        confettiParticleSystem.Clear();
    }
}
