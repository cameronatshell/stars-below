using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight, static, typed publish/subscribe bus for decoupled cross-system messaging
/// (e.g. <see cref="GameStateChangedEvent"/>, <see cref="PlayerDiedEvent"/>). Subscribers are
/// keyed by payload type, so no string identifiers or manual casting are required.
///
/// Usage:
/// <code>
/// void OnEnable()  => EventBus.Subscribe&lt;PlayerDiedEvent&gt;(HandlePlayerDied);
/// void OnDisable() => EventBus.Unsubscribe&lt;PlayerDiedEvent&gt;(HandlePlayerDied);
/// void HandlePlayerDied(PlayerDiedEvent evt) { /* ... */ }
///
/// EventBus.Publish(new PlayerDiedEvent());
/// </code>
///
/// A throwing subscriber is caught and logged so it cannot break delivery to the remaining
/// subscribers, and the invocation list is snapshotted before dispatch so a handler that
/// subscribes or unsubscribes mid-publish cannot corrupt iteration or affect the current publish.
/// </summary>
public static class EventBus
{
    private static readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

    /// <summary>Registers <paramref name="handler"/> to be invoked whenever a <typeparamref name="T"/> is published.</summary>
    public static void Subscribe<T>(Action<T> handler)
    {
        if (handler == null) return;

        Type type = typeof(T);
        handlers.TryGetValue(type, out Delegate existing);
        handlers[type] = Delegate.Combine(existing, handler);
    }

    /// <summary>Unregisters a previously subscribed handler. No-op if it was never subscribed.</summary>
    public static void Unsubscribe<T>(Action<T> handler)
    {
        if (handler == null) return;

        Type type = typeof(T);
        if (!handlers.TryGetValue(type, out Delegate existing)) return;

        Delegate remaining = Delegate.Remove(existing, handler);
        if (remaining == null)
            handlers.Remove(type);
        else
            handlers[type] = remaining;
    }

    /// <summary>
    /// Invokes every handler subscribed to <typeparamref name="T"/> with <paramref name="evt"/>.
    /// No-ops if there are no subscribers. Each handler is invoked in a try/catch so one
    /// throwing subscriber does not prevent the rest from receiving the event.
    /// </summary>
    public static void Publish<T>(T evt)
    {
        Type type = typeof(T);
        if (!handlers.TryGetValue(type, out Delegate existing)) return;

        // Cast to the concrete Action<T> and snapshot its invocation list so subscribe/unsubscribe
        // calls made by a handler during this publish cannot affect the dispatch in progress.
        Delegate[] snapshot = existing.GetInvocationList();
        for (int i = 0; i < snapshot.Length; i++)
        {
            try
            {
                ((Action<T>)snapshot[i])(evt);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }

    /// <summary>Removes all subscribers for every event type. Intended for teardown/tests.</summary>
    public static void Clear()
    {
        handlers.Clear();
    }
}
