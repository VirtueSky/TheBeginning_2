using System.Collections.Generic;
using Base.Services;
using Base.ShopSystem;
using UnityEngine;

/// <summary>
/// Gom các asset của shop. Danh sách icon tự cập nhật khi thêm/xoá ảnh, xem ShopAssetPostprocessor.
/// </summary>
[CreateAssetMenu(fileName = "ShopConfig", menuName = "Config/ShopConfig")]
public class ShopConfig : ScriptableObject
{
    [SerializeField] private TextAsset csv;
    [SerializeField] private RewardAdWrapper rewardAd;

    [Tooltip("Tự động lấy từ Sprites/UI/Shop/Items, không cần kéo tay")] [SerializeField]
    private List<Sprite> icons = new List<Sprite>();

    public RewardAdWrapper RewardAd => rewardAd;

    /// <summary>Đọc CSV, gắn icon theo tên file = id và log mọi lỗi tìm thấy.</summary>
    public List<ShopItem> LoadItems()
    {
        var errors = new List<string>();
        List<ShopItem> items = ShopCsvParser.Parse(csv.text, errors);
        foreach (ShopItem item in items)
        {
            item.Icon = icons.Find(icon => icon != null && icon.name == item.Id);
            if (item.Icon == null) errors.Add($"'{item.Id}' chưa có ảnh {item.Id}.png");
        }

        foreach (string error in errors) Debug.LogError($"[Shop] {csv.name}.csv - {error}", csv);
        return items;
    }

#if UNITY_EDITOR
    public void SetIcons(List<Sprite> value)
    {
        icons = value;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
