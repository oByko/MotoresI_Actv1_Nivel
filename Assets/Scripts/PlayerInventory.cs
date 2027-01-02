using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    private readonly HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public bool AddKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId)) return false;
        return keys.Add(keyId.Trim());
    }

    public bool HasKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId)) return false;
        return keys.Contains(keyId.Trim());
    }

    public bool UseKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId)) return false;
        return keys.Remove(keyId.Trim());
    }
}