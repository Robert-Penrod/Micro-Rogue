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
        UpdateLines();
    }

    protected virtual bool IsLineVisible(NodeButton child) => true;

    public void UpdateLines()
    {
        Children.RemoveAll(x => x == null || x == this);

        List<LineRenderer> lineRends = new();

        foreach (Transform child in transform)
        {
            if (child.TryGetComponent(out LineRenderer line))
                lineRends.Add(line);
        }

        for (int i = 0; i < Children.Count; i++)
        {
            NodeButton childNode = Children[i];
            childNode.Parent = this;

            LineRenderer lineRend;

            if (i < lineRends.Count)
            {
                lineRend = lineRends[i];
            }
            else
            {
                lineRend = new GameObject($"Line Rend {i}")
                    .AddComponent<LineRenderer>();

                lineRend.gameObject.AddComponent<LineCanvasAlpha>();
                lineRend.transform.SetParent(transform, false);
                lineRends.Add(lineRend);
            }

            lineRend.enabled = true;
            lineRend.sortingOrder = _lineSortingOrder;
            lineRend.transform.localPosition = Vector3.zero;
            lineRend.transform.localRotation = Quaternion.identity;
            lineRend.transform.localScale = Vector3.one;
            lineRend.widthMultiplier = _lineWidth;
            lineRend.sharedMaterial = Canvas.GetDefaultCanvasMaterial();
            lineRend.positionCount = 2;
            lineRend.useWorldSpace = false;

            Vector3 childLocalP =
                transform.InverseTransformPoint(childNode.transform.position);

            childLocalP.z = _lineZOffset;

            lineRend.SetPosition(0, Vector3.forward * _lineZOffset);
            lineRend.SetPosition(1, childLocalP);

            lineRend.startColor = LineColor;
            lineRend.endColor = childNode.LineColor;

            lineRend.gameObject.SetActive(
                !Application.isPlaying || IsLineVisible(childNode));
        }

        for (int i = lineRends.Count - 1; i >= Children.Count; i--)
        {
            GameObject lineObject = lineRends[i].gameObject;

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
    }
}