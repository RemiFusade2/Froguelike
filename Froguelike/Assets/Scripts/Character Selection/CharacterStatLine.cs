using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterStatLine : MonoBehaviour
{
    public Image iconImage;
    public TextMeshProUGUI nameTextMesh;
    public TextMeshProUGUI totalValueTextMesh;
    public TextMeshProUGUI frogValueTextMesh;
    public TextMeshProUGUI shopValueTextMesh;
    public Color defaultTextColor;
    public Color eternalTextColor;

    private string GetStringForValue(float value, bool usePercent)
    {
        string result = "-";
        if (value != 0)
        {
            string sign = (value >= 0) ? "+" : "";
            if (usePercent)
            {
                result = $"{sign}{value.ToString("P0").Replace(" ٪", "%")}";
            }
            else
            {
                result = $"{sign}{value.ToString("0.##")}";
            }
        }
        return result;
    }

    public void Initialize(CharacterStat stat, float totalValue, float frogValue, float shopValue, bool frogIsUnlocked, bool hasEternalUpgrade)
    {
        if (DataManager.instance.TryGetStatData(stat, out string shortName, out string longName, out string unit, out bool usePercent, out Sprite icon))
        {
            // Icon and Name
            iconImage.sprite = icon;
            iconImage.color = (icon == null) ? new Color(0, 0, 0, 0) : Color.white;
            nameTextMesh.SetText(longName);

            // Values
            string frogValueStr = frogIsUnlocked ? GetStringForValue(frogValue, usePercent) : "?";
            string shopValueStr = GetStringForValue(shopValue, usePercent);
            string totalValueStr = frogIsUnlocked ? GetStringForValue(totalValue, usePercent) : "?";

            frogValueTextMesh.SetText(frogValueStr);
            frogValueTextMesh.color = hasEternalUpgrade ? eternalTextColor : defaultTextColor;
            shopValueTextMesh.SetText(shopValueStr);
            totalValueTextMesh.SetText(totalValueStr);
        }
    }
}
