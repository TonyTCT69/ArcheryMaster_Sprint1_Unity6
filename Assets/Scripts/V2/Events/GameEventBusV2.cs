using System;
using System.Collections.Generic;

public sealed class GameEventBusV2
{
    private readonly Dictionary<Type, Delegate> handlers =
        new Dictionary<Type, Delegate>();

    public void Subscribe<T>(Action<T> handler)
    {
        if (handler == null)
            return;

        Type key = typeof(T);

        if (handlers.TryGetValue(key, out Delegate existing))
            handlers[key] = Delegate.Combine(existing, handler);
        else
            handlers[key] = handler;
    }

    public void Unsubscribe<T>(Action<T> handler)
    {
        if (handler == null)
            return;

        Type key = typeof(T);

        if (!handlers.TryGetValue(key, out Delegate existing))
            return;

        Delegate updated = Delegate.Remove(existing, handler);

        if (updated == null)
            handlers.Remove(key);
        else
            handlers[key] = updated;
    }

    public void Publish<T>(T message)
    {
        Type key = typeof(T);

        if (!handlers.TryGetValue(key, out Delegate existing))
            return;

        Action<T> typedHandler = existing as Action<T>;

        if (typedHandler != null)
            typedHandler.Invoke(message);
    }

    public void Clear()
    {
        handlers.Clear();
    }
}
