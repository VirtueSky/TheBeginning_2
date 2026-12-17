using System;
using System.Collections.Generic;
using System.Threading;

namespace VirtueSky.Pattern
{
    /// <summary>
    /// Static event hub sử dụng Observer Pattern với type safety và IDisposable pattern.
    /// Hỗ trợ subscribe/publish events với hoặc không có parameter.
    /// Key là enum <see cref="EventName"/> - zero allocation khi Raise/AddListener/RemoveListener.
    /// </summary>
    public static partial class EventHub
    {
        /// <summary>
        /// Comparer riêng cho EventName để đảm bảo không boxing enum khi tra dictionary
        /// (an toàn trên mọi phiên bản Unity / Mono / IL2CPP).
        /// </summary>
        private sealed class EventNameComparer : IEqualityComparer<EventName>
        {
            public bool Equals(EventName x, EventName y) => x == y;
            public int GetHashCode(EventName obj) => (int)obj;
        }

        /// <summary>
        /// Dictionary lưu trữ tất cả events với key là EventName và value là delegate.
        /// Sử dụng một dictionary duy nhất để quản lý cả Action và Action<T>.
        /// </summary>
        private static readonly Dictionary<EventName, Delegate> eventDictionary =
            new Dictionary<EventName, Delegate>(new EventNameComparer());

        /// <summary>
        /// Clear tất cả subscriptions trong event hub.
        /// Removes tất cả events và handlers khỏi dictionary.
        /// </summary>
        /// <remarks>
        /// Sử dụng method này khi cần reset toàn bộ event system,
        /// ví dụ khi chuyển scene hoặc kết thúc game.
        /// </remarks>
        /// <example>
        /// EventHub.Clear(); // Remove all events
        /// </example>
        public static void Clear()
        {
            eventDictionary.Clear();
        }

        /// <summary>
        /// Clear tất cả subscriptions của một event cụ thể.
        /// Remove event key và tất cả handlers của nó khỏi dictionary.
        /// </summary>
        /// <param name="eventName">Event cần clear</param>
        /// <remarks>
        /// Method này safe khi gọi với key không tồn tại (không throw exception).
        /// </remarks>
        /// <example>
        /// EventName.CurrentLevelChanged.Clear(); // Remove specific event
        /// </example>
        public static void Clear(this EventName eventName)
        {
            eventDictionary.Remove(eventName);
        }

        /// <summary>
        /// Sealed class implement IDisposable pattern cho subscription không có parameter.
        /// Đảm bảo Dispose() là idempotent (gọi nhiều lần vẫn safe).
        /// </summary>
        private sealed class Subscription : IDisposable
        {
            // Handler được lưu để có thể unsubscribe sau
            private Action handler;

            // Event key để biết unsubscribe từ event nào
            private readonly EventName key;

            public Subscription(EventName key, Action handler)
            {
                this.key = key;
                this.handler = handler;
            }

            /// <summary>
            /// Dispose unsubscribe handler khỏi event.
            /// Interlocked.Exchange đảm bảo thread-safe và idempotent (chỉ unsubscribe một lần).
            /// </summary>
            public void Dispose()
            {
                var handlerToRemove = Interlocked.Exchange(ref handler, null);
                if (handlerToRemove != null)
                {
                    RemoveListener(key, handlerToRemove);
                }
            }
        }

        /// <summary>
        /// Sealed class implement IDisposable pattern cho subscription có parameter.
        /// Đảm bảo Dispose() là idempotent (gọi nhiều lần vẫn safe).
        /// </summary>
        private sealed class Subscription<T> : IDisposable
        {
            // Handler được lưu để có thể unsubscribe sau
            private Action<T> handler;

            // Event key để biết unsubscribe từ event nào
            private readonly EventName key;

            public Subscription(EventName key, Action<T> handler)
            {
                this.key = key;
                this.handler = handler;
            }

            /// <summary>
            /// Dispose unsubscribe handler khỏi event.
            /// Interlocked.Exchange đảm bảo thread-safe và idempotent (chỉ unsubscribe một lần).
            /// </summary>
            public void Dispose()
            {
                var handlerToRemove = Interlocked.Exchange(ref handler, null);
                if (handlerToRemove != null)
                {
                    RemoveListener(key, handlerToRemove);
                }
            }
        }
    }
}
