using System;

namespace VirtueSky.Pattern
{
    public static partial class EventHub
    {
        /// <summary>
        /// Subscribe vào event không có parameter.
        /// </summary>
        /// <param name="eventName">Event cần subscribe</param>
        /// <param name="handler">Action handler sẽ được gọi khi event được raise</param>
        /// <returns>IDisposable handle để unsubscribe. Gọi Dispose() để hủy subscription</returns>
        /// <exception cref="ArgumentNullException">Khi handler là null</exception>
        /// <exception cref="InvalidOperationException">Khi event đã được đăng ký với type khác (ví dụ Action&lt;T&gt;)</exception>
        /// <example>
        /// var subscription = EventName.PopupHomeShowed.AddListener(() => Debug.Log("Showed"));
        /// subscription.Dispose(); // Unsubscribe
        /// </example>
        public static IDisposable AddListener(this EventName eventName, Action handler)
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (eventDictionary.TryGetValue(eventName, out var existing))
            {
                // Type safety: event đã có Action<T> thì không cho đăng ký Action
                if (existing != null && !(existing is Action))
                {
                    throw new InvalidOperationException(
                        $"Type mismatch for event '{eventName}': Expected Action, but found {existing.GetType().Name}");
                }

                // Combine delegates: thêm handler mới vào multicast delegate
                eventDictionary[eventName] = (Action)existing + handler;
            }
            else
            {
                eventDictionary[eventName] = handler;
            }

            return new Subscription(eventName, handler);
        }

        /// <summary>
        /// Unsubscribe khỏi event không có parameter.
        /// Alternative cho Dispose() trên IDisposable handle.
        /// </summary>
        /// <remarks>
        /// Safe khi gọi với event/handler không tồn tại (không throw exception).
        /// Nếu không còn handler nào, event sẽ bị remove khỏi dictionary.
        /// </remarks>
        public static void RemoveListener(this EventName eventName, Action handler)
        {
            if (handler == null)
                return;

            if (eventDictionary.TryGetValue(eventName, out var existing) && existing is Action action)
            {
                action -= handler;

                if (action == null)
                {
                    eventDictionary.Remove(eventName);
                }
                else
                {
                    eventDictionary[eventName] = action;
                }
            }
        }

        /// <summary>
        /// Raise event không có parameter. Gọi tất cả handlers đã subscribe theo thứ tự subscribe.
        /// </summary>
        /// <remarks>
        /// - Zero-allocation
        /// - Nếu event chưa có listener, method sẽ silent return
        /// </remarks>
        /// <example>
        /// EventName.PopupHomeShowed.Raise();
        /// </example>
        public static void Raise(this EventName eventName)
        {
            if (eventDictionary.TryGetValue(eventName, out var delegateValue) && delegateValue is Action action)
            {
                action.Invoke();
            }
        }
    }
}
