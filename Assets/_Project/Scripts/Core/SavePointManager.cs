using System;
using UnityEngine;

namespace Aftertone.Core
{
    public class SavePointManager : MonoBehaviour
    {
        public static SavePointManager Instance { get; private set; }

        [Header("기본 시작 세이브포인트 (1층 로비)")]
        [SerializeField] private Vector3 defaultRespawnPosition = new Vector3(0f, 0.05f, 0f);
        [SerializeField] private Vector3 defaultRespawnEuler = Vector3.zero;
        [SerializeField] private string defaultPointName = "1층 로비 입구";

        public Vector3 RespawnPosition { get; private set; }
        public Quaternion RespawnRotation { get; private set; }
        public string ActivePointName { get; private set; }

        public event Action<string> OnCheckpointUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RespawnPosition = defaultRespawnPosition;
            RespawnRotation = Quaternion.Euler(defaultRespawnEuler);
            ActivePointName = defaultPointName;
        }

        public void SetCheckpoint(Vector3 position, Quaternion rotation, string pointName)
        {
            RespawnPosition = position;
            RespawnRotation = rotation;
            ActivePointName = string.IsNullOrEmpty(pointName) ? "임시 거점" : pointName;
            OnCheckpointUpdated?.Invoke(ActivePointName);
            Debug.Log($"<color=#93C5FD>[세이브포인트 갱신] {ActivePointName} ({RespawnPosition})</color>");
        }
    }
}