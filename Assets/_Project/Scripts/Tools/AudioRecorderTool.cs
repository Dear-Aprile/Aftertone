using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Tools
{
    public class AudioRecorderTool : MonoBehaviour, ITool
    {
        [Header("오디오 & 시각 표시")]
        [SerializeField] private AudioClip tapeClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Renderer ledIndicatorRenderer;
        [SerializeField] private Color idleLedColor = new Color(0.18f, 0.20f, 0.22f);
        [SerializeField] private Color playingLedColor = new Color(0.95f, 0.20f, 0.18f);

        [Header("바닥 설치(우클릭 유인) 설정")]
        [SerializeField] private float deployRange = 2.6f;
        [SerializeField] private float handheldNoiseRadius = 9.5f;
        [SerializeField] private float deployedNoiseRadius = 15.0f;
        [SerializeField] private float noiseEmitInterval = 1.4f;

        private AudioSource _handheldSource;
        private AudioLureBeacon _activeBeacon;
        private bool _isEquipped;
        private bool _isPlaying;
        private bool _isDeployed;
        private float _noiseTimer;

        public string ToolId => "recorder";
        public string DisplayName => "오디오 레코더";
        public int SlotIndex => 2;
        public bool IsEquipped => _isEquipped;
        public bool IsDeployed => _isDeployed;

        private void Awake()
        {
            _handheldSource = gameObject.AddComponent<AudioSource>();
            _handheldSource.loop = true;
            _handheldSource.playOnAwake = false;
            _handheldSource.spatialBlend = 0f;
            _handheldSource.volume = 0.48f;
            UpdateLed(false);
        }

        private void Update()
        {
            if (!_isEquipped || !_isPlaying || _isDeployed || Time.timeScale <= 0f) return;

            _noiseTimer += Time.deltaTime;
            if (_noiseTimer >= noiseEmitInterval)
            {
                _noiseTimer = 0f;
                NoiseBus.Emit(transform.position, handheldNoiseRadius, "RecorderHandheld");
            }
        }

        public void OnEquip()
        {
            _isEquipped = true;
            if (visualRoot != null) visualRoot.SetActive(!_isDeployed);
            UpdateLed(_isPlaying && !_isDeployed);
            PlayClick();
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            StopHandheldPlayback();
        }

        public void OnPrimaryUse()
        {
            if (_isDeployed)
            {
                Debug.Log("[오디오 레코더] 현재 바닥에 설치되어 있습니다. 먼저 회수하세요.");
                return;
            }

            if (_isPlaying) StopHandheldPlayback();
            else StartHandheldPlayback();
            PlayClick();
        }

        public void OnSecondaryUse()
        {
            if (_isDeployed) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            int playerLayer = LayerMask.NameToLayer("Player");
            int mask = playerLayer >= 0 ? ~(1 << playerLayer) : ~0;

            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, deployRange, mask, QueryTriggerInteraction.Ignore))
            {
                Debug.Log("[오디오 레코더] 설치할 바닥이나 책상 가까이를 바라보세요.");
                return;
            }

            // 바닥·책상처럼 위를 향한 면에만 설치
            if (hit.normal.y < 0.65f)
            {
                Debug.Log("[오디오 레코더] 평평한 바닥이나 책상 위에만 설치할 수 있습니다.");
                return;
            }

            DeployBeaconAt(hit.point + Vector3.up * 0.025f, Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f));
        }

        public void OnBeaconRetrieved()
        {
            _activeBeacon = null;
            _isDeployed = false;
            if (visualRoot != null) visualRoot.SetActive(true);
            UpdateLed(false);
            PlayClick();
            Debug.Log("[오디오 레코더] 회수 완료.");
        }

        private void StartHandheldPlayback()
        {
            _isPlaying = true;
            _noiseTimer = 0f;
            if (tapeClip != null)
            {
                _handheldSource.clip = tapeClip;
                _handheldSource.Play();
            }
            UpdateLed(true);
            NoiseBus.Emit(transform.position, handheldNoiseRadius, "RecorderHandheld");
        }

        private void StopHandheldPlayback()
        {
            _isPlaying = false;
            if (_handheldSource != null && _handheldSource.isPlaying)
            {
                _handheldSource.Stop();
            }
            UpdateLed(false);
        }

        private void DeployBeaconAt(Vector3 pos, Quaternion rot)
        {
            StopHandheldPlayback();
            _isDeployed = true;
            if (visualRoot != null) visualRoot.SetActive(false);

            GameObject beaconObj = new GameObject("Deployed_AudioRecorder");
            beaconObj.transform.position = pos;
            beaconObj.transform.rotation = rot;

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            beaconObj.layer = interactableLayer >= 0 ? interactableLayer : 0;

            BoxCollider col = beaconObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.20f, 0.14f, 0.24f);
            col.center = new Vector3(0f, 0.04f, 0f);

            // 현재 손에 든 외형을 복제해 바닥 설치 모델로 표시
            if (visualRoot != null)
            {
                GameObject copy = Instantiate(visualRoot, beaconObj.transform);
                copy.name = "Visual_Deployed";
                copy.SetActive(true);
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                copy.transform.localScale = Vector3.one;
                SetLayerRecursive(copy, beaconObj.layer);
            }

            _activeBeacon = beaconObj.AddComponent<AudioLureBeacon>();
            _activeBeacon.Initialize(this, tapeClip, deployedNoiseRadius, noiseEmitInterval);
            PlayClick();
            Debug.Log("[오디오 레코더] 바닥에 유인기 설치 및 재생 시작.");
        }

        private void UpdateLed(bool active)
        {
            if (ledIndicatorRenderer == null) return;
            ledIndicatorRenderer.material.color = active ? playingLedColor : idleLedColor;
        }

        private void PlayClick()
        {
            if (buttonClickClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(buttonClickClip, transform.position, 0.55f);
            }
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform t in obj.transform) SetLayerRecursive(t.gameObject, layer);
        }
    }
}