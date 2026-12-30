using System.Collections.Generic;
using UnityEngine;

/// <summary>Config live event nằm trong build. Remote Config live_event_config có nội dung thì được ưu tiên.</summary>
[CreateAssetMenu(fileName = "LiveEventConfig", menuName = "Config/LiveEventConfig")]
public class LiveEventConfig : ScriptableObject
{
    [SerializeField] private TextAsset json;
    [SerializeField] private Sprite coinIcon;

    [Tooltip("Coin bù khi thưởng skin mà người chơi đã có skin đó")] [SerializeField]
    private int ownedSkinCoin = 1000;

    [Tooltip("Tự động lấy từ Config/LiveEventThemes, không cần kéo tay. Phần tử đầu tiên được dùng khi JSON ghi theme không có trong build")] [SerializeField]
    private List<LiveEventTheme> themes = new List<LiveEventTheme>();

    public string Json => json.text;
    public Sprite CoinIcon => coinIcon;
    public int OwnedSkinCoin => ownedSkinCoin;

    public bool HasTheme(string id) => themes.Exists(theme => theme != null && theme.name == id);

    public LiveEventTheme GetTheme(string id)
    {
        LiveEventTheme theme = themes.Find(t => t != null && t.name == id);
        return theme != null ? theme : themes[0];
    }

#if UNITY_EDITOR
    public void SetThemes(List<LiveEventTheme> value)
    {
        themes = value;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
