using UnityEngine;
using UnityEngine.UI;

// Хедер на вузькому екрані: якщо ліва група, центр і кнопки не влазять у ширину,
// усі три однаково зменшуються (текст, цифри, кнопки), щоб не налазили одна на одну
[RequireComponent(typeof(RectTransform))]
public class HeaderFitter : MonoBehaviour
{
    [Tooltip("Зліва (очки); масштабується відносно свого pivot")]
    [SerializeField] private RectTransform _left;
    [Tooltip("По центру (рівень, таймер)")]
    [SerializeField] private RectTransform _center;
    [Tooltip("Справа (кнопки)")]
    [SerializeField] private RectTransform _right;

    [Tooltip("Відступ груп від країв хедера")]
    [SerializeField, Min(0f)] private float _padding = 16f;
    [Tooltip("Найменший проміжок між центром і боковими групами")]
    [SerializeField, Min(0f)] private float _gap = 12f;

    private RectTransform _rectTransform;
    private float _appliedScale = -1f;

    private void Awake()
    {
        _rectTransform = (RectTransform)transform;
        if (_left == null || _center == null || _right == null)
            Debug.LogError($"{name}: не задано групи хедера", this);
    }

    // LateUpdate — після розкладки, коли бажані ширини текстів уже пораховані
    private void LateUpdate()
    {
        if (_left == null || _center == null || _right == null) return;

        float scale = Mathf.Min(1f, _rectTransform.rect.width / RequiredWidth());
        if (Mathf.Approximately(scale, _appliedScale)) return;

        _appliedScale = scale;
        Vector3 groupScale = new Vector3(scale, scale, 1f);
        _left.localScale = groupScale;
        _center.localScale = groupScale;
        _right.localScale = groupScale;
    }

    // Центр стоїть посередині, тому з обох боків потрібне місце під ширшу з бокових груп
    private float RequiredWidth()
    {
        float side = Mathf.Max(LayoutUtility.GetPreferredWidth(_left), LayoutUtility.GetPreferredWidth(_right));
        float required = LayoutUtility.GetPreferredWidth(_center) + (side + _padding + _gap) * 2f;
        return Mathf.Max(1f, required);
    }
}
