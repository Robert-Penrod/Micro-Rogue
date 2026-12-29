using System.Collections.Generic;
using UnityEngine;

public class PlayerUIManager : MonoBehaviour
{
    [SerializeField] GameObject _joinCardPrefab;
    readonly List<PlayerUI> _playerUIs = new();
    GameObject _joinCard;

    void Awake()
    {
        GetComponentsInChildren(true, _playerUIs);
        foreach (var ui in _playerUIs) ui.gameObject.SetActive(false);

        // The grid skips inactive cards, so its last child fills the next slot.
        if (_joinCardPrefab && _playerUIs.Count > 0)
        {
            _joinCard = Instantiate(_joinCardPrefab, _playerUIs[0].transform.parent);
            _joinCard.SetActive(false);
        }
    }

    // PlayerManager can initialize after this UI and clears join callbacks on scene load.
    // Check the four slots after menu updates and only rebind changed players.
    void LateUpdate()
    {
        var manager = PlayerManager.I;
        var players = manager ? manager.PlayerList : null;
        int count = players?.Count ?? 0;
        if (_joinCard)
        {
            bool show = manager && manager.CanJoin && count < _playerUIs.Count;
            if (_joinCard.activeSelf != show) _joinCard.SetActive(show);
        }

        for (int i = 0; i < _playerUIs.Count; i++)
        {
            var ui = _playerUIs[i];
            var player = i < count ? players[i] : null;
            bool ready = player && player.Actor;
            if (ready && ui.Player != player) ui.SetPlayer(player);
            if (ui.gameObject.activeSelf != ready) ui.gameObject.SetActive(ready);
        }
    }
}
