using UnityEngine;

namespace Aftertone.Core
{
    public class SceneAmbienceStarter : MonoBehaviour
    {
        [SerializeField] private AudioClip ambienceClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.38f;

        private void Start()
        {
            if (AudioManager.Instance != null && ambienceClip != null)
            {
                AudioManager.Instance.PlayAmbience(ambienceClip, volume);
            }
        }
    }
}