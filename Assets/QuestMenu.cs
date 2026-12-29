using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(SimpleMenu))]
public sealed class QuestMenu : MonoBehaviour
{
    [SerializeField] QuestCard _cardPrefab;
    readonly List<QuestCard> _cards = new();
    SimpleMenu _menu;
    QuestManager _manager;
    ScrollRect _scroll;

    void Start()
    {
        _menu = GetComponent<SimpleMenu>();
        _manager = QuestManager.I;
        _menu.OnOpenChanged += OnOpenChanged;
        if (_menu.IsOpen) OnOpenChanged(true);
    }

    void OnDestroy()
    {
        if (_menu) _menu.OnOpenChanged -= OnOpenChanged;
        if (_manager) _manager.OnQuestUpdate -= Refresh;
    }

    void OnOpenChanged(bool open)
    {
        _manager.OnQuestUpdate -= Refresh;
        if (!open) return;
        if (!_scroll) BuildList();
        _manager.OnQuestUpdate += Refresh;
        Refresh();
    }

    void BuildList()
    {
        var viewport = new GameObject("Quest List", typeof(RectTransform), typeof(Image),
            typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
        viewport.SetParent(transform, false);
        viewport.anchorMin = new Vector2(0.16f, 0.26f);
        viewport.anchorMax = new Vector2(0.84f, 0.84f);
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.25f);

        var content = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        _scroll = viewport.GetComponent<ScrollRect>();
        _scroll.viewport = viewport;
        _scroll.content = content;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 35f;

        const float gap = 6f;
        float y = gap;
        foreach (var quest in _manager.Quests)
        {
            var card = Instantiate(_cardPrefab, content);
            var rect = (RectTransform)card.transform;
            rect.anchoredPosition = new Vector2(0f, -y);
            y += rect.rect.height + gap;
            _cards.Add(card);
        }
        content.sizeDelta = new Vector2(0f, y);
    }

    void Refresh()
    {
        var quests = _manager.Quests
            .OrderBy(quest => quest.IsComplete)
            .ThenByDescending(quest => quest.PercentComplete);

        int index = 0;
        foreach (var quest in quests)
            _cards[index++].Bind(quest);
    }

    void Update()
    {
        if (!_menu.IsOpen || !_scroll) return;
        float range = _scroll.content.rect.height - _scroll.viewport.rect.height;
        if (range <= 0f) return;
        float axis = PlayerManager.MenuDevice(Gamepad.current)?.rightStick.ReadValue().y ?? 0f;
        var keys = PlayerManager.MenuDevice(Keyboard.current);
        if (keys?.upArrowKey.isPressed == true) axis = 1f;
        if (keys?.downArrowKey.isPressed == true) axis = -1f;
        if (axis != 0f)
            _scroll.verticalNormalizedPosition = Mathf.Clamp01(
                _scroll.verticalNormalizedPosition + axis * 400f * Time.unscaledDeltaTime / range);
    }
}
