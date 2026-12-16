using UnityEngine;

[RequireComponent(typeof(SimpleButton))]
public class SB_BasicAnimator : MonoBehaviour
{
    [SerializeField] float _lerpSpeed = 12f;

    [Header("Size")]
    [SerializeField] float _baseSizeMult = 1.1f;
    [SerializeField] float _selectSizeMult = 1f;
    [SerializeField] float _pressSizeMult = 1f;
    [SerializeField] float _hoverSizeMult = 1f;

    [Header("Submit Pulse")]
    [SerializeField] float _submitPulseStrength = 0.5f;
    [SerializeField] float _submitPulseDecay = 8f;
    [SerializeField] float _submitSizeMult = 1.5f;

    float _submitTick;
    float _submitPulseLerp;

    SimpleButton _simpleButton;

    private void Awake()
    {
        _simpleButton = GetComponent<SimpleButton>();
        _simpleButton.OnSubmit += OnSubmit;
    }

    private void OnDestroy()
    {
        _simpleButton.OnSubmit -= OnSubmit;
    }

    private void OnSubmit()
    {
        _submitTick += _submitPulseStrength;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // Submit Pulse
        {
            _submitTick = Mathf.Max(0f, _submitTick - _submitPulseDecay * dt * _submitTick);
            _submitPulseLerp = _submitPulseLerp.Lerp(_submitTick, 500f * dt);
        }

        // Scale
        {
            float targetScale = 1f;
            if (_simpleButton.IsHovered) targetScale *= _baseSizeMult * _hoverSizeMult;
            if (_simpleButton.IsSelected) targetScale *= _baseSizeMult * _selectSizeMult;
            targetScale *= _simpleButton.PressPercent.RemapPercent(1f, _baseSizeMult * _pressSizeMult, false);
            targetScale *= _submitPulseLerp.RemapPercent(1f, _submitSizeMult, false).ClampMin(0f);
            float lerp = _lerpSpeed;
            lerp *= targetScale > transform.localScale.x ? 2f : 1f;
            transform.localScale = transform.localScale.Lerp(Vector3.one * targetScale, lerp * dt);
        }
    }
}