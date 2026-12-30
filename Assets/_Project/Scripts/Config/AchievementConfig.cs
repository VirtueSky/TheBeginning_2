using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gom các asset và thông số của thành tựu.
/// Danh sách icon tự cập nhật khi thêm/xoá ảnh, xem AchievementAssetPostprocessor.
/// </summary>
[CreateAssetMenu(fileName = "AchievementConfig", menuName = "Config/AchievementConfig")]
public class AchievementConfig : ScriptableObject
{
    [SerializeField] private TextAsset csv;

    [Tooltip("Coin bù khi thưởng skin mà người chơi đã có skin đó")] [SerializeField]
    private int ownedSkinCoin = 1000;

    [Tooltip("Tự động lấy từ Sprites/UI/Achievement/Groups, không cần kéo tay")] [SerializeField]
    private List<Sprite> icons = new List<Sprite>();

    public string Csv => csv.text;
    public int OwnedSkinCoin => ownedSkinCoin;

    /// <summary>Icon của group, theo tên file ic_[group]. Null nếu chưa có ảnh.</summary>
    public Sprite GetIcon(string group) => icons.Find(icon => icon != null && icon.name == $"ic_{group}");

#if UNITY_EDITOR
    public void SetIcons(List<Sprite> value)
    {
        icons = value;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
