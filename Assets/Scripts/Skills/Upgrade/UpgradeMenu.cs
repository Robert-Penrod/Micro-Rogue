using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UpgradeMenu : Singleton<UpgradeMenu>
{
    [Header("Params")]
    [SerializeField] float _lerpSpeed = 12f;

    [Header("References")]
    [SerializeField] Transform _actorPlatform;
    [SerializeField] TMPro.TMP_Text _title;
    [SerializeField] GameObject _rarityFlipGFX;
    [SerializeField] Button _rerollButton;
    [SerializeField] Button _stairButton;
    [SerializeField] GameObject _toggleObjects;
    List<SpriteRenderer> _upgradeBgSprite = new();
    Dictionary<SpriteRenderer, float> _upgradeBgAlphaInit = new();
    CanvasGroup _canvasGroup;
    GraphicRaycaster[] _raycasters;
    [SerializeField] List<UpgradeCardUI> _upgradeCardList = new();

    public bool IsOpen { get; private set; }
    public Actor _actorToUpgrade;

    public int GetRerollCost()
    {
        return 5 + DungeonManager.I.MainDungeonData.Coordinate.y;
    }

    public int GetStairsCost()
    {
        return 2 * GetRerollCost();
    }

    protected override void Awake()
    {
        base.Awake();
        _canvasGroup = GetComponent<CanvasGroup>();
        _raycasters = GetComponentsInChildren<GraphicRaycaster>(true);
        SetMenuInput(false);
    }

    private void Start()
    {
        _upgradeBgSprite.AddRange(GetComponentsInChildren<SpriteRenderer>());
        _upgradeBgSprite.ForEach(sprite =>
        {
            _upgradeBgAlphaInit.Add(sprite, sprite.color.a);
            sprite.color = sprite.color.Alpha(0f);
        });
        SetMenuOpen(false);
    }

    private void Update()
    {
        // Dungeon Veil Alpha
        _upgradeBgSprite.ForEach(sprite =>
        {
            sprite.color = sprite.color.Alpha(sprite.color.a.Lerp(IsOpen ? 1f : 0f, _lerpSpeed * Time.deltaTime));
        });

        // Canvas Alpha
        _canvasGroup.alpha = _canvasGroup.alpha.Lerp(IsOpen ? 1f : 0f, _lerpSpeed * Time.deltaTime);

        // Testing
        if (IsOpen && !PauseMenu.IsPaused && PlayerManager.MenuDevice(UnityEngine.InputSystem.Keyboard.current)?.rKey.wasPressedThisFrame == true)
        {
            RollUpgradeCards();
        }
    }

    public void DoUpgradeMenuFor(Actor actor)
    {
        _actorToUpgrade = actor;
        var manager = PlayerManager.I;
        var player = manager.PlayerList.Find(p => p && p.Actor == actor);
        manager.SetUIOwner(player);
        if (_title)
            _title.text = player && manager.PlayerList.Count > 1
                ? $"P{manager.PlayerList.IndexOf(player) + 1} UPGRADE" : "UPGRADE";
        RollUpgradeCards();
        SetMenuOpen(true);
    }

    void UIUpdate()
    {
        bool canReroll = ActorCanReroll(_actorToUpgrade);
        _rerollButton.gameObject.SetActive(canReroll);
        bool canBuyStairs = ActorCanByStairs(_actorToUpgrade);
        _stairButton.gameObject.SetActive(canBuyStairs);

        var currentSelectedGameObject = EventSystem.current.currentSelectedGameObject;

        if (currentSelectedGameObject == null || (!canReroll && currentSelectedGameObject == _rerollButton.gameObject) || (!canBuyStairs && currentSelectedGameObject == _stairButton.gameObject))
        {
            EventSystem.current.SetSelectedGameObject(_upgradeCardList[0].gameObject);
        }
    }

    public void BuyReroll()
    {
        if (!ActorCanReroll(_actorToUpgrade)) return;

        if(_actorToUpgrade.IsPlayer())
        {
            var player = _actorToUpgrade.GetComponentInParent<Player>();
            player.Data.Gold -= GetRerollCost();
        }

        RollUpgradeCards();
    }
    void RollUpgradeCards()
    {
        //Debug.Log("Rerolling");
        bool doRarityFlip = (DungeonManager.I.PreviousData.EliteTier > 0) || DungeonManager.I.PreviousData.IsBoss || DungeonManager.I.PreviousData.IsFinalBoss;
        float rarityFlip = doRarityFlip ? 5f : 0f;
        float newSkillMult = doRarityFlip ? 5f : 1f;
        _rarityFlipGFX.SetActive(rarityFlip > 0);
        SetUpgradeOptions(UpgradeManager.I.GetUpgradeOptions(_actorToUpgrade, rarityFlip: rarityFlip, newSkillMult: newSkillMult));

        UIUpdate();
    }

    public void BuyStairs()
    {
        if (!ActorCanByStairs(_actorToUpgrade)) return;

        if(_actorToUpgrade.IsPlayer())
        {
            var player = _actorToUpgrade.GetComponentInParent<Player>();
            player.Data.Gold -= GetStairsCost();
        }

        DungeonManager.I.MainDungeonData.UpgradeCount++;

        UIUpdate();
    }

    bool ActorCanByStairs(Actor actor)
    {
        if (actor == null) return false;

        if (actor.IsPlayer())
        {
            var player = actor.GetComponentInParent<Player>();
            return player.Data.Gold >= GetStairsCost();
        }

        return false;
    }

    bool ActorCanReroll(Actor actor)
    {
        if (actor == null) return false;

        if(actor.IsPlayer())
        {
            var player = actor.GetComponentInParent<Player>();
            return player.Data.Gold >= GetRerollCost();
        }

        return false;
    }

    void SetMenuInput(bool enabledState)
    {
        _canvasGroup.interactable = _canvasGroup.blocksRaycasts = enabledState;
        foreach (var raycaster in _raycasters)
            raycaster.enabled = enabledState;
    }

    public void SetMenuOpen(bool isOpen)
    {
        DungeonManager.I.UpdateBiomeTextures();
        if(CameraManager.I != null) CameraManager.I.Zoom(isOpen ? 1.1f : 1f, this);
        SetMenuInput(isOpen);
        IsOpen = isOpen;

        foreach(var particleSystem in GetComponentsInChildren<ParticleSystem>(true))
        {
            if(isOpen)
            {
                //particleSystem.Stop();
                //particleSystem.Play();
                particleSystem.gameObject.SetActive(true);
                particleSystem.Play();
                //Debug.Log("Open Menu");
            }
            else
            {
                //particleSystem.Stop();
                particleSystem.gameObject.SetActive(false);
                particleSystem.Stop();
                //Debug.Log("Close Menu");
            }
        }

        if(!isOpen)
        {
            PlayerManager.I.SetUIOwner(null);
            EventSystemSingleton.I.ClearSelection();
            PlayerManager.I.PlayerList.ForEach(player =>
            {
                if (player && player.Actor) player.Actor.SetInUI(false);
            });
        }
        else
        {
            EventSystem.current.SetSelectedGameObject(_upgradeCardList[0].gameObject);

            // Position Players
            PlayerManager.I.PlayerList.ForEach(player =>
            {
                if (!player || !player.Actor) return;
                player.Actor.SetInUI(true);
                var actorTransform = player.Actor.transform;
                if (_actorToUpgrade != null && _actorToUpgrade == player.Actor)
                {
                    actorTransform.position = _actorPlatform.position.x * Vector3.right + Vector3.forward * actorTransform.position.z;
                }
                else
                {
                    var pos = 12f * Vector3.right + 6f * Vector3.up + Vector3.forward * actorTransform.position.z;
                    pos += 5f * (Vector3)Random.insideUnitCircle;
                    actorTransform.position = pos;
                }
            });
        }
    }

    void SetUpgradeOptions(List<Upgrade> upgradeList)
    {
        for(int i = 0; i < _upgradeCardList.Count; i++)
        {
            if (upgradeList != null && i < upgradeList.Count)
            {
                _upgradeCardList[i].gameObject.SetActive(true);
                _upgradeCardList[i].LoadUpgradeData(upgradeList[i]);
            }
            else
            {
                _upgradeCardList[i].gameObject.SetActive(false);
            }
        }
    }
}
