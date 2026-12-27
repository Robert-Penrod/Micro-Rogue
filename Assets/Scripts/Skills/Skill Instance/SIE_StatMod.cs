using ManaSprite.EasyPooling;
using System.Collections.Generic;
using UnityEngine;

public class SIE_StatMod : SIE, IPoolable
{
    [SerializeField] SpriteRenderer _icon;
    public List<UpgradeMod> EffectMods;

    ActorSkillSystem _effectOwner;

    void OnDisable()
    {
        ClearIndicator();
    }

    void ClearIndicator()
    {
        if (_effectOwner) _effectOwner.ClearCombatEffect(this);
        _effectOwner = null;
    }

    private void OnDestroy()
    {
        UpgradeMod.RemoveModList(EffectMods, _skillInstance);
    }

    public void Initialize()
    {
        ClearIndicator();
        transform.SetParent(_skillInstance.Skill.Actor.transform);
        transform.localPosition = Vector3.zero;
        _icon.transform.localPosition = Vector3.zero + Vector3.forward * _icon.transform.localPosition.z;
        _icon.color = _icon.color.Alpha(0f);
    }

    private void Update()
    {
        if (_skillInstance.StartPercent < 1f)
        {
            _skillInstance.StartPercent += Time.deltaTime / 1f;
            _icon.transform.position += 1f * Vector3.up * Time.deltaTime;
            float alphaTarget = _skillInstance.StartPercent < 0.5f? 1f : 0f;
            _icon.color = _icon.color.Alpha(_icon.color.a.Lerp(alphaTarget, 12f * Time.deltaTime));
        }
        else if(_skillInstance.ActivePercent < 1f)
        {
            float duration = _skillInstance.Skill.Stats.Duration.Value;
            _skillInstance.ActivePercent += duration <= 0 ? 1f : (Time.deltaTime / duration);
            
            if(_skillInstance.State != SkillInstance.SkillInstanceState.Activated)
            {
                UpgradeMod.ApplyModList(EffectMods, _skillInstance);
                _skillInstance.State = SkillInstance.SkillInstanceState.Activated;
            }
            if (isActiveAndEnabled && _skillInstance.State == SkillInstance.SkillInstanceState.Activated)
            {
                _effectOwner = _skillInstance.Skill.Actor.SkillSystem;
                _effectOwner.SetCombatEffect(this, _skillInstance.Skill, 1f - _skillInstance.ActivePercent);
            }
        }
        else if (_skillInstance.EndPercent < 1f)
        {
            if (_skillInstance.State != SkillInstance.SkillInstanceState.End)
            {
                ClearIndicator();
                UpgradeMod.RemoveModList(EffectMods, _skillInstance);
                _skillInstance.State = SkillInstance.SkillInstanceState.End;
            }
        }
    }
}
