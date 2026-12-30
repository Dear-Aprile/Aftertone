using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aftertone.Tools
{
    public class KeyInventory : MonoBehaviour
    {
        private readonly HashSet<string> _ownedKeyIds = new();

        public event Action<string, string> OnKeyAcquired;

        public bool AddKey(string keyId, string displayName)
        {
            if (string.IsNullOrEmpty(keyId)) return false;

            if (_ownedKeyIds.Add(keyId))
            {
                OnKeyAcquired?.Invoke(keyId, displayName);
                Debug.Log($"[¿­¼è È¹µæ] {displayName} ({keyId})");
                return true;
            }
            return false;
        }

        public bool HasKey(string keyId)
        {
            return !string.IsNullOrEmpty(keyId) && _ownedKeyIds.Contains(keyId);
        }
    }
}