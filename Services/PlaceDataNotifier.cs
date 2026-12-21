using System;
using System.Collections.Generic;

namespace IskolarsSaanTayo.Services;

public class PlaceDataNotifier
{
    public static PlaceDataNotifier Instance { get; } = new();

    private readonly List<Action> _listeners = new();

    private PlaceDataNotifier()
    {
    }

    public void Subscribe(Action listener)
    {
        _listeners.Add(listener);
    }

    public void Unsubscribe(Action listener)
    {
        _listeners.Remove(listener);
    }

    public void NotifyListeners()
    {
        foreach (var listener in _listeners.ToArray())
        {
            listener();
        }
    }
}
