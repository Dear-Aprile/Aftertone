using System;
using UnityEngine;

namespace Aftertone.Core
{
    public static class NoiseBus
    {
        public static event Action<Vector3, float, string> OnNoiseEmitted;

        public static void Emit(Vector3 worldPos, float radius, string sourceTag = "Sound")
        {
            OnNoiseEmitted?.Invoke(worldPos, radius, sourceTag);
        }
    }
}