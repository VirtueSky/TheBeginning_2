using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bộ ảnh của một event. Tên file asset chính là giá trị theme trong JSON.
/// Ảnh nào để trống thì giữ ảnh có sẵn trong prefab.
/// </summary>
[CreateAssetMenu(fileName = "theme", menuName = "Config/LiveEventTheme")]
public class LiveEventTheme : ScriptableObject
{
    [SerializeField] private Sprite homeIcon;
    [SerializeField] private Sprite popupBackground;
    [SerializeField] private Sprite popupTitle;

    [Tooltip("Hình tượng trưng cho thứ đang được đếm")] [SerializeField]
    private Sprite progressIcon;

    public Sprite HomeIcon => homeIcon;
    public Sprite PopupBackground => popupBackground;
    public Sprite PopupTitle => popupTitle;
    public Sprite ProgressIcon => progressIcon;

    public static void Apply(Image image, Sprite sprite)
    {
        if (sprite != null) image.sprite = sprite;
    }
}
