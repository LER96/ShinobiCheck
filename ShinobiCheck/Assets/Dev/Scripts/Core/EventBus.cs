using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight string-keyed publish/subscribe bus.
/// Drop-in replacement for Unity.VisualScripting.EventBus in this project.
///
/// Two kinds of events:
///   • Typed  — carry a payload:   Register&lt;T&gt;(key, handler) / Trigger(key, payload)
///   • Signal — no payload:        Register(key, handler)        / Trigger(key)
///
/// Trigger(key) (no payload) ALSO notifies any Action&lt;EmptyEventArgs&gt; subscribers,
/// so existing code that subscribed with EmptyEventArgs keeps working.
///
/// Golden rule: Unregister with the SAME delegate reference you registered.
/// The easiest way to guarantee that is to pass a *method group* (a named method),
/// e.g. EventBus.Register(KEY, OnThing) / EventBus.Unregister(KEY, OnThing) —
/// NOT a fresh lambda each time, which can never be removed.
///
/// Each handler is invoked in isolation: if one throws, the rest still run.
/// </summary>
public static class EventBus
{
    private static readonly Dictionary<string, Delegate> _typed   = new();   // Action<T>
    private static readonly Dictionary<string, Action>   _signals = new();   // Action

    // Wipes all handlers automatically when entering Play Mode, so stale
    // subscriptions can't survive a domain-reload-disabled session.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Clear();

    // ── Typed events ───────────────────────────────────────────────────────────
    public static void Register<T>(string key, Action<T> handler)
    {
        if (handler == null || string.IsNullOrEmpty(key)) return;
        _typed.TryGetValue(key, out var existing);

        if (existing != null && existing is not Action<T>)
        {
            Debug.LogError($"[EventBus] '{key}' is already used with " +
                           $"{existing.GetType().GetGenericArguments()[0].Name}; " +
                           $"cannot also register Action<{typeof(T).Name}>. One payload type per key.");
            return;
        }
        _typed[key] = (Action<T>)existing + handler;
    }

    public static void Unregister<T>(string key, Action<T> handler)
    {
        if (handler == null || !_typed.TryGetValue(key, out var existing)) return;
        var result = (existing as Action<T>) - handler;
        if (result == null) _typed.Remove(key);
        else                _typed[key] = result;
    }

    public static void Trigger<T>(string key, T payload)
    {
        if (!_typed.TryGetValue(key, out var d)) return;
        if (d is Action<T> typed) Invoke(typed, payload, key);
        else Debug.LogWarning($"[EventBus] '{key}' triggered as Action<{typeof(T).Name}> but " +
                              $"subscribers expect {d.GetType().GetGenericArguments()[0].Name}.");
    }

    // ── Signal events (no payload) ─────────────────────────────────────────────
    public static void Register(string key, Action handler)
    {
        if (handler == null || string.IsNullOrEmpty(key)) return;
        _signals.TryGetValue(key, out var existing);
        _signals[key] = existing + handler;
    }

    public static void Unregister(string key, Action handler)
    {
        if (handler == null || !_signals.TryGetValue(key, out var existing)) return;
        var result = existing - handler;
        if (result == null) _signals.Remove(key);
        else                _signals[key] = result;
    }

    public static void Trigger(string key)
    {
        // parameterless subscribers
        if (_signals.TryGetValue(key, out var s)) Invoke(s, key);
        // back-compat: also notify EmptyEventArgs subscribers
        if (_typed.TryGetValue(key, out var d) && d is Action<EmptyEventArgs> e)
            Invoke(e, default, key);
    }
    
    public static void Clear()
    {
        _typed.Clear();
        _signals.Clear();
    }

    // ── Internals: invoke each handler in its own try/catch ────────────────────
    private static void Invoke<T>(Action<T> multicast, T payload, string key)
    {
        foreach (var d in multicast.GetInvocationList())
        {
            try { ((Action<T>)d).Invoke(payload); }
            catch (Exception ex) { Debug.LogException(new Exception($"[EventBus] handler for '{key}' threw.", ex)); }
        }
    }

    private static void Invoke(Action multicast, string key)
    {
        foreach (var d in multicast.GetInvocationList())
        {
            try { ((Action)d).Invoke(); }
            catch (Exception ex) { Debug.LogException(new Exception($"[EventBus] handler for '{key}' threw.", ex)); }
        }
    }
}

public struct EmptyEventArgs { }