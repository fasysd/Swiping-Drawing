using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Core;
using Swiping.Enemies.Bosses;
using Swiping.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private BuffDeckController _buffDeckController;
        [SerializeField] private List<EnemyController> _enemyPrefabs = new List<EnemyController>();

        [Header("Boss Spawning")]
        [SerializeField] private List<EnemyController> _bossPrefabs = new List<EnemyController>();
        [SerializeField] private int _killsPerBossSpawn = 30;
        [SerializeField] private float _bossReducedSpawnDuration = 10f;

        [Header("Spawn Radius (XZ Plane)")]
        [SerializeField] private float _minRadius = 6f;
        [SerializeField] private float _maxRadius = 11f;

        [Header("Population Bounds")]
        [SerializeField] private int _minEnemy = 4;
        [SerializeField] private int _maxEnemy = 14;
        [SerializeField] private float _baseSpawnInterval = 2.5f;

        [Header("Spawn Validation & Despawn (NavMesh)")]
        [Tooltip("Số lần thử tìm vị trí ngẫu nhiên hợp lệ trên NavMesh trước khi bỏ qua lượt spawn này.")]
        [SerializeField] private int _maxSpawnAttempts = 12;
        [Tooltip("Bán kính dò tìm điểm hợp lệ trên NavMesh (nhỏ để đảm bảo điểm ngẫu nhiên không nằm sâu trong vật cản/nước).")]
        [SerializeField] private float _navMeshSampleRadius = 0.5f;
        [Tooltip("Khoảng đệm cộng thêm vào MaxRadius trước khi thu hồi quái về Pool (0 = thu hồi ngay khi vượt MaxRadius).")]
        [SerializeField] private float _despawnRadiusBuffer = 0f;

        [Header("Enemy Scaling")]
        [SerializeField] private int _initialBaseLevel = 5;
        [SerializeField] private int _levelIncreasePerInterval = 10;
        [SerializeField] private float _levelScaleIntervalSeconds = 60f;
        [SerializeField] private int _playerLevelLeadThreshold = 5;
        [SerializeField] private int _minEnemyIncreasePerTier = 1;
        [SerializeField] private int _maxEnemyIncreasePerTier = 3;
        [SerializeField] private float _spawnIntervalDecreasePerTier = 0.1f;
        [SerializeField] private float _minSpawnInterval = 0.2f;
        [SerializeField] private int _levelMinOffsetExclusive = -5;
        [SerializeField] private int _levelMaxOffsetInclusive = 5;
        [SerializeField] [Range(0f, 1f)] private float _eliteChance = 0.10f;

        private readonly List<EnemyController> _activeEnemies = new List<EnemyController>();
        private readonly List<EnemyController> _activeBosses = new List<EnemyController>();
        private readonly Dictionary<EnemyController, Stack<EnemyController>> _enemyPools = new Dictionary<EnemyController, Stack<EnemyController>>();
        private readonly Dictionary<EnemyController, EnemyController> _instanceToPrefab = new Dictionary<EnemyController, EnemyController>();
        private float _spawnTimer;
        private float _levelScaleTimer;
        private int _currentBaseLevel;
        private int _monsterKillsSinceLastBoss;
        private int _pendingBossSpawns;
        private float _reducedSpawnTimer;
        private bool _hasLoggedSpawnValidationWarning;

        public int ActiveEnemyCount => _activeEnemies.Count;
        public int ActiveBossCount => _activeBosses.Count;
        public int CurrentBaseLevel => _currentBaseLevel;
        public bool IsReducedSpawnActive => _reducedSpawnTimer > 0f;

        public event System.Action<EnemyController> OnBossSpawned;
        public event System.Action<EnemyController> OnBossDefeated;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerTransform == null || _playerHealth == null || _playerExperience == null || _buffDeckController == null)
            {
                Debug.LogError($"[{nameof(EnemySpawner)}] Thiếu tham chiếu (_matchStateController, _playerTransform, _playerHealth, _playerExperience hoặc _buffDeckController) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_enemyPrefabs == null || _enemyPrefabs.Count == 0)
            {
                Debug.LogError($"[{nameof(EnemySpawner)}] Danh sách _enemyPrefabs đang trống trên {gameObject.name}. Hãy gán ít nhất 1 Prefab quái.", this);
                enabled = false;
                return;
            }

            if (_bossPrefabs == null || _bossPrefabs.Count == 0)
            {
                Debug.LogWarning($"[{nameof(EnemySpawner)}] Danh sách _bossPrefabs đang trống trên {gameObject.name}. Sẽ không thể triệu hồi Boss khi đạt mốc tiêu diệt.", this);
            }

            // Bước 2: Đảm bảo ngưỡng bán kính và số lượng hợp lệ
            _minRadius = Mathf.Max(0.5f, _minRadius);
            _maxRadius = Mathf.Max(_minRadius, _maxRadius);
            _minEnemy = Mathf.Max(0, _minEnemy);
            _maxEnemy = Mathf.Max(_minEnemy, _maxEnemy);
            _minSpawnInterval = Mathf.Max(0.1f, _minSpawnInterval);
            _baseSpawnInterval = Mathf.Max(_minSpawnInterval, _baseSpawnInterval);
            _maxSpawnAttempts = Mathf.Max(1, _maxSpawnAttempts);
            _navMeshSampleRadius = Mathf.Max(0.1f, _navMeshSampleRadius);
            _despawnRadiusBuffer = Mathf.Max(0f, _despawnRadiusBuffer);
            _initialBaseLevel = Mathf.Max(1, _initialBaseLevel);
            _levelIncreasePerInterval = Mathf.Max(0, _levelIncreasePerInterval);
            _levelScaleIntervalSeconds = Mathf.Max(1f, _levelScaleIntervalSeconds);
            _playerLevelLeadThreshold = Mathf.Max(1, _playerLevelLeadThreshold);
            _minEnemyIncreasePerTier = Mathf.Max(0, _minEnemyIncreasePerTier);
            _maxEnemyIncreasePerTier = Mathf.Max(0, _maxEnemyIncreasePerTier);
            _spawnIntervalDecreasePerTier = Mathf.Max(0f, _spawnIntervalDecreasePerTier);
            if (_levelMaxOffsetInclusive < _levelMinOffsetExclusive + 1)
            {
                _levelMaxOffsetInclusive = _levelMinOffsetExclusive + 1;
            }
            _killsPerBossSpawn = Mathf.Max(1, _killsPerBossSpawn);
            _bossReducedSpawnDuration = Mathf.Max(0f, _bossReducedSpawnDuration);
            _currentBaseLevel = _initialBaseLevel;
            _levelScaleTimer = 0f;
            _spawnTimer = 0f;
            _monsterKillsSinceLastBoss = 0;
            _pendingBossSpawns = 0;
            _reducedSpawnTimer = 0f;
        }

        private void OnEnable()
        {
            // Bước 1: Lắng nghe sự kiện lên cấp của Player để kiểm tra điều kiện đẩy nhanh baseLevel
            if (_playerExperience != null)
            {
                _playerExperience.OnLevelUp += HandlePlayerLevelUp;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện lên cấp của Player khi component bị tắt
            if (_playerExperience != null)
            {
                _playerExperience.OnLevelUp -= HandlePlayerLevelUp;
            }
        }

        private void Start()
        {
            // Bước 1: Đồng bộ baseLevel ngay đầu trận nếu Player có cấp khởi điểm cao hơn ngưỡng
            TryCatchUpBaseLevelToPlayer();
        }

        private void Update()
        {
            // Bước 1: Chỉ spawn quái và tăng baseLevel khi trận đấu đang ở trạng thái Playing
            if (_matchStateController.CurrentState != MatchState.Playing)
            {
                return;
            }

            // Bước 2: Cập nhật baseLevel theo chu kỳ thời gian và đồng hồ giảm triệu hồi Monster sau khi gọi Boss
            UpdateBaseLevelScaling(Time.deltaTime);
            if (_reducedSpawnTimer > 0f)
            {
                _reducedSpawnTimer = Mathf.Max(0f, _reducedSpawnTimer - Time.deltaTime);
            }

            // Bước 3: Dọn dẹp tham chiếu quái/Boss đã chết, thu hồi Monster ngoài MaxRadius và dịch chuyển Boss ngoài MaxRadius vào trong MinRadius
            PruneDeadOrDestroyedEnemies();
            PruneDeadOrDestroyedBosses();
            DespawnOutOfRangeEnemies();
            TeleportOutOfRangeBosses();

            // Bước 4: Triệu hồi Boss đang chờ nếu vừa đạt mốc tiêu diệt Monster (kể cả khi Boss cũ còn sống)
            while (_pendingBossSpawns > 0)
            {
                if (!SpawnOneBoss())
                {
                    break;
                }

                _pendingBossSpawns--;
            }

            // Bước 5: Xác định ngưỡng Min/Max Monster hiện hành (giảm một nửa khi đang trong trạng thái giảm triệu hồi)
            int effectiveMinEnemy = IsReducedSpawnActive ? _minEnemy / 2 : _minEnemy;
            int effectiveMaxEnemy = IsReducedSpawnActive ? Mathf.Max(effectiveMinEnemy, _maxEnemy / 2) : _maxEnemy;

            // Bước 6: Nếu số lượng nhỏ hơn Min hiện hành thì lập tức spawn thêm cho đủ
            while (_activeEnemies.Count < effectiveMinEnemy)
            {
                if (!SpawnOneEnemy())
                {
                    break;
                }

                _spawnTimer = 0f;
            }

            // Bước 7: Nếu đã đạt hoặc vượt Max hiện hành thì giữ nguyên các Monster đang có và không spawn thêm
            if (_activeEnemies.Count >= effectiveMaxEnemy)
            {
                _spawnTimer = 0f;
                return;
            }

            // Bước 8: Ở khoảng giữa [effectiveMin, effectiveMax), tính tốc độ spawn
            float currentInterval = ComputeCurrentSpawnInterval(_activeEnemies.Count, effectiveMinEnemy, effectiveMaxEnemy);
            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= currentInterval)
            {
                _spawnTimer -= currentInterval;
                SpawnOneEnemy();
            }
        }

        private float ComputeCurrentSpawnInterval(int currentCount, int effectiveMinEnemy, int effectiveMaxEnemy)
        {
            // Bước 1: Tính độ gần với effectiveMinEnemy trong khoảng [0..1] (1 khi tại min, 0 khi tiến tới max)
            if (effectiveMaxEnemy <= effectiveMinEnemy)
            {
                return _baseSpawnInterval * 0.5f;
            }

            float normalizedFromMin = Mathf.Clamp01((float)(currentCount - effectiveMinEnemy) / (effectiveMaxEnemy - effectiveMinEnemy));
            float proximityToMin = 1f - normalizedFromMin;

            // Bước 2: Hệ số tốc độ tăng từ 1.0x lên tối đa 2.0x khi càng gần min
            float speedMultiplier = Mathf.Lerp(1f, 2f, proximityToMin);
            return _baseSpawnInterval / speedMultiplier;
        }

        private bool SpawnOneEnemy()
        {
            // Bước 1: Chọn ngẫu nhiên một Prefab quái hợp lệ từ danh sách
            EnemyController prefab = PickRandomValidPrefab();
            if (prefab == null)
            {
                return false;
            }

            // Bước 2: Thử tìm vị trí spawn hợp lệ trên NavMesh (tránh vật cản và nước) trong vành khuyên [minR, maxR]
            if (!TryFindValidSpawnPosition(out Vector3 spawnPosXZ))
            {
                if (!_hasLoggedSpawnValidationWarning)
                {
                    _hasLoggedSpawnValidationWarning = true;
                    Debug.LogWarning($"[{nameof(EnemySpawner)}] Không tìm thấy vị trí spawn hợp lệ trên NavMesh sau {_maxSpawnAttempts} lần thử. Hãy kiểm tra NavMesh đã được Bake chưa.", this);
                }

                return false;
            }

            _hasLoggedSpawnValidationWarning = false;

            // Bước 3: Lấy quái từ Pool (hoặc Instantiate mới nếu Pool trống), tính level ngẫu nhiên theo baseLevel và đăng ký sự kiện chết
            EnemyController instance = AcquireEnemyInstance(prefab, spawnPosXZ);
            int enemyLevel = RollEnemyLevel();
            bool isElite = Random.value < _eliteChance;
            instance.InitializeRuntimeDependencies(
                _matchStateController,
                _playerHealth,
                _playerExperience,
                enemyLevel,
                isElite);

            instance.OnEnemyDied += HandleEnemyDied;
            _activeEnemies.Add(instance);
            return true;
        }

        private void UpdateBaseLevelScaling(float deltaTime)
        {
            // Bước 1: Cộng dồn thời gian và tăng bậc baseLevel mỗi khi đủ chu kỳ (mặc định 60 giây)
            _levelScaleTimer += deltaTime;
            while (_levelScaleTimer >= _levelScaleIntervalSeconds)
            {
                _levelScaleTimer -= _levelScaleIntervalSeconds;
                AdvanceBaseLevelTier();
            }

            // Bước 2: Kiểm tra nếu Player vượt ngưỡng baseLevel + 5 thì tăng bậc baseLevel và đặt lại bộ đếm thời gian
            TryCatchUpBaseLevelToPlayer();
        }

        private void HandlePlayerLevelUp(int newLevel)
        {
            // Bước 1: Kiểm tra ngay khi Player vừa lên cấp để cập nhật baseLevel kịp thời
            TryCatchUpBaseLevelToPlayer();
        }

        private void TryCatchUpBaseLevelToPlayer()
        {
            // Bước 1: Nếu Level của Player >= baseLevel + 5 thì tăng bậc baseLevel và đặt lại giãn cách tự động tăng
            if (_playerExperience == null || _levelIncreasePerInterval <= 0)
            {
                return;
            }

            while (_playerExperience.Level >= _currentBaseLevel + _playerLevelLeadThreshold)
            {
                AdvanceBaseLevelTier();
                _levelScaleTimer = 0f;
            }
        }

        private void AdvanceBaseLevelTier()
        {
            // Bước 1: Tăng baseLevel thêm 10
            _currentBaseLevel += _levelIncreasePerInterval;

            // Bước 2: Tăng số lượng quái tối thiểu (+1), tối đa (+3) và giảm giãn cách spawn (-0.1s)
            _minEnemy += _minEnemyIncreasePerTier;
            _maxEnemy = Mathf.Max(_minEnemy, _maxEnemy + _maxEnemyIncreasePerTier);
            _baseSpawnInterval = Mathf.Max(_minSpawnInterval, _baseSpawnInterval - _spawnIntervalDecreasePerTier);
        }

        private int RollEnemyLevel()
        {
            // Bước 1: Quy đổi khoảng nửa mở (baseLevel + minExclusive; baseLevel + maxInclusive] sang khoảng số nguyên [minInclusive, maxInclusive]
            int minInclusive = _currentBaseLevel + _levelMinOffsetExclusive + 1;
            int maxInclusive = _currentBaseLevel + _levelMaxOffsetInclusive;
            if (maxInclusive < minInclusive)
            {
                maxInclusive = minInclusive;
            }

            // Bước 2: Random level trong khoảng hợp lệ và đảm bảo tối thiểu là cấp 1
            int rolledLevel = Random.Range(minInclusive, maxInclusive + 1);
            return Mathf.Max(1, rolledLevel);
        }

        private EnemyController AcquireEnemyInstance(EnemyController prefab, Vector3 spawnPosXZ)
        {
            // Bước 1: Kiểm tra Pool theo đúng Prefab gốc xem có quái đang rảnh để tái sử dụng không
            if (_enemyPools.TryGetValue(prefab, out Stack<EnemyController> pool))
            {
                while (pool.Count > 0)
                {
                    EnemyController pooledEnemy = pool.Pop();
                    if (pooledEnemy != null)
                    {
                        pooledEnemy.transform.SetPositionAndRotation(spawnPosXZ, Quaternion.identity);
                        pooledEnemy.gameObject.SetActive(true);
                        return pooledEnemy;
                    }
                }
            }

            // Bước 2: Tạo mới nếu Pool chưa có sẵn và ghi nhận ánh xạ về Prefab gốc
            EnemyController newInstance = Instantiate(prefab, spawnPosXZ, Quaternion.identity);
            _instanceToPrefab[newInstance] = prefab;
            return newInstance;
        }

        private void DespawnOutOfRangeEnemies()
        {
            // Bước 1: Tính bình phương bán kính thu hồi trên mặt phẳng XZ quanh Player
            float despawnRadius = _maxRadius + _despawnRadiusBuffer;
            float despawnRadiusSq = despawnRadius * despawnRadius;
            Vector3 playerPosXZ = new Vector3(_playerTransform.position.x, 0f, _playerTransform.position.z);

            for (int i = _activeEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = _activeEnemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                Vector3 enemyPosXZ = new Vector3(enemy.transform.position.x, 0f, enemy.transform.position.z);
                if ((enemyPosXZ - playerPosXZ).sqrMagnitude > despawnRadiusSq)
                {
                    // Bước 2: Thu hồi về Pool mà không gọi HandleDeath/OnEnemyDied để không tính là bị tiêu diệt
                    ReturnEnemyToPool(enemy, i);
                }
            }
        }

        private void ReturnEnemyToPool(EnemyController enemy, int activeIndex)
        {
            enemy.OnEnemyDied -= HandleEnemyDied;
            _activeEnemies.RemoveAt(activeIndex);

            enemy.PrepareForPoolReturn();
            enemy.gameObject.SetActive(false);

            if (_instanceToPrefab.TryGetValue(enemy, out EnemyController prefab) && prefab != null)
            {
                if (!_enemyPools.TryGetValue(prefab, out Stack<EnemyController> pool))
                {
                    pool = new Stack<EnemyController>();
                    _enemyPools[prefab] = pool;
                }

                pool.Push(enemy);
            }
        }

        private void TeleportOutOfRangeBosses()
        {
            // Bước 1: Kiểm tra từng Boss đang sống, nếu khoảng cách XZ tới nhân vật > _maxRadius thì dịch chuyển vào trong _minRadius
            if (_activeBosses.Count == 0 || _playerTransform == null)
            {
                return;
            }

            float maxRadiusSq = _maxRadius * _maxRadius;
            float innerSafeRadius = Mathf.Min(1.5f, _minRadius * 0.35f);
            Vector3 playerPosXZ = new Vector3(_playerTransform.position.x, 0f, _playerTransform.position.z);

            for (int i = 0; i < _activeBosses.Count; i++)
            {
                EnemyController boss = _activeBosses[i];
                if (boss == null || boss.IsDead)
                {
                    continue;
                }

                Vector3 bossPosXZ = new Vector3(boss.transform.position.x, 0f, boss.transform.position.z);
                if ((bossPosXZ - playerPosXZ).sqrMagnitude <= maxRadiusSq)
                {
                    continue;
                }

                // Bước 2: Tìm vị trí hợp lệ trên NavMesh nằm trong phạm vi [0, _minRadius] quanh nhân vật
                if (!TryFindValidNavMeshPosition(innerSafeRadius, _minRadius, out Vector3 teleportPosXZ)
                    && !TryFindValidNavMeshPosition(0f, _minRadius, out teleportPosXZ))
                {
                    continue;
                }

                if (boss.TryGetComponent<BossCombatBase>(out var bossCombat))
                {
                    bossCombat.OnTeleported(teleportPosXZ);
                }
                else
                {
                    boss.transform.position = teleportPosXZ;
                    if (boss.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled)
                    {
                        agent.Warp(teleportPosXZ);
                    }
                }
            }
        }

        private bool TryFindValidSpawnPosition(out Vector3 validPosXZ)
        {
            return TryFindValidNavMeshPosition(_minRadius, _maxRadius, out validPosXZ);
        }

        private bool TryFindValidNavMeshPosition(float minDistance, float maxDistance, out Vector3 validPosXZ)
        {
            Vector3 playerPosXZ = new Vector3(_playerTransform.position.x, 0f, _playerTransform.position.z);
            float clampedMin = Mathf.Max(0f, minDistance);
            float clampedMax = Mathf.Max(clampedMin, maxDistance);
            float minDistSq = clampedMin * clampedMin;
            float maxDistSq = clampedMax * clampedMax;

            for (int attempt = 0; attempt < _maxSpawnAttempts; attempt++)
            {
                // Bước 1: Lấy ngẫu nhiên một điểm trong vành khuyên [minDistance, maxDistance] quanh Player trên mặt phẳng XZ
                float angleRad = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(clampedMin, clampedMax);
                Vector3 offsetXZ = new Vector3(Mathf.Cos(angleRad) * radius, 0f, Mathf.Sin(angleRad) * radius);
                Vector3 candidatePosXZ = playerPosXZ + offsetXZ;

                // Bước 2: Kiểm tra điểm ứng viên có nằm trên vùng đi được của NavMesh và đúng khoảng bán kính yêu cầu hay không
                if (NavMesh.SamplePosition(candidatePosXZ, out NavMeshHit hit, _navMeshSampleRadius, NavMesh.AllAreas))
                {
                    Vector3 snappedPosXZ = new Vector3(hit.position.x, 0f, hit.position.z);
                    float distanceToPlayerSq = (snappedPosXZ - playerPosXZ).sqrMagnitude;
                    if (distanceToPlayerSq >= minDistSq && distanceToPlayerSq <= maxDistSq)
                    {
                        validPosXZ = snappedPosXZ;
                        return true;
                    }
                }
            }

            validPosXZ = Vector3.zero;
            return false;
        }

        private bool SpawnOneBoss()
        {
            // Bước 1: Chọn ngẫu nhiên một Prefab Boss hợp lệ (không giới hạn nếu Boss cũ vẫn còn sống)
            EnemyController bossPrefab = PickRandomValidPrefab(_bossPrefabs);
            if (bossPrefab == null)
            {
                return false;
            }

            // Bước 2: Tìm vị trí hợp lệ trên NavMesh trong vành khuyên [minR, maxR]
            if (!TryFindValidSpawnPosition(out Vector3 spawnPosXZ))
            {
                return false;
            }

            // Bước 3: Khởi tạo Boss với cấp độ theo cơ chế sinh level của Monster và đăng ký sự kiện tiêu diệt Boss
            EnemyController bossInstance = Instantiate(bossPrefab, spawnPosXZ, Quaternion.identity);
            int bossLevel = RollEnemyLevel();
            bossInstance.InitializeRuntimeDependencies(
                _matchStateController,
                _playerHealth,
                _playerExperience,
                bossLevel,
                isElite: false);

            bossInstance.OnEnemyDied += HandleBossDied;
            _activeBosses.Add(bossInstance);

            // Bước 4: Kích hoạt / làm mới thời gian duy trì trạng thái giảm một nửa Min/Max Monster (10s)
            _reducedSpawnTimer = _bossReducedSpawnDuration;
            OnBossSpawned?.Invoke(bossInstance);
            return true;
        }

        private EnemyController PickRandomValidPrefab(List<EnemyController> prefabs)
        {
            if (prefabs == null || prefabs.Count == 0)
            {
                return null;
            }

            int count = prefabs.Count;
            int startIndex = Random.Range(0, count);
            for (int i = 0; i < count; i++)
            {
                EnemyController candidate = prefabs[(startIndex + i) % count];
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private EnemyController PickRandomValidPrefab()
        {
            return PickRandomValidPrefab(_enemyPrefabs);
        }

        private void HandleEnemyDied(EnemyController deadEnemy)
        {
            // Bước 1: Gỡ quái đã chết khỏi danh sách theo dõi và bảng ánh xạ Pool ngay lập tức
            if (deadEnemy != null)
            {
                deadEnemy.OnEnemyDied -= HandleEnemyDied;
                _activeEnemies.Remove(deadEnemy);
                _instanceToPrefab.Remove(deadEnemy);
            }

            // Bước 2: Đếm số Monster đã tiêu diệt; đủ 30 con thì xếp hàng triệu hồi 1 Boss ngẫu nhiên
            _monsterKillsSinceLastBoss++;
            while (_monsterKillsSinceLastBoss >= _killsPerBossSpawn)
            {
                _monsterKillsSinceLastBoss -= _killsPerBossSpawn;
                _pendingBossSpawns++;
            }
        }

        private void HandleBossDied(EnemyController deadBoss)
        {
            // Bước 1: Gỡ Boss đã bị tiêu diệt khỏi danh sách theo dõi
            if (deadBoss != null)
            {
                deadBoss.OnEnemyDied -= HandleBossDied;
                _activeBosses.Remove(deadBoss);
            }

            // Bước 2: Chắc chắn thưởng cho Player +1 lượt rút thẻ buff (EXP đã được EnemyController cộng theo công thức)
            if (_buffDeckController != null)
            {
                _buffDeckController.GrantBonusPick(1);
            }

            OnBossDefeated?.Invoke(deadBoss);
        }

        private void PruneDeadOrDestroyedEnemies()
        {
            for (int i = _activeEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = _activeEnemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    if (enemy != null)
                    {
                        enemy.OnEnemyDied -= HandleEnemyDied;
                        _instanceToPrefab.Remove(enemy);
                    }

                    _activeEnemies.RemoveAt(i);
                }
            }
        }

        private void PruneDeadOrDestroyedBosses()
        {
            for (int i = _activeBosses.Count - 1; i >= 0; i--)
            {
                EnemyController boss = _activeBosses[i];
                if (boss == null || boss.IsDead)
                {
                    if (boss != null)
                    {
                        boss.OnEnemyDied -= HandleBossDied;
                    }

                    _activeBosses.RemoveAt(i);
                }
            }
        }
    }
}
