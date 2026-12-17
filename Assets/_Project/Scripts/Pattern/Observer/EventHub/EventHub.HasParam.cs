using System;

namespace VirtueSky.Pattern
{
    public static partial class EventHub
    {
        /// <summary>
        /// Subscribe vào event có 1 parameter generic.
        /// </summary>
        /// <typeparam name="T">Type của parameter</typeparam>
        /// <param name="eventName">Event cần subscribe</param>
        /// <param name="handler">Action&lt;T&gt; handler sẽ được gọi với parameter khi event được raise</param>
        /// <returns>IDisposable handle để unsubscribe. Gọi Dispose() để hủy subscription</returns>
        /// <exception cref="ArgumentNullException">Khi handler là null</exception>
        /// <exception cref="InvalidOperationException">Khi event đã được đăng ký với type khác (Action hoặc Action&lt;OtherType&gt;)</exception>
        /// <example>
        /// var subscription = EventName.OffUIChanged.AddListener&lt;bool&gt;(value => Debug.Log(value));
        /// EventName.OffUIChanged.Raise(true);
        /// subscription.Dispose(); // Unsubscribe
        /// </example>
        public static IDisposable AddListener<T>(this EventName eventName, Action<T> handler)
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (eventDictionary.TryGetValue(eventName, out var existing))
            {
                // Type safety: event đã có Action hoặc Action<OtherType> thì không cho đăng ký
                if (existing != null && !(existing is Action<T>))
                {
                    throw new InvalidOperationException(
                        $"Type mismatch for event '{eventName}': Expected Action<{typeof(T).Name}>, but found {existing.GetType().Name}");
                }

                // Combine delegates: thêm handler mới vào multicast delegate
                eventDictionary[eventName] = (Action<T>)existing + handler;
            }
            else
            {
                eventDictionary[eventName] = handler;
            }

            return new Subscription<T>(eventName, handler);
        }

        /// <summary>
        /// Unsubscribe khỏi event có parameter.
        /// Alternative cho Dispose() trên IDisposable handle.
        /// </summary>
        /// <typeparam name="T">Type của parameter (phải match với type khi subscribe)</typeparam>
        /// <remarks>
        /// Safe khi gọi với event/handler không tồn tại (không throw exception).
        /// Nếu không còn handler nào, event sẽ bị remove khỏi dictionary.
        /// </remarks>
        public static void RemoveListener<T>(this EventName eventName, Action<T> handler)
        {
            if (handler == null)
                return;

            if (eventDictionary.TryGetValue(eventName, out var existing) && existing is Action<T> action)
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
        /// Raise event có parameter. Gọi tất cả handlers đã subscribe với cùng parameter.
        /// </summary>
        /// <remarks>
        /// - Zero-allocation (trừ khi bản thân handler allocate)
        /// - Nếu event chưa có listener, method sẽ silent return
        /// </remarks>
        /// <example>
        /// EventName.OffUIChanged.Raise(true);
        /// </example>
        public static void Raise<T>(this EventName eventName, T arg)
        {
            if (eventDictionary.TryGetValue(eventName, out var delegateValue) && delegateValue is Action<T> action)
            {
                action.Invoke(arg);
            }
        }
    }
}
