using ManaSprite.EasyPooling;
using UnityEngine;

public class SIE_S_Telegraph : SIE, IPoolable
{
    [Header("Config")]
    [SerializeField] Transform _passiveTransform;
    [SerializeField] bool _isHeld = true;
    [SerializeField] Transform _passiveLerpTransform;

    public bool ScaleOverLifetime = false;

    float _size => _skillInstance.Skill.Stats.Size.Value;
    float _telegraphTime => _skillInstance.Skill.TelegraphTime;

    ColorController _colorController;

    MomentumTrackerEquipmentAnimator _momentumEquipAnim;

    Vector3 _initScale;

    protected override void Awake()
    {
        _initScale = transform.lossyScale;
        base.Awake();
        _colorController = GetComponentInParent<ColorController>();

        if (_isHeld)
        {
            _momentumEquipAnim = gameObject.GetOrAddComponent<MomentumTrackerEquipmentAnimator>();
            _skillInstance.OnActivated += () =>
            {
                if (_momentumEquipAnim != null) _momentumEquipAnim.enabled = false;
            };
        }
    }

    public void Initialize()
    {
        _skillInstance.StartPercent = 0f;
        transform.localScale = Vector3.zero;

        if (_isHeld)
        {
            _momentumEquipAnim.enabled = true;
            float z = transform.position.z;
            var skill = _skillInstance.Skill;
            var actor = skill.GetComponentInParent<Actor>();
            transform.SetParent(_skillInstance.ParentBody.transform, true);

            transform.localPosition = Vector3.zero;// 0.35f * (Vector3)Random.insideUnitCircle;

            transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        }
        else
        {
            //transform.localPosition += 0.35f * (Vector3)Random.insideUnitCircle;
            //transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        if (_passiveLerpTransform != null)
        {
            _passiveLerpTransform.transform.position = _passiveTransform.position;
            _passiveLerpTransform.rotation = _passiveTransform.rotation;
        }
    }


    private void Update()
    {
        if (_passiveLerpTransform != null && _passiveTransform != null)
        {
            _passiveLerpTransform.transform.localPosition = _passiveLerpTransform.transform.localPosition.Lerp(Vector2.zero, 3f * Time.deltaTime);
            float lerpAngle = _passiveLerpTransform.localRotation.eulerAngles.z.LerpAngle(0f, 3f * Time.deltaTime);
            _passiveLerpTransform.localRotation = Quaternion.Euler(0f, 0f, lerpAngle);
        }

        if (ScaleOverLifetime)
        {
            if (_skillInstance.State != SkillInstance.SkillInstanceState.End)
            {
                float targetSize = _size;
                float startPointSize = 0.25f;
                float midpointSize = 0.5f;
                if (_skillInstance.State == SkillInstance.SkillInstanceState.Start)
                {
                    targetSize = _skillInstance.StartPercent.RemapPercent(0f, startPointSize);
                }
                else
                {
                    targetSize = _skillInstance.ActivePercent.Remap(0f, 0.5f, 1f, startPointSize, 1f, midpointSize);
                    if (_skillInstance.ActivePercent >= 1f)
                    {
                        targetSize *= _skillInstance.EndPercent.RemapPercent(1f, 0.25f);
                    }
                }
                transform.SetLossyScale(_initScale * targetSize);
            }
        }


        if (_skillInstance.State != SkillInstance.SkillInstanceState.Start) return;

        if (_skillInstance.Skill == null) _skillInstance.State = SkillInstance.SkillInstanceState.End;

        // Tick
        float startPercentMult = _skillInstance.Skill.Actor.MoveController.IsDodging ? 0f : 1f;
        startPercentMult *= _skillInstance.Skill.Actor.FrostSlowMult;
        startPercentMult *= _skillInstance.Skill.Actor.IsParalyzed ? 0f : 1f;
        var rateStat = _skillInstance.Skill.Stats.Rate;
        var speedStat = _skillInstance.Skill.Stats.Speed;
        startPercentMult *= rateStat.Value.Remap(rateStat.BaseValue, 2f * rateStat.BaseValue, 1f, 2f);
        startPercentMult *= speedStat.Value.Remap(speedStat.BaseValue, 2f * speedStat.BaseValue, 1f, 2f);
        _skillInstance.StartPercent += startPercentMult * (Time.deltaTime / _telegraphTime);

        // Alpha
        float alphaPercent = Mathf.Pow(_skillInstance.StartPercent.Remap(0f, 0.5f, 0f, 1f), 1f);
        float alpha = alphaPercent;
        alpha *= _skillInstance.StartPercent.Remap(0.9f, 1f, 0.9f, 1f);
        _colorController.SetAlpha(0.9f * Constants.SkillStats.BaseAlpha * alpha);

        // Scale
        /*
        if (ScaleOverLifetime)
        {
            Debug.Log("ActivePercent: " + _skillInstance.ActivePercent);
            Debug.Log("ActivePercentRemap: " + _skillInstance.ActivePercent.Remap(0f, 0.5f, 1f, 0f, _size, 0f));
            Debug.Log("Size: " + _size);
            Debug.Log("InitScale: " + _initScale);
            transform.SetLossyScale(_initScale * _skillInstance.ActivePercent.Remap(0f, 0.5f, 1f, 0f, _size, 0f));
        }
        */
        if(!ScaleOverLifetime)
        {
            transform.SetLossyScale(_initScale * _skillInstance.StartPercent.RemapPercent(0f, _size));
        }
        //transform.localScale = _initScale * _skillInstance.StartPercent.RemapPercent(0f, _size);

        // Next
        if (_skillInstance.StartPercent >= 1) _skillInstance.State++;
    }
}
