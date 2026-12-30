using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Một dòng trên bảng xếp hạng. Hướng dẫn: Docs/Leaderboard.md</summary>
    public sealed class LeaderboardElementView : MonoBehaviour
    {
        [Header("Nền dòng")] [SerializeField] private Image row;
        [SerializeField] private Sprite rowNormal;
        [SerializeField] private Sprite rowMe;

        [Tooltip("Theo thứ tự hạng 1, 2, 3...")] [SerializeField]
        private List<Sprite> topRows = new List<Sprite>();

        [Header("Huy chương")] [SerializeField] private Image medal;

        [Tooltip("Theo thứ tự hạng 1, 2, 3...")] [SerializeField]
        private List<Sprite> topMedals = new List<Sprite>();

        [Header("Nội dung")] [SerializeField] private TextMeshProUGUI txtRank;
        [SerializeField] private TextMeshProUGUI txtUserName;
        [SerializeField] private TextMeshProUGUI txtScore;

        /// <param name="rank">Hạng hiển thị, bắt đầu từ 1</param>
        /// <param name="userName">Tên người chơi, đã bỏ phần #1234</param>
        /// <param name="score">Điểm</param>
        /// <param name="self">Dòng của chính người chơi: dùng nền riêng, vẫn giữ huy chương nếu lọt top</param>
        public void Init(int rank, string userName, int score, bool self)
        {
            txtRank.text = $"{rank}";
            txtUserName.text = userName;
            txtScore.text = $"{score}";

            row.sprite = self ? rowMe : rank <= topRows.Count ? topRows[rank - 1] : rowNormal;
            medal.gameObject.SetActive(rank <= topMedals.Count);
            if (rank <= topMedals.Count) medal.sprite = topMedals[rank - 1];
        }
    }
}
