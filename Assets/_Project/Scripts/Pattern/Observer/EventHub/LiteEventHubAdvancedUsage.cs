using System;
using UnityEngine;
using VirtueSky.Pattern;

public class LiteEventHubAdvancedUsage : MonoBehaviour
{
    // Use this pattern for storing subscriptions in Unity components
    private readonly CompositeDisposable subscriptions = new CompositeDisposable();

    private void OnEnable()
    {
        // Subscribe to events and store subscriptions
        // Lưu ý: đây là event thật trong game, raise ở Update() sẽ kích hoạt cả listener thật.
        subscriptions.Add(EventName.PopupHomeShowed.AddListener(OnUIShow));
        subscriptions.Add(EventName.OffUIChanged.AddListener<bool>(OnOffUIChanged));
        subscriptions.Add(EventName.None.AddListener<PlayerData>(OnPlayerDataChanged));
    }

    private void OnDisable()
    {
        // Dispose all subscriptions at once
        subscriptions.Dispose();
    }

    private void OnUIShow()
    {
        Debug.Log("UI Shown");
    }

    private void OnOffUIChanged(bool isOff)
    {
        Debug.Log($"Off UI: {isOff}");
    }

    private void OnPlayerDataChanged(PlayerData data)
    {
        Debug.Log($"Player: {data.Name}, HP: {data.Health}, Score: {data.Score}");
    }

    // Example: Publishing events from different systems
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            EventName.PopupHomeShowed.Raise();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            EventName.OffUIChanged.Raise(true);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            EventName.OffUIChanged.Raise(false);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            var playerData = new PlayerData
            {
                Name = "Player 1",
                Health = 100,
                Score = 1500
            };
            EventName.None.Raise(playerData);
        }
    }
}

// Example data class
public class PlayerData
{
    public string Name { get; set; }
    public int Health { get; set; }
    public int Score { get; set; }
}

// Helper class to manage multiple disposables
public class CompositeDisposable : IDisposable
{
    private readonly System.Collections.Generic.List<IDisposable> disposables =
        new System.Collections.Generic.List<IDisposable>();

    private bool isDisposed;

    public void Add(IDisposable disposable)
    {
        if (isDisposed)
        {
            disposable?.Dispose();
            return;
        }

        if (disposable != null)
        {
            disposables.Add(disposable);
        }
    }

    public void Dispose()
    {
        if (isDisposed) return;

        isDisposed = true;
        foreach (var disposable in disposables)
        {
            disposable?.Dispose();
        }

        disposables.Clear();
    }
}