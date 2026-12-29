using ManaSprite.EasyPooling;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
public class Actor : MonoBehaviour
{
    #region Identity
    public string GetName() => this.gameObject.name.Split("(")[0].Split("Variant")[0].Trim();

    public bool IsActive = true;
    public bool IsBoss = false;

    #endregion

    #region Configuration
    [Header("Info")]
    public int Tier = 0;
    [SerializeField] int _lvl;
    public int StartingSkillCount = 0;
    [SerializeField] ActorSkillSystem _skillSystem;

    [Header("Config")]
    public float RarityMult = 1f;
    public float Difficulty = 1f;
    public float EncounterCount = 1f;
    public float UpgradeAffinity = 1f;
    public float NewSkillAffinity = 1f;
    public List<TagCollection.TagType> BlacklistedTags;
    public List<Skill> InnateSkillList = new();
    public FactionType Faction = FactionType.Enemy;
    public enum FactionType { None, Player, Enemy }
    public bool CanSeeThroughWalls = false;
    public ActorStats Stats;
    public TagCollection Tags;

    [Header("Biomes")]
    public float WildsAffinity = 0f;
    public float UndergroundAffinity = 0f;
    public float DungeonAffinity = 0f;

    #endregion

    #region State
    // Data
    [Header("State")]
    public bool IsAlive { get; private set; }
    public float _initScale;
    float _initialLinearDamping;
    public float HitStop { get; private set; }

    // statuses
    public float Frost;
    public float FrostPercent => Frost.Remap(0.1f, 2f, 0f, 1f);
    public float FrostSlowMult => FrostPercent.RemapPercent(1f, 0f);
    public float Pyro;
    float _burnTick;
    public float PyroPercent => Pyro / 1f;
    List<Skill> _pyroAttacks = new();
    public float Static;
    public float StaticPercent => Static / 1f;
    public bool IsParalyzed;
    public float Webbed;
    public float WebbedPercent => Webbed / 1f;
    public float Entangled;
    public float EntangledPercent => Entangled / 1f;

    #endregion

    #region References
    // References
    public GameObject DeathDrop;
    public GameObject BossDeathParticles;
    public AudioClip DeathClip;
    public Rigidbody2D Body { get; private set; }
    public ActorMoveController MoveController { get; private set; }
    public ActorSenses Senses { get; private set; }
    public ActorSkillSystem SkillSystem { get; private set; }
    public ActorSFX SFX { get; private set; }

    #endregion

    #region Events
    // Events
    public Action<float> OnTakeDamage;
    public Action<SkillInstance> OnWasHit;
    public Action OnUpgrade;
    public Action<Skill> OnDeath;
    public Action OnPreDeath;
    public Action OnEvade;
    public Action OnArmor;
    public Action<Actor, Skill> OnKill;
    public Action<float, Actor, Skill> OnHit;


    #endregion

    #region Visuals and Audio
    [SerializeField] public SpriteRenderer _spriteRend;
    public Sprite Sprite => _spriteRend?.sprite ?? null;
    public Color Color => _spriteRend?.color ?? Color.magenta;

    [SerializeField] Sprite _armorSprite;
    [SerializeField] AudioClip _armorSound;
    [SerializeField] Sprite _evadeSprite;
    [SerializeField] AudioClip _evadeSound;

    Color _initColor;

    [SerializeField] GameObject _critObject;
    [SerializeField] AudioClip _critSound;

    #endregion

    #region Level
    public int GetLevel()
    {
        if (SkillSystem == null) return 0;

        int level = 0;
        SkillSystem.SkillList.ForEach(skill =>
        {
            if (skill.Slot == Skill.SlotEnum.Item) return;
            level += skill.Level;
        });
        return level;
    }
    #endregion

    #region Initialization
    private void Awake()
    {
        DeathDrop.gameObject.SetActive(false);
        BossDeathParticles.gameObject.SetActive(false);
        Body = GetComponent<Rigidbody2D>();
        _initialLinearDamping = Body.linearDamping;
        MoveController = GetComponent<ActorMoveController>();
        Senses = GetComponent<ActorSenses>();
        SkillSystem = GetComponentInChildren<ActorSkillSystem>();
        SFX = GetComponent<ActorSFX>();

        // Init
        IsAlive = true;
        Stats.HealthMax.BaseValue = Stats.Health;
        if (IsPlayer())
        {
            Stats.MoveSpeed.BaseValue = Mathf.Max(0f, Stats.MoveSpeed.BaseValue - 0.2f);
            Stats.HealthMax.BaseValue += 6f;
        }
        Stats.SetHealthPercent(1f);
        Stats.FillShield();

        // Sprite Rend
        _initColor = _spriteRend.color;
        Random.InitState(System.DateTime.Now.Ticks.GetHashCode());
        _spriteRend.material.SetVector("_TextureOffset", new Vector2(1000f * Random.Range(-1f, 1f), 1000f * Random.Range(-1f, 1f)));
        _spriteRend.material.SetFloat("_TextureSize", _spriteRend.material.GetFloat("_TextureSize") * Random.Range(0.9f, 1.1f));

        // Scale
        _initScale = transform.localScale.x;
        transform.localScale = Vector3.zero;

        // Health Change
        Stats.OnHealthDepleted += killingSkill =>
        {

            if (Stats.Health <= 0 && IsAlive)
            {
                OnPreDeath?.Invoke();
                Die(killingSkill);
            }
        };

        // Info Updates
        OnUpgrade += () =>
        {
            _lvl = GetLevel();
            float percent = Stats.HealthPercent;

            Stats.HealthMax.RemoveAllModifiersWithTag("Level");
            if (_lvl > 1)
            {
                //Debug.Log($"{Stats.Health} / {Stats.HealthMax.Value}");
                //Debug.Log("UpgradeHealthPercent " + percent);
                Stats.HealthMax.AddModifier(new Kryz.Stats.StatModifier((_lvl - 1) * Constants.ActorStats.HealthGain, Kryz.Stats.StatModType.Flat, new string[] { "Level" }));
                Stats.SetHealthPercent(percent);
            }
        };
        _skillSystem = SkillSystem;
    }

    #endregion

    #region Meta Upgrades
    public void InitUpgradeStrings()
    {
        if (IsPlayer())
        {
            // Load
            //Debug.Log(Player.GetUnlockedString());
            string[] upgradeStrings = Player.GetUnlockedStringsArray();
            foreach (string upgradeString in upgradeStrings)
            {
                string s = upgradeString.ToLower().Trim();

                // Debug.Log("Upgrade String:" + s);

                if (s.Equals("health"))
                {
                    Stats.HealthMax.BaseValue += 2.5f;
                    //Debug.Log(Stats.HealthMax.BaseValue);
                    Stats.SetHealthPercent(1f);
                }

                if (s.Equals("defense"))
                {
                    Debug.Log("Defense Upgrade!");
                    Stats.Defense.BaseValue += 1;
                }

                if (s.Equals("speed"))
                {
                    Stats.MoveSpeed.BaseValue += 0.2f;
                }

                if (s.Equals("dodge"))
                {
                    Stats.DodgeRate.BaseValue += 0.1f;
                }

                if (s.Equals("evasion"))
                {
                    Stats.Evasion.BaseValue += 1;
                }

                if (s.Equals("damage"))
                {
                    Stats.Damage.BaseValue += 0.1f;
                }

                /*
                var playerData = GetComponentInParent<Player>().Data;
                if (s.Equals("trove") && playerData.Gold == 0)
                {
                    playerData.Gold += 50;
                }
                */
            }
        }
    }

    #endregion

    #region Death
    void Die(Skill killingSkill)
    {
        if (Stats.Health > 0) return;

        gameObject.SetCollidersEnabled2D(false);
        IsAlive = false;

        if (!IsPlayer())
        {
            this.DelayedInvoke(0.25f * Random.Range(0.9f, 1.1f), () =>
            {
                var pSystemList = new List<ParticleSystem>(DeathDrop.GetComponentsInChildren<ParticleSystem>());

                // Death Drop / Boss Particles
                DeathDrop.transform.SetParent(null);
                DeathDrop.gameObject.SetActive(true);

                if (IsBoss)
                {
                    BossDeathParticles.transform.SetParent(null);
                    BossDeathParticles.gameObject.SetActive(true);
                    var bossDeathParticles = BossDeathParticles.GetComponent<ParticleSystem>();
                    pSystemList.Add(bossDeathParticles);
                }
                var deathDropParticles = DeathDrop.GetComponent<ParticleSystem>();
                pSystemList.Add(deathDropParticles);



                foreach (ParticleSystem pSystem in pSystemList)
                {
                    if (pSystem != null)
                    {
                        var main = pSystem.main;
                        main.startColor = _initColor.Alpha(main.startColor.color.a);
                        pSystem.Play();
                    }
                }

                AudioSpawner.PlayAudioWithRandPitch(DeathClip, 0.2f, 1f, 1f, transform.position);

                // Destroy
                Destroy(this.gameObject);
            });
        }
        else
        {
            this.gameObject.SetActive(false);
        }

        OnDeath?.Invoke(killingSkill);

        //Debug.Log($"{this.gameObject.name} died");
    }

    #endregion

    #region UI and Update
    public bool IsInUI { get; private set; }
    Vector3 _preUIPos;
    private void Update()
    {
        ScaleUpdate();
    }

    public void SetInUI(bool isInUI)
    {
        if (this.IsInUI == isInUI) return;
        this.IsInUI = isInUI;
        this.gameObject.layer = IsInUI ? LayerMask.NameToLayer("UI") : LayerMask.NameToLayer("Actor");

        if (IsInUI)
        {
            _preUIPos = transform.position;
            transform.position = -100f * Vector3.forward;
        }
        else
        {
            transform.position = _preUIPos;
            transform.localScale = _initScale * Vector3.one;
        }

        if (IsPlayer())
        {
            MoveController.enabled = !IsInUI;
        }
    }
    #endregion

    #region Physics Update
    private void FixedUpdate()
    {
        if (HitStop > 0f)
        {
            HitStop -= Time.fixedDeltaTime;
            if (HitStop < 0f) HitStop = 0f;
        }

        //HandleMoveFixedUpdate();

        if (IsAlive) Stats.RechargeShield(0.5f * Time.fixedDeltaTime);

        UpdateElementalEffects();
    }

    #endregion

    #region Elemental Effects

    float resistMin = 0.75f;
    float resistMax = 1.25f;

    void UpdateElementalEffects()
    {
        float minElementMult = 0.01f;

        // Elemental Effects
        float elementalClearMult = 0.25f; // 0.25f
        if (Pyro > 0)
        {
            Pyro -= (1f + Frost) * elementalClearMult * Time.fixedDeltaTime * Pyro.ClampMin(minElementMult) * Stats.PyroResist.Value.Remap(-1f, 1f, resistMin, resistMax);
            if (Pyro <= 0.1f)
            {
                _pyroAttacks.Clear();
            }
        }
        if (Pyro >= 0.75f)
        {
            _burnTick += 1f * Pyro.ClampMax(1) * Time.fixedDeltaTime;
            int burnDamage = ((int)Pyro).ClampMin(1);
            if (_burnTick >= 1f)
            {
                // Do Burn
                TakeDamage(1, null, null, true, sourceSkill: _pyroAttacks.Count > 0 ? _pyroAttacks[0] : null);
                Debug.Log("Burning");
                if (Stats.Health <= 0f)
                {
                    Debug.Log("Died to burn");
                    if (_pyroAttacks.Count > 0)
                    {
                        Debug.Log("Killed by pyro skill " + _pyroAttacks[0].Name);
                        _pyroAttacks[0].OnKill?.Invoke(this);
                    }
                }
                _burnTick -= 1f;
            }
        }
        else if (_burnTick > 0f)
        {
            _burnTick -= 0.125f * elementalClearMult * Time.fixedDeltaTime;
        }
        if (Frost > 0) Frost -= 2f * (1f + Pyro) * elementalClearMult * Time.fixedDeltaTime * Frost.ClampMin(minElementMult) * Stats.FrostResist.Value.Remap(-1f, 1f, resistMin, resistMax);
        if (Static > 0) Static -= (IsParalyzed ? 5f : 1f) * 2f * elementalClearMult * Time.fixedDeltaTime * Static.ClampMin(minElementMult) * Stats.StaticResist.Value.Remap(-1f, 1f, resistMin, resistMax);
        if (Webbed > 0) Webbed -= 10f * elementalClearMult * Time.fixedDeltaTime;
        if (Entangled > 0) Entangled -= 10f * elementalClearMult * Time.fixedDeltaTime;

        if (Static <= 0.1f)
        {
            IsParalyzed = false;
        }

        CapElementalEffects();
    }

    void CapElementalEffects()
    {
        // Caps
        if (Pyro > 2f) Pyro = 2f;
        if (Frost > 2f) Frost = 2f;
        if (Static > 1.5f) Static = 1.5f;
        if (Webbed > 1f) Webbed = 1f;
        if (Entangled > 1f) Entangled = 1f;
    }

    void ApplyElementalEffects(float damagePercent, SkillInstance sourceSkillInstance, string blockType)
    {
        float damageStatusMult = damagePercent.Remap(0f, 0.75f, 0.75f, 1.25f);
        if (IsPlayer()) damageStatusMult = damagePercent.Remap(0f, 0.125f, 0.75f, 1.25f);
        damageStatusMult = 1f;

        // ELemental effects
        if (blockType != "evade" && blockType != "dodge")
        {
            if (sourceSkillInstance != null)
            {
                var skill = sourceSkillInstance.Skill;
                float elementalMult = skill.Stats.Elemental.Value;
                elementalMult *= skill.Stats.Duration.Value.Remap(skill.Stats.Duration.BaseValue, 2f * skill.Stats.Duration.BaseValue, 1f, 2f);
                float pyroCalc = damageStatusMult * elementalMult * skill.Stats.Pyro.Value * Stats.PyroResist.Value.Remap(-1f, 1f, resistMax, resistMin);
                if (pyroCalc > 0)
                {
                    _pyroAttacks.Insert(0, sourceSkillInstance.Skill);
                }
                AddToStatus(ref Pyro, pyroCalc);
                AddToStatus(ref Frost, damageStatusMult * elementalMult * skill.Stats.Frost.Value * Stats.FrostResist.Value.Remap(-1f, 1f, resistMax, resistMin));
                AddToStatus(ref Static, damageStatusMult * (IsParalyzed ? 0.5f : 1f) * elementalMult * skill.Stats.Static.Value * Stats.StaticResist.Value.Remap(-1f, 1f, resistMax, resistMin));

                if (Static > 1f)
                {
                    IsParalyzed = true;
                }
            }
        }
    }

    void AddToStatus(ref float status, float value)
    {
        if (value > 1.5f)
        {
            value = 1.5f + 0.5f * (value - 1.5f);
        }
        status += value / status.ClampMin(1f);
    }

    #endregion

    #region Health and Damage
    public int Heal(int heal, SkillInstance sourceSkillInstance, Actor sourceActor)
    {
        //Debug.Log("HEALING");
        heal = (int)Mathf.Min(heal, Stats.HealthMax.Value - Stats.Health);
        if (heal <= 0) return 0;

        Stats.Health += heal;

        Color c = Color.green.SetSaturation(0.7f);
        SpawnPopup(heal, null, c, Vector2.zero, transform.position);

        return heal;
    }

    public int TakeDamage(float damage, SkillInstance sourceSkillInstance, Actor actor, bool isTrueDamage = false, bool isCrit = false, Skill sourceSkill = null)
    {
        var sourceActor = sourceSkillInstance?.Skill?.Actor;
        if (sourceActor != null && sourceActor.IsPlayer()) damage *= 1f + sourceSkillInstance.Skill.Actor.Stats.Damage.Value;

        //if (isCrit) isTrueDamage = true;

        string blockType = string.Empty;
        // Whiff
        if (damage <= 0)
        {
            return 0;
        }

        Utils.RandomSeed();

        if (!isTrueDamage)
        {
            // Dodge - GrazeFrames
            if (MoveController.IsDodging)
            {
                damage = 0;
                blockType = "dodge";
                /*
                damage /= 5;
                if(damage <= 0)
                {
                    // Evasion
                    blockType = "dodge";
                }
    /**/
            }
            // Dodge - IFrames
            //if (MoveController.IsDodging) damage *= 0;



            // Armor
            int armorRoll = (int)Random.Range(0f, Stats.Defense.Value + Stats.Defense.Value.Sign() * 0.99f);
            if (isCrit) armorRoll = 0;
            damage -= armorRoll;

            // Evasion
            int evasionRoll = (int)Random.Range(0f, Stats.Evasion.Value + Stats.Evasion.Value.Sign() * 0.99f);
            if (isCrit) evasionRoll = 0;
            damage -= evasionRoll;

            // Graze
            if (!MoveController.IsDodging && MoveController.HasIFrames)
            {
                damage /= 2;
            }


            if (damage <= 0)
            {
                if (blockType == string.Empty)
                {
                    // Armor Block
                    if (armorRoll > evasionRoll)
                    {
                        blockType = "armor";
                        OnArmor?.Invoke();
                        PlayAudio(_armorSound);
                    }
                    // Evasion Block
                    else
                    {
                        blockType = "evade";
                        OnEvade?.Invoke();
                        PlayAudio(_evadeSound);
                    }
                }
                damage = 0;
            }
        }

        // Resolve fractional damage once so shield and health use the same hit value.
        int incomingDamage = (int)damage;
        if (Random.value < damage - incomingDamage) incomingDamage++;

        if (incomingDamage > 0)
            incomingDamage -= Stats.AbsorbDamage(incomingDamage);
        damage = incomingDamage;

        // Last Chance (Players: If killing hit would do more than x% health -> leave player at 1hp instead)
        if (IsPlayer())
        {
            if (damage >= Stats.Health && damage >= 0.25f * Stats.HealthMax.Value && Stats.Health > 1)
            {
                damage = Stats.Health - 1;
            }
        }

        float damagePercent = damage / Stats.HealthMax.Value;

        // Hit Stop
        if (damage > 0)
        {
            HitStop += 0.75f * damagePercent.Remap(0f, 0.25f, 0f, 1f);
        }

        // Hit Event
        //if(blockType != "dodge")
        OnWasHit?.Invoke(sourceSkillInstance);

        // Do damage
        Stats.SetHealth(Stats.Health - (int)damage, sourceSkillInstance?.Skill ?? sourceSkill);
        OnTakeDamage?.Invoke((int)damage);

        Sprite blockSprite = null;
        Color blockColor = Color.clear;
        if (blockType == "armor")
        {
            blockSprite = _armorSprite;
            blockColor = _spriteRend.color;
        }
        else if (blockType == "evade")
        {
            blockSprite = _evadeSprite;
            blockColor = _spriteRend.color;
        }

        ApplyElementalEffects(damagePercent, sourceSkillInstance, blockType);

        // Popup
        if (sourceSkillInstance != null)
        {
            var sourceSkillInstanceBody = sourceSkillInstance.GetComponent<Rigidbody2D>();
            var normalColor = GamePaletteManager.I.Palette.GetActorSkillColor(sourceSkillInstance.Skill);
            Color c = blockColor != Color.clear ? blockColor.Lerp(normalColor, 0.1f) : normalColor;
            Vector2 vel = sourceSkillInstanceBody?.linearVelocity ?? Vector2.zero;
            SpawnPopup(damage <= 0 ? null : -damage, blockSprite, c, 0.25f * vel, sourceSkillInstance.transform.position);
        }
        else if (actor != null)
        {
            if (actor.Faction != FactionType.None)
            {
                var palette = GamePaletteManager.I.Palette;
                var normalColor = (actor.Faction == FactionType.Player ? palette.PlayerColor : palette.EnemyColor);
                Color c = blockColor != Color.clear ? blockColor.Lerp(normalColor, 0.1f) : normalColor;
                Vector2 vel = 0.5f * actor.Body.linearVelocity + 0.5f * Body.linearVelocity;
                SpawnPopup(damage <= 0 ? null : -damage, blockSprite, c, vel, transform.position);
            }
        }
        else
        {
            var palette = GamePaletteManager.I.Palette;
            var normalColor = Faction == FactionType.Player ? palette.EnemyColor : palette.PlayerColor;
            Color c = blockColor != Color.clear ? blockColor.Lerp(normalColor, 0.1f) : normalColor;
            Vector2 vel = 0.5f * Body.linearVelocity;
            SpawnPopup(damage <= 0 ? null : -damage, blockSprite, c, vel, transform.position);
        }

        if (damage > 0 && isCrit)
        {
            Vector3 pos = ((Vector2)sourceSkillInstance.transform.position).Lerp(transform.position, 0.8f);
            AudioSpawner.PlayAudioWithRandPitch(_critSound, 0.2f, 1f, 1f, pos);
            GameObject spawnedCritObj = _critObject.PooledInstantiate(pos);
            spawnedCritObj.SetActive(true);

            if (sourceSkillInstance != null)
            {
                var palette = GamePaletteManager.I.Palette;
                var normalColor = GamePaletteManager.I.Palette.GetActorSkillColor(sourceSkillInstance.Skill);
                SymbolPopup2DManager.I.CreatePopup(pos, "Crit!", null, normalColor.Lerp(Color.yellow, 0.25f), 0.5f * Vector2.up);
            }
        }

        // Return
        return (int)damage;
    }

    internal void Kill()
    {

        Stats.Health = 0;
    }
    #endregion

    #region Combat Feedback
    void PlayAudio(AudioClip clip)
    {
        AudioSpawner.PlayAudioWithRandPitch(clip, 0.2f, 1f, 0.5f, transform.position);
    }

    void SpawnPopup(float? value, Sprite sprite, Color c, Vector2 vel, Vector2 pos)
    {
        // color
        string colorString = "#" + ColorUtility.ToHtmlStringRGB(c.Lerp(Color.white, 0.25f));// hitActor.Faction == Actor.FactionType.Player ? "#FF9900" : "#FFFFFF";

        // string
        string popupString = string.Empty;
        if (value != null)
        {
            string numString = value > 0 ? "+" : string.Empty;
            //numString += (int)(IsPlayer() ? value : value.Value.Abs());
            numString += (int)(value.Value.Abs());
            popupString = "<color=" + colorString + ">" + numString + "</color>";
        }

        // popup
        Vector3 popupPos = Vector2.Lerp(pos, transform.position, IsAlive ? 0.5f : 1f);
        popupPos += 0.25f * (Vector3)Random.insideUnitCircle;
        SymbolPopup2DManager.I.CreatePopup(popupPos, popupString, sprite, c, 0.5f * vel, IsAlive ? transform : null);
    }

    #endregion

    #region Rest
    public void Rest()
    {
        // Rest Factor ~ avg damage hits recovered
        // 0.4 ~ 2
        // 0.45 ~ 2.25
        // 0.5 ~ 2.5
        float restFactor = 0.5f; //0.4f // 0.3f; // 0.4f; // 0.375f; // Prototype was 0.25f
        int recovery = (int)(Stats.HealthMax.Value * restFactor);
        if (IsAlive)
        {
            Heal(recovery, null, this);
            return;
        }

        if (!IsPlayer()) return;
        Stats.Health = Mathf.Max(1, recovery);
        IsAlive = true;
        gameObject.SetActive(true);
        gameObject.SetCollidersEnabled2D(true);
    }

    public void DeepRest()
    {
        Stats.Health = (int)(Stats.HealthMax.Value * 2f);
    }

    #endregion

    #region Faction
    public bool IsPlayer()
    {
        return gameObject?.CompareTag("Player") ?? false;
    }

    public bool IsEnemyOf(Actor otherActor)
    {
        if (Faction == FactionType.None) return false;
        if (otherActor.Faction == FactionType.None) return false;
        if (otherActor.Faction == Faction) return false;

        return true;
    }

    #endregion

    #region Line of Sight
    public bool HasLineOfSightOf(Actor otherActor) => HasLineOfSightOf(otherActor.transform.position);
    public bool HasLineOfSightOf(Vector2 position)
    {
        if (CanSeeThroughWalls) return true;

        Vector2 dir = position - (Vector2)transform.position;
        float dist = dir.magnitude;
        bool prevQueriesHitTriggers = Physics2D.queriesHitTriggers;
        Physics2D.queriesHitTriggers = false;
        RaycastHit2D hit = Physics2D.Linecast(transform.position, (Vector2)transform.position + dir.normalized * dist, LayerMask.GetMask("Default"));
        Physics2D.queriesHitTriggers = prevQueriesHitTriggers;
        return !hit;
        /*
        RaycastHit2D[] hits = Physics2D.LinecastAll(transform.position, (Vector2)transform.position + dir.normalized * dist, LayerMask.GetMask("Default"));
        foreach (RaycastHit2D hit in hits)
        {
            bool isTrigger = hit.collider.isTrigger;
            Actor hitActor = hit.collider.GetComponentInParent<Actor>();
            bool isActor = hitActor != null;
            bool isSkill = hit.collider.GetComponentInParent<Skill>() != null;

            if (!isTrigger && !isActor && !isSkill)
            {
                return false;
            }
        }
        */

        return true;
    }

    #endregion

    #region Collision
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Tackle
        var hitActor = collision.gameObject.GetComponent<Actor>();
        if (hitActor == null) return;
        if (MoveController.IsDodging && !MoveController.IsBurrowing)
        {
            var vel = -collision.relativeVelocity.normalized;
            //hitActor.Body.AddDecayForce(vel, vel.magnitude);
            hitActor.MoveController.ApplyKnockback(1f);
            hitActor.Body.AddForce(2f * vel, ForceMode2D.Impulse);
            MoveController.MoveDir *= 0.5f;
        }
    }

    #endregion

    #region Container
    bool _inPortal;
    public void SetInPortal(bool inPortal)
    {
        this._inPortal = inPortal;
    }
    void ScaleUpdate()
    {
        float targetS = _initScale;
        if (_inPortal) targetS *= 0.5f;
        if (IsInUI) targetS *= 5f;

        float lerpS = Mathf.Lerp(transform.localScale.x, targetS, 12f * Time.deltaTime);
        transform.localScale = lerpS * Vector3.one;
    }
    #endregion
}
