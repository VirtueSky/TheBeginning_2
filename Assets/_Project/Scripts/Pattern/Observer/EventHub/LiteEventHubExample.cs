using System;
using UnityEngine;
using VirtueSky.Pattern;

/// <summary>
/// Demo EventHub. Các test dùng EventName.None (không có listener nào trong game)
/// và tự dọn dẹp sau mỗi test để không ảnh hưởng tới event thật.
/// </summary>
public class LiteEventHubExample : MonoBehaviour
{
    private const EventName DemoEvent = EventName.None;

    private void Start()
    {
        Debug.Log("=== EventHub Example ===\n");

        TestNoParameter();
        TestWithParameter();
        TestTypeSafety();
        TestDisposablePattern();
        TestMultipleSubscriptions();
        TestIdempotentDispose();
    }

    #region Test Cases

    private void TestNoParameter()
    {
        Debug.Log("\n--- Test 1: No Parameter ---");

        using (DemoEvent.AddListener(() => Debug.Log("Event raised!")))
        {
            DemoEvent.Raise();
        }
    }

    private void TestWithParameter()
    {
        Debug.Log("\n--- Test 2: With Parameter ---");

        using (DemoEvent.AddListener<int>(score => Debug.Log($"Score changed to: {score}")))
        {
            DemoEvent.Raise(100);
            DemoEvent.Raise(250);
        }
    }

    private void TestTypeSafety()
    {
        Debug.Log("\n--- Test 3: Type Safety ---");

        using (DemoEvent.AddListener<int>(level => Debug.Log($"Player level: {level}")))
        {
            DemoEvent.Raise(5);

            // Subscribe với type khác vào cùng event - sẽ throw exception
            try
            {
                DemoEvent.AddListener<string>(name => Debug.Log($"This should not work: {name}"));
            }
            catch (InvalidOperationException ex)
            {
                Debug.LogWarning($"Expected exception caught: {ex.Message}");
            }

            // Subscribe Action vào event đang là Action<int> - sẽ throw exception
            try
            {
                DemoEvent.AddListener(() => Debug.Log("This should not work either"));
            }
            catch (InvalidOperationException ex)
            {
                Debug.LogWarning($"Expected exception caught: {ex.Message}");
            }
        }
    }

    private void TestDisposablePattern()
    {
        Debug.Log("\n--- Test 4: IDisposable Pattern ---");

        using (DemoEvent.AddListener(() => Debug.Log("Temporary event handler")))
        {
            DemoEvent.Raise();
        } // Auto disposed here

        Debug.Log("Raising after dispose (should be silent):");
        DemoEvent.Raise();
    }

    private void TestMultipleSubscriptions()
    {
        Debug.Log("\n--- Test 5: Multiple Subscriptions ---");

        var sub1 = DemoEvent.AddListener(() => Debug.Log("Handler 1"));
        var sub2 = DemoEvent.AddListener(() => Debug.Log("Handler 2"));
        var sub3 = DemoEvent.AddListener(() => Debug.Log("Handler 3"));

        Debug.Log("Raising with 3 handlers:");
        DemoEvent.Raise();

        sub2.Dispose();

        Debug.Log("\nRaising after disposing handler 2:");
        DemoEvent.Raise();

        sub1.Dispose();
        sub3.Dispose();

        Debug.Log("\nRaising after disposing all (should be silent):");
        DemoEvent.Raise();
    }

    private void TestIdempotentDispose()
    {
        Debug.Log("\n--- Test 6: Idempotent Dispose ---");

        var sub = DemoEvent.AddListener(() => Debug.Log("Idempotent test handler"));
        DemoEvent.Raise();

        Debug.Log("Disposing multiple times (should be safe):");
        sub.Dispose();
        sub.Dispose();
        sub.Dispose();
        Debug.Log("Successfully disposed 3 times without error");

        Debug.Log("Raising after dispose (should be silent):");
        DemoEvent.Raise();
    }

    #endregion

    #region Advanced Examples

    private void AdvancedExample_UnsubscribeMethod()
    {
        Debug.Log("\n=== Advanced Example: Unsubscribe Method ===");

        void ScoreHandler(int score)
        {
            Debug.Log($"Score: {score}");
        }

        DemoEvent.AddListener<int>(ScoreHandler);
        DemoEvent.Raise(100);

        DemoEvent.RemoveListener<int>(ScoreHandler);

        Debug.Log("After unsubscribe (should be silent):");
        DemoEvent.Raise(200);
    }

    #endregion

    private void OnDestroy()
    {
        DemoEvent.Clear();
        Debug.Log("\n=== Cleanup Complete ===");
    }
}
