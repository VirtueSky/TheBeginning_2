using System;
using System.Collections.Generic;
using System.Linq;

namespace Base.LiveEventSystem
{
    /// <summary>Đọc ghi các lần chạy đã tham gia. Mỗi lần chạy một key, kèm một key chứa danh sách.</summary>
    internal class EventStore
    {
        private const string IndexKey = "LIVE_EVENT_INDEX";
        private const string RecordKey = "LIVE_EVENT_";

        private readonly ILiveEventStorage storage;
        private readonly Dictionary<string, EventRecord> records = new Dictionary<string, EventRecord>();

        public EventStore(ILiveEventStorage storage, Action<string> logError)
        {
            this.storage = storage;
            string index = storage.Get(IndexKey);
            if (string.IsNullOrEmpty(index)) return;
            foreach (string id in index.Split('\n'))
            {
                try
                {
                    records[id] = EventJson.To<EventRecord>(EventJson.Parse(storage.Get(RecordKey + id)));
                }
                catch (Exception e)
                {
                    logError($"Không đọc được dữ liệu '{id}': {e.Message}");
                }
            }
        }

        public List<EventRecord> All => records.Values.ToList();

        public bool Contains(string instanceId) => records.ContainsKey(instanceId);

        /// <summary>Đang tham gia một lần chạy chưa kết thúc của event này.</summary>
        public bool HasRunning(string eventId) => records.Values.Any(r => r.EventId == eventId && !r.Ended);

        public void Write(EventRecord record)
        {
            bool added = !records.ContainsKey(record.InstanceId);
            records[record.InstanceId] = record;
            storage.Set(RecordKey + record.InstanceId, EventJson.ToText(record));
            if (added) WriteIndex();
        }

        public void Delete(EventRecord record)
        {
            records.Remove(record.InstanceId);
            storage.Delete(RecordKey + record.InstanceId);
            WriteIndex();
        }

        /// <summary>Xoá sạch dữ liệu event trong storage.</summary>
        public static void Clear(ILiveEventStorage storage)
        {
            string index = storage.Get(IndexKey);
            if (!string.IsNullOrEmpty(index))
            {
                foreach (string id in index.Split('\n')) storage.Delete(RecordKey + id);
            }

            storage.Delete(IndexKey);
        }

        public void Flush() => storage.Save();

        private void WriteIndex() => storage.Set(IndexKey, string.Join("\n", records.Keys));
    }
}
