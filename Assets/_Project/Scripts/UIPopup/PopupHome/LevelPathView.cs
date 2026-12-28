using System;
using System.Collections.Generic;
using Base.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    public enum LevelDifficulty
    {
        Normal,
        Hard,
        VeryHard
    }

    /// <summary>
    /// Vertical level path on home. Node 0 is the current level, next nodes are the upcoming levels.
    /// </summary>
    public class LevelPathView : MonoBehaviour
    {
        [Serializable]
        public class Node
        {
            public Image badge;
            public TextMeshProUGUI levelText;
            public Image tag;
            public TextMeshProUGUI tagText;
        }

        [SerializeField] private List<Node> nodes = new List<Node>();
        [SerializeField] private Sprite badgeNormal;
        [SerializeField] private Sprite badgeHard;
        [SerializeField] private Sprite badgeVeryHard;
        [SerializeField] private Sprite tagHard;
        [SerializeField] private Sprite tagVeryHard;

        [Tooltip("Every N levels is Hard (0 = never)")] [SerializeField]
        private int hardEvery = 5;

        [Tooltip("Every N levels is Very Hard, has priority over Hard (0 = never)")] [SerializeField]
        private int veryHardEvery = 10;

        private void OnEnable()
        {
            Setup(UserData.CurrentLevel);
        }

        public void Setup(int currentLevel)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                SetupNode(nodes[i], currentLevel + i);
            }
        }

        public LevelDifficulty GetDifficulty(int level)
        {
            if (veryHardEvery > 0 && level % veryHardEvery == 0) return LevelDifficulty.VeryHard;
            if (hardEvery > 0 && level % hardEvery == 0) return LevelDifficulty.Hard;
            return LevelDifficulty.Normal;
        }

        private void SetupNode(Node node, int level)
        {
            var difficulty = GetDifficulty(level);
            node.levelText.text = level.ToString();
            node.badge.sprite = difficulty == LevelDifficulty.VeryHard ? badgeVeryHard :
                difficulty == LevelDifficulty.Hard ? badgeHard : badgeNormal;
            node.badge.SetNativeSize();

            node.tag.gameObject.SetActive(difficulty != LevelDifficulty.Normal);
            if (difficulty == LevelDifficulty.Normal) return;
            node.tag.sprite = difficulty == LevelDifficulty.VeryHard ? tagVeryHard : tagHard;
            node.tag.SetNativeSize();
            node.tagText.text = difficulty == LevelDifficulty.VeryHard ? "Very Hard" : "Hard";
        }
    }
}
