using ManaSprite.EasyPooling;
using UnityEngine;

public class SIE_SA_Scaler : SIE, IPoolable
{
    [SerializeField] Transform _scaleTransform;

    float _targetSize = 0f;

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        _targetSize = 0f;
    }

    private void Update()
    {
        switch(_skillInstance.State)
        {
            case SkillInstance.SkillInstanceState.Start:
                _targetSize = 0f;
                break;
            case SkillInstance.SkillInstanceState.Activated:
                _targetSize = _skillInstance.ActivePercent.Remap(0f, 0.5f, 1f, 0f, 1f, 0f);
                break;
            case SkillInstance.SkillInstanceState.End:
                break;
        };

        _scaleTransform.localScale = (_targetSize * Vector3.one).SetZ(1f);
    }
}
