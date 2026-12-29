using UnityEngine;
using UnityEngine.UI;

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

    Color _baseColor;
    Color _lastAppliedColor;

    float _submitTick;
    float _submitPulseLerp;

    public float RestScale { get; set; } = 1f;

    SimpleButton _simpleButton;

    private void Awake()
    {
        _simpleButton = GetComponent<SimpleButton>();
        _simpleButton.OnSubmit += OnSubmit;
        if (_simpleButton.BG) _baseColor = _lastAppliedColor = _simpleButton.BG.color;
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
            float targetScale = RestScale;
            if (_simpleButton.IsHovered) targetScale *= _baseSizeMult * _hoverSizeMult;
            if (_simpleButton.IsSelected) targetScale *= _baseSizeMult * _selectSizeMult;
            targetScale *= _simpleButton.PressPercent.RemapPercent(1f, _baseSizeMult * _pressSizeMult, false);
            targetScale *= _submitPulseLerp.RemapPercent(1f, _submitSizeMult, false).ClampMin(0f);
            float lerp = _lerpSpeed;
            lerp *= targetScale > transform.localScale.x ? 2f : 1f;
            transform.localScale = transform.localScale.Lerp(Vector3.one * targetScale, lerp * dt);
        }

        var bg = _simpleButton.BG;
        if (!bg) return;

        // A card can receive a new skill color while hovered or selected.
        // Only external writes should change the resting color.
        if (bg.color != _lastAppliedColor) _baseColor = bg.color;

        float colorMult = 1f;
        if (_simpleButton.IsHovered) colorMult *= 1.125f;
        if (_simpleButton.IsSelected) colorMult *= 1.25f;
        colorMult *= 1f + 0.25f * _submitTick;

        Color targetColor = _baseColor;
        if (colorMult > 1f)
        {
            Color.RGBToHSV(_baseColor, out float h, out float s, out float v);
            targetColor = Color.HSVToRGB(h, Mathf.Clamp01(colorMult * s), Mathf.Clamp01(colorMult * v));
            targetColor.a = _baseColor.a;
        }
        _lastAppliedColor = Color.Lerp(bg.color, targetColor, _lerpSpeed * dt);
        bg.color = _lastAppliedColor;
    }
}
