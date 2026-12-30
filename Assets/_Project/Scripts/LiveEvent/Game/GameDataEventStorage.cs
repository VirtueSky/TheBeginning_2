using VirtueSky.DataStorage;

namespace Base.LiveEventSystem
{
    /// <summary>Lưu live event chung file với dữ liệu game, nên tiến độ và coin luôn khớp nhau.</summary>
    public class GameDataEventStorage : ILiveEventStorage
    {
        public string Get(string key) => GameData.Get<string>(key);
        public void Set(string key, string value) => GameData.Set(key, value);
        public void Delete(string key) => GameData.DeleteKey(key);
        public void Save() => GameData.Save();
    }
}
