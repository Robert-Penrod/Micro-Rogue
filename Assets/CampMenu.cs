using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CampMenu : MonoBehaviour
{
    [SerializeField] SimpleButton_OldUI _skillSlotBtn;
    [SerializeField] SimpleButton_OldUI _passiveSlotBtn;
    [SerializeField] SimpleButton_OldUI _itemSlotBtn;
    [SerializeField] SimpleButton_OldUI _lootBtn;
    [SerializeField] SimpleButton_OldUI _hordeBtn;
    List<SimpleButton_OldUI> _buttonList = new();

    [SerializeField] SimpleButton_OldUI _buyButton;

    [SerializeField] TextMeshProUGUI _description;
    [SerializeField] TextMeshProUGUI _cost;

    private void Awake()
    {
        _buttonList = new();
        _buttonList.AddRange(new SimpleButton_OldUI[] 
        { 
            _skillSlotBtn, 
            _passiveSlotBtn,
            _itemSlotBtn,
            _lootBtn,
            _hordeBtn 
        });
    }

    [SerializeField] RectTransform _infoPanelTemplate;
    MenuInfoBox _infoBox;

    private void Start()
    {
        _infoBox = new MenuInfoBox(_infoPanelTemplate, _description.rectTransform);
        // Reserve the right side of the legacy panel for the purchase button.
        _infoBox.Root.anchoredPosition = new Vector2(-25f, 0f);
        _description.enabled = false;
        _buttonList.ForEach(button =>
        {
            button.OnDownEvent.AddListener(() =>
            {
                LoadInfoPannelForButton(button);
            });

            if(button.IsHighlighted)
            {
                LoadInfoPannelForButton(button);
            }
        });

        _buyButton.OnSubmitEvent.AddListener(() =>
        {
            BuySelectedUpgrade();
        });

        Player.PlayerData.OnGemChange += (delta) =>
        {
            UpdateUI();
        };

        UpdateUI();
    }

    SimpleButton_OldUI GetHighlightedButton()
    {
        foreach (var button in _buttonList)
        {
            if (button.IsHighlighted) return button;
        }
        return null;
    }

    void BuySelectedUpgrade()
    {
        var button = GetHighlightedButton();
        int cost = GetCostForButtonUpgrade(button);
        Player.PlayerData.Gems -= cost;

        /*
        if (button == _skillSlotBtn)
        {
            Player.CampUpgradeData.SkillSlotLevel++;
        }
        else if (button == _passiveSlotBtn)
        {
            Player.CampUpgradeData.PassiveSlotUpgradeCount++;
        }
        else if (button == _itemSlotBtn)
        {
            Player.CampUpgradeData.ItemSlotUpgradeCount++;   
        }
        else if (button == _lootBtn)
        {
            Player.CampUpgradeData.LootLevel++;
        }
        else if (button == _hordeBtn)
        {
            Player.CampUpgradeData.HordeLevel++;
        }
        */

        UpdateUI();
    }

    int GetLevelOfButton(SimpleButton_OldUI button)
    {
        /*
        if (button == _skillSlotBtn)
        {
            return Player.CampUpgradeData.SkillSlotLevel;
        }
        else if (button == _passiveSlotBtn)
        {
            return Player.CampUpgradeData.PassiveSlotUpgradeCount;
        }
        else if (button == _itemSlotBtn)
        {
            return Player.CampUpgradeData.ItemSlotUpgradeCount;
        }
        else if (button == _lootBtn)
        {
            return Player.CampUpgradeData.LootLevel;
        }
        else if (button == _hordeBtn)
        {
            return Player.CampUpgradeData.HordeLevel;
        }
        */
        return 0;
    }

    int GetCostForButtonUpgrade(SimpleButton_OldUI button)
    {
        /*
        if (button == _skillSlotBtn)
        {
            return (int)Mathf.Pow(2, 4 + Player.CampUpgradeData.SkillSlotLevel);
        }
        else if (button == _passiveSlotBtn)
        {
            return (int)Mathf.Pow(2, 4 + Player.CampUpgradeData.PassiveSlotUpgradeCount);
        }
        else if (button == _itemSlotBtn)
        {
            return (int)Mathf.Pow(2, 4 + Player.CampUpgradeData.ItemSlotUpgradeCount);
        }
        else if (button == _lootBtn)
        {
            return (int)Mathf.Pow(2, 4 + Player.CampUpgradeData.LootLevel);
        }
        else if (button && button == _hordeBtn)
        {
            return (int)Mathf.Pow(2, 4 + Player.CampUpgradeData.HordeLevel);
        }
        */
        return 0;
    }

    void LoadInfoPannelForButton(SimpleButton_OldUI button)
    {
        int buttonLevel = GetLevelOfButton(button);

        string title = string.Empty;
        string details = string.Empty;
        if (button && button == _skillSlotBtn)
        {
            title = "SKILL SLOT";
            if(buttonLevel < 3) details = "+1 main/offhand slot.";
        }
        else if (button && button == _passiveSlotBtn)
        {
            title = "PASSIVE SLOT";
            if (buttonLevel < 3) details = "+1 passive slot.";
        }
        else if (button && button == _itemSlotBtn)
        {
            title = "ITEM SLOT";
            if (buttonLevel < 3) details = "+1 item slot.";
        }
        else if (button && button == _lootBtn)
        {
            title = "LOOTING";
            if (buttonLevel < 3) details = "Loot Multiplier:".Color(Constants.Colors.LabelColorHex) + $"\n+{12 * (Player.CampUpgradeData.LootLevel)}%" + (Player.CampUpgradeData.LootLevel >= 3? string.Empty : (" -> " + $"+{ 12 * (Player.CampUpgradeData.LootLevel + 1)}%".Color(Constants.Colors.PositiveStatColor)));
        }
        else if (button && button == _hordeBtn)
        {
            title = "HORDE";
            if (buttonLevel < 3) details = $"Starting Gold:\n".Color(Constants.Colors.LabelColorHex) + $"{20 * (Player.CampUpgradeData.HordeLevel)}" + (Player.CampUpgradeData.HordeLevel >= 3? string.Empty : (" -> " + $"{20 * (1 + Player.CampUpgradeData.HordeLevel)}".Color(Constants.Colors.PositiveStatColor)));
        }

        if (button) _infoBox.Show(title, details, $"Lvl {buttonLevel}", button.Sprite, Color.white);
        else _infoBox.Root.gameObject.SetActive(false);

        int cost = GetCostForButtonUpgrade(button);
        _cost.text = "-" + cost.ToString();
        if(_cost != null) _cost.transform.parent.gameObject.SetActive(cost > 0);

        if (_buyButton != null)
        {
            _buyButton.SetInteractable(Player.PlayerData.Gems >= cost && buttonLevel < 3);
            _buyButton.gameObject.SetActive(buttonLevel < 3);
        }
    }

    void UpdateUI()
    {
        /*
        SetButtonLevel(_skillSlotBtn, Player.CampUpgradeData.SkillSlotLevel);
        SetButtonLevel(_passiveSlotBtn, Player.CampUpgradeData.PassiveSlotUpgradeCount);
        SetButtonLevel(_itemSlotBtn, Player.CampUpgradeData.ItemSlotUpgradeCount);
        SetButtonLevel(_lootBtn, Player.CampUpgradeData.LootLevel);
        SetButtonLevel(_hordeBtn, Player.CampUpgradeData.HordeLevel);
        LoadInfoPannelForButton(GetHighlightedButton());
        */
    }

    void SetButtonLevel(SimpleButton_OldUI button, int level)
    {
        if (button == null) return;
        for(int i = 0; i <  button.LevelPipHolder.childCount; i++)
        {
            bool isFilled = i < level;
            var child = button.LevelPipHolder.GetChild(i);
            child.GetChild(child.childCount - 1).gameObject.SetActive(isFilled);
        }
    }
}
