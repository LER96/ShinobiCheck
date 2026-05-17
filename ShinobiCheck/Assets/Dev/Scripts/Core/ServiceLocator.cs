using System;
using System.Collections.Generic;
using UnityEngine;

public static class ServiceLocator
{
    private static readonly Dictionary<Type, object> _services = new();

    public static void Register<T>(T service)
    {
        var type = typeof(T);
        if (_services.ContainsKey(type))
            Debug.LogWarning($"[ServiceLocator] Overwriting: {type.Name}");
        _services[type] = service;
    }

    public static void Unregister<T>()
    {
        _services.Remove(typeof(T));
    }

    public static T Get<T>()
    {
        if (_services.TryGetValue(typeof(T), out var service))
            return (T)service;
        Debug.LogError($"[ServiceLocator] Not found: {typeof(T).Name}");
        return default;
    }

    public static bool TryGet<T>(out T service)
    {
        if (_services.TryGetValue(typeof(T), out var raw))
        {
            service = (T)raw;
            return true;
        }
        service = default;
        return false;
    }

    public static void Clear() => _services.Clear();
}