using UnityEngine;

// Розтягує об'єкт на безпечну зону екрана, щоб UI не залазив під виріз і заокруглення
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private RectTransform _rectTransform;
    private Rect _appliedArea;
    private Vector2Int _appliedScreen;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        Apply();
    }

    // Безпечна зона змінюється при повороті екрана й зміні розміру вікна
    private void Update()
    {
        if (Screen.safeArea != _appliedArea || Screen.width != _appliedScreen.x || Screen.height != _appliedScreen.y)
            Apply();
    }

    private void Apply()
    {
        _appliedArea = Screen.safeArea;
        _appliedScreen = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;

        _rectTransform.anchorMin = new Vector2(_appliedArea.xMin / Screen.width, _appliedArea.yMin / Screen.height);
        _rectTransform.anchorMax = new Vector2(_appliedArea.xMax / Screen.width, _appliedArea.yMax / Screen.height);
        _rectTransform.offsetMin = Vector2.zero;
        _rectTransform.offsetMax = Vector2.zero;
    }
}
