using UnityEngine;
using UnityEngine.AI;
using Aftertone.Core;
using Aftertone.Environment;
using Aftertone.Player;
using Aftertone.Tools;

namespace Aftertone.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(AudioSource))]
    public class StalkerGhostAI : MonoBehaviour
    {
        public enum AIState { Patrol, Investigate, Chase, Search, Cooldown }

        [Header("순찰 경로 (2층 ㅁ자 루프)")]
        [SerializeField] private Transform[] patrolPoints;

        [Header("이동 속도 (m/s ? 플레이어 달리기보다 느리게)")]
        [SerializeField] private float patrolSpeed = 1.55f;
        [SerializeField] private float investigateSpeed = 2.05f;
        [SerializeField] private float chaseSpeed = 3.10f;

        [Header("시각 감지 설정")]
        [SerializeField] private float baseVisionRange = 11.5f;
        [SerializeField] private float flashlightVisionRange = 16.5f;
        [SerializeField] private float visionHalfAngle = 55f;
        [SerializeField] private float eyeHeight = 1.85f;
        [SerializeField] private LayerMask visionOcclusionMask = ~0;

        [Header("추적 · 수색 · 포획 수치")]
        [SerializeField] private float loseSightGraceSeconds = 2.2f;
        [SerializeField] private float searchDuration = 5.0f;
        [SerializeField] private float catchDistance = 1.45f;
        [SerializeField] private float proximitySanityRadius = 6.5f;
        [SerializeField] private float proximitySanityDrain = 7.5f;
        [SerializeField] private float postCatchCooldown = 6.0f;

        [Header("3D 사운드 (발소리 · 경계)")]
        [SerializeField] private AudioClip stepClip;
        [SerializeField] private AudioClip alertClip;
        [SerializeField] private float patrolStepInterval = 0.78f;
        [SerializeField] private float chaseStepInterval = 0.44f;

        private NavMeshAgent _agent;
        private AudioSource _audioSource;
        private Transform _playerTransform;
        private PlayerCatchSequence _catchSequence;
        private FlashlightTool _playerFlashlight;
        private SanitySystem _playerSanity;

        private AIState _state = AIState.Patrol;
        private int _patrolIndex;
        private float _stateTimer;
        private float _timeSinceLastSawPlayer = 999f;
        private float _stepTimer;
        private Vector3 _lastKnownPos;
        private int _safeVisionMask;
        private bool _warnedNoNavMesh;

        public AIState CurrentState => _state;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _audioSource = GetComponent<AudioSource>();
            _audioSource.spatialBlend = 1f;
            _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _audioSource.minDistance = 1.5f;
            _audioSource.maxDistance = 20f;
            _audioSource.playOnAwake = false;

            int playerLayer = LayerMask.NameToLayer("Player");
            int lensLayer = LayerMask.NameToLayer("LensOnly");
            _safeVisionMask = visionOcclusionMask;
            if (playerLayer >= 0) _safeVisionMask &= ~(1 << playerLayer);
            if (lensLayer >= 0) _safeVisionMask &= ~(1 << lensLayer);
        }

        private void OnEnable()
        {
            FootstepController.OnNoiseEmitted += HandleFootstepNoise;
            NoiseBus.OnNoiseEmitted += HandleWorldNoise;
        }

        private void OnDisable()
        {
            FootstepController.OnNoiseEmitted -= HandleFootstepNoise;
            NoiseBus.OnNoiseEmitted -= HandleWorldNoise;
        }

        private void Start()
        {
            FirstPersonController fps = FindFirstObjectByType<FirstPersonController>();
            if (fps != null)
            {
                _playerTransform = fps.transform;
                _catchSequence = fps.GetComponent<PlayerCatchSequence>();
                _playerFlashlight = fps.GetComponentInChildren<FlashlightTool>(true);
                _playerSanity = fps.GetComponent<SanitySystem>();
            }

            EnterPatrol();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (_catchSequence != null && _catchSequence.IsSequencePlaying) return;

            if (_agent == null || !_agent.isOnNavMesh)
            {
                if (!_warnedNoNavMesh)
                {
                    _warnedNoNavMesh = true;
                    Debug.LogWarning("[StalkerAI] NavMesh 위에 배치되지 않았습니다. Building의 NavMeshSurface를 Bake해 주세요.", this);
                }
                return;
            }

            _timeSinceLastSawPlayer += Time.deltaTime;
            UpdateFootstepAudio();
            ApplyProximitySanityDrain();

            if (_state == AIState.Cooldown)
            {
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f) EnterPatrol();
                return;
            }

            bool canSeePlayer = CanSeePlayer();
            if (canSeePlayer)
            {
                _timeSinceLastSawPlayer = 0f;
                _lastKnownPos = _playerTransform.position;

                if (_state != AIState.Chase)
                {
                    EnterChase();
                }
            }

            switch (_state)
            {
                case AIState.Patrol:
                    TickPatrol();
                    break;
                case AIState.Investigate:
                    TickInvestigate();
                    break;
                case AIState.Chase:
                    TickChase(canSeePlayer);
                    break;
                case AIState.Search:
                    TickSearch();
                    break;
            }
        }

        private void HandleFootstepNoise(Vector3 pos, float radius)
        {
            HandleWorldNoise(pos, radius, "Footstep");
        }

        private void HandleWorldNoise(Vector3 noisePos, float radius, string sourceTag)
        {
            if (_state == AIState.Cooldown || _agent == null || !_agent.isOnNavMesh) return;
            if (_catchSequence != null && _catchSequence.IsSequencePlaying) return;

            float dist = Vector3.Distance(transform.position, noisePos);
            if (dist > radius) return;

            bool isAudioLure = sourceTag == "AudioLure" || sourceTag == "RecorderHandheld";
            if (_state == AIState.Chase && _timeSinceLastSawPlayer < 0.7f && !isAudioLure) return;
            if (isAudioLure && _state == AIState.Chase && _timeSinceLastSawPlayer < 0.4f) return;

            _lastKnownPos = noisePos;
            EnterInvestigate(noisePos, sourceTag);
        }

        private void EnterPatrol()
        {
            _state = AIState.Patrol;
            _agent.speed = patrolSpeed;
            _agent.isStopped = false;
            MoveToNextPatrolPoint();
        }

        private void TickPatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;

            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.35f)
            {
                _stateTimer += Time.deltaTime;
                if (_stateTimer >= 1.2f)
                {
                    _stateTimer = 0f;
                    _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
                    MoveToNextPatrolPoint();
                }
            }
        }

        private void EnterInvestigate(Vector3 targetPos, string reason)
        {
            _state = AIState.Investigate;
            _stateTimer = 0f;
            _agent.speed = investigateSpeed;
            _agent.isStopped = false;
            SetSampledDestination(targetPos);
        }

        private void TickInvestigate()
        {
            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.4f)
            {
                _stateTimer += Time.deltaTime;
                transform.Rotate(0f, Mathf.Sin(Time.time * 2.2f) * 35f * Time.deltaTime, 0f);
                if (_stateTimer >= 2.8f) EnterPatrol();
            }
        }

        private void EnterChase()
        {
            _state = AIState.Chase;
            _stateTimer = 0f;
            _agent.speed = chaseSpeed;
            _agent.isStopped = false;

            if (alertClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(alertClip, transform.position + Vector3.up * eyeHeight, 0.85f, 0.95f, 22f);
            }
        }

        private void TickChase(bool canSeePlayer)
        {
            if (_playerTransform == null) { EnterPatrol(); return; }

            if (canSeePlayer)
            {
                SetSampledDestination(_playerTransform.position);
            }
            else if (_timeSinceLastSawPlayer > loseSightGraceSeconds)
            {
                EnterSearch();
                return;
            }
            else
            {
                SetSampledDestination(_lastKnownPos);
            }

            bool spottedWhileHiding = HidingSpotInteractable.IsPlayerHiding &&
                                      (HidingSpotInteractable.LastEnteredTime - (Time.time - _timeSinceLastSawPlayer) < 1.5f) &&
                                      _timeSinceLastSawPlayer < 2.2f;

            if (!HidingSpotInteractable.IsPlayerHiding || spottedWhileHiding)
            {
                if (Vector3.Distance(transform.position, _playerTransform.position) <= catchDistance)
                {
                    TriggerPlayerCaught();
                }
            }
        }

        private void EnterSearch()
        {
            _state = AIState.Search;
            _stateTimer = searchDuration;
            _agent.speed = investigateSpeed;
            SetSampledDestination(_lastKnownPos);
        }

        private void TickSearch()
        {
            _stateTimer -= Time.deltaTime;
            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.4f)
            {
                transform.Rotate(0f, Mathf.Sin(Time.time * 2.6f) * 55f * Time.deltaTime, 0f);
            }
            if (_stateTimer <= 0f) EnterPatrol();
        }

        private void TriggerPlayerCaught()
        {
            _state = AIState.Cooldown;
            _stateTimer = postCatchCooldown;
            _agent.isStopped = true;
            _agent.ResetPath();

            // 플레이어를 정면으로 바라보게 정렬 (점프스케어 프레임 확보)
            if (_playerTransform != null)
            {
                Vector3 dir = _playerTransform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir.normalized);
            }

            Vector3 facePos = transform.position + Vector3.up * 1.98f;

            if (_catchSequence != null)
            {
                _catchSequence.PlayCatchAndRespawn(facePos, ResetToFarthestPatrolPoint);
            }
            else
            {
                ResetToFarthestPatrolPoint();
            }
        }

        private void ResetToFarthestPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || _agent == null) return;

            Vector3 refPos = SavePointManager.Instance != null ? SavePointManager.Instance.RespawnPosition : Vector3.zero;
            int bestIdx = 0;
            float maxDist = -1f;

            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] == null) continue;
                float d = Vector3.Distance(patrolPoints[i].position, refPos);
                if (d > maxDist)
                {
                    maxDist = d;
                    bestIdx = i;
                }
            }

            _patrolIndex = bestIdx;
            if (NavMesh.SamplePosition(patrolPoints[bestIdx].position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }
        }

        private bool CanSeePlayer()
        {
            if (_playerTransform == null) return false;

            if (HidingSpotInteractable.IsPlayerHiding)
            {
                bool sawHideAction = (_timeSinceLastSawPlayer < 1.5f) &&
                                     (Time.time - HidingSpotInteractable.LastEnteredTime < 2.0f);
                if (!sawHideAction) return false;
            }

            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 target = _playerTransform.position + Vector3.up * 1.25f;
            Vector3 toTarget = target - origin;
            float dist = toTarget.magnitude;

            bool flashOn = _playerFlashlight != null && _playerFlashlight.IsLightOn;
            float maxRange = flashOn ? flashlightVisionRange : baseVisionRange;
            if (dist > maxRange) return false;

            float angle = Vector3.Angle(transform.forward, toTarget.normalized);
            if (angle > visionHalfAngle && dist > 2.2f) return false;

            return !Physics.Raycast(origin, toTarget.normalized, dist - 0.2f, _safeVisionMask, QueryTriggerInteraction.Ignore);
        }

        private void MoveToNextPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            Transform pt = patrolPoints[_patrolIndex];
            if (pt != null) SetSampledDestination(pt.position);
        }

        private void SetSampledDestination(Vector3 rawTarget)
        {
            if (NavMesh.SamplePosition(rawTarget, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                _agent.SetDestination(hit.position);
            }
        }

        private void ApplyProximitySanityDrain()
        {
            if (_playerTransform == null || _playerSanity == null || _state == AIState.Cooldown) return;
            float dist = Vector3.Distance(transform.position, _playerTransform.position);
            if (dist < proximitySanityRadius)
            {
                float ratio = Mathf.InverseLerp(proximitySanityRadius, 1.5f, dist);
                _playerSanity.ApplySanityDamage(ratio * proximitySanityDrain * Time.deltaTime);
            }
        }

        private void UpdateFootstepAudio()
        {
            if (stepClip == null || _audioSource == null || _agent == null) return;
            if (_agent.velocity.sqrMagnitude < 0.15f) { _stepTimer = 0.2f; return; }

            float interval = _state == AIState.Chase ? chaseStepInterval : patrolStepInterval;
            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = interval;
                _audioSource.pitch = _state == AIState.Chase ? Random.Range(0.75f, 0.90f) : Random.Range(0.62f, 0.74f);
                _audioSource.PlayOneShot(stepClip, _state == AIState.Chase ? 0.88f : 0.55f);
            }
        }
    }
}