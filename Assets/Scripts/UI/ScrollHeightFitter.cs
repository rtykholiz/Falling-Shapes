using UnityEngine;
using UnityEngine.UI;

// Висота області прокрутки — під вміст, але вікно не вище за екран з відступами (max-height + overflow-y: auto у прототипі)
[RequireComponent(typeof(LayoutElement))]
public class ScrollHeightFitter : MonoBehaviour
{
    [Tooltip("Те, що гортається: його бажана висота")]
    [SerializeField] private RectTransform _content;

    [Tooltip("Вікно, в якому лежить прокрутка разом з іншими елементами")]
    [SerializeField] private RectTransform _window;

    [Tooltip("Межі, у які має вміститися вікно (зазвичай увесь екран)")]
    [SerializeField] private RectTransform _bounds;

    [SerializeField, Min(0f)] private float _margin = 16f;

    private RectTransform _rectTransform;
    private LayoutElement _layoutElement;

    private void Awake()
    {
        _rectTransform = (RectTransform)transform;
        _layoutElement = GetComponent<LayoutElement>();
        if (_content == null || _window == null || _bounds == null)
            Debug.LogError($"{name}: не задано вміст, вікно або межі", this);
    }

    private void LateUpdate()
    {
        if (_content == null || _window == null || _bounds == null) return;

        float height = Mathf.Min(LayoutUtility.GetPreferredHeight(_content), AvailableHeight());
        if (Mathf.Approximately(height, _layoutElement.preferredHeight)) return;

        _layoutElement.preferredHeight = height;
    }

    // Скільки лишається після заголовка, кнопок і відступів вікна
    private float AvailableHeight()
    {
        float otherHeight = _window.rect.height - _rectTransform.rect.height;
        return Mathf.Max(0f, _bounds.rect.height - _margin * 2f - otherHeight);
    }
}
