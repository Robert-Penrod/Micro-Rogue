using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SimpleButton))]
public class NodeButton : MonoBehaviour
{
    [Header("Link")]
    public bool IsRoot;
    [field: SerializeField] public NodeButton Parent { get; private set; }
    public List<NodeButton> Children = new();

    [Header("Lines")]
    [SerializeField] float _lineWidth = 0.15f;
    [SerializeField] float _lineZOffset = -50f;
    [SerializeField] int _lineSortingOrder = 2;
    [SerializeField] Color _lineColor = Color.white;

    List<LineRenderer> _lineRends = new();
    Vector3 _lastScale;

    public virtual Color LineColor => _lineColor;

    protected virtual void OnValidate()
    {
        Children.RemoveAll(x => x == null || x == this);

        Children.ForEach(child => child.Parent = this);

        this.DelayedInvoke(-1, () =>
        {
            if (this != null) UpdateLines();
        });
    }

    protected virtual void Start()
    {
        Random.InitState(transform.position.GetHashCode());
        transform.localPosition += 15f * (Vector3)Random.insideUnitCircle;
        transform.Rotate2D(2f * Random.Range(-1f, 1f));

        UpdateLines();
    }

    protected virtual void LateUpdate()
    {
        if (_lastScale == transform.localScale) return;
        UpdateLineScale();
    }

    void UpdateLineScale()
    {
        Vector3 scale = transform.localScale;
        Vector3 inverseScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        foreach (LineRenderer lineRend in _lineRends)
        {
            if (lineRend != null) lineRend.transform.localScale = inverseScale;
        }

        _lastScale = scale;
    }

    protected virtual bool IsLineVisible(NodeButton child)
    {
        return child.gameObject.activeInHierarchy;
    }

    public void UpdateLines()
    {
        Children.RemoveAll(x => x == null || x == this);

        _lineRends.Clear();

        foreach (Transform child in transform)
        {
            if (child.TryGetComponent(out LineRenderer line)) _lineRends.Add(line);
        }

        for (int i = 0; i < Children.Count; i++)
        {
            NodeButton childNode = Children[i];
            childNode.Parent = this;

            LineRenderer lineRend;

            if (i < _lineRends.Count)
            {
                lineRend = _lineRends[i];
            }
            else
            {
                lineRend = new GameObject($"Line Rend {i}").AddComponent<LineRenderer>();
                lineRend.gameObject.AddComponent<LineCanvasAlpha>();
                lineRend.transform.SetParent(transform, false);
                _lineRends.Add(lineRend);
            }

            lineRend.enabled = true;
            lineRend.sortingOrder = _lineSortingOrder;
            lineRend.transform.localPosition = Vector3.zero;
            lineRend.transform.localRotation = Quaternion.identity;
            lineRend.widthMultiplier = _lineWidth;
            lineRend.sharedMaterial = Canvas.GetDefaultCanvasMaterial();
            lineRend.positionCount = 2;
            lineRend.useWorldSpace = false;

            Vector3 scale = transform.localScale;
            lineRend.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            Vector3 childLocalP = lineRend.transform.InverseTransformPoint(childNode.transform.position);
            childLocalP.z = _lineZOffset;

            lineRend.SetPosition(0, Vector3.forward * _lineZOffset);
            lineRend.SetPosition(1, childLocalP);

            lineRend.startColor = LineColor;
            lineRend.endColor = childNode.LineColor;

            lineRend.gameObject.SetActive(!Application.isPlaying || IsLineVisible(childNode));
        }

        for (int i = _lineRends.Count - 1; i >= Children.Count; i--)
        {
            GameObject lineObject = _lineRends[i].gameObject;
            _lineRends.RemoveAt(i);

            if (Application.isPlaying)
            {
                lineObject.SetActive(false);
                Destroy(lineObject);
            }
            else
            {
                DestroyImmediate(lineObject);
            }
        }

        _lastScale = transform.localScale;
    }
}