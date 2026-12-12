using UnityEngine;

// Ширина вікна не більша за максимальну і не ширша за екран з відступами (max-width з CSS прототипу)
[RequireComponent(typeof(RectTransform))]
public class MaxWidthFitter : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _maxWidth = 360f;
    [SerializeField, Min(0f)] private float _margin = 16f;

    private RectTransform _rectTransform;
    private RectTransform _parent;
    private float _parentWidth = -1f;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _parent = _rectTransform.parent as RectTransform;
        if (_parent == null) Debug.LogError($"{name}: батьківський об'єкт без RectTransform", this);
    }

    private void Update()
    {
        if (_parent == null) return;

        float parentWidth = _parent.rect.width;
        if (Mathf.Approximately(parentWidth, _parentWidth)) return;

        _parentWidth = parentWidth;
        float width = Mathf.Min(_maxWidth, parentWidth - _margin * 2f);
        _rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(0f, width));
    }
}
