using System.Collections.Generic;
using Swiping.Core;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private List<EnemyController> _enemyPrefabs = new List<EnemyController>();

        [Header("Spawn Radius (XZ Plane)")]
        [SerializeField] private float _minRadius = 6f;
        [SerializeField] private float _maxRadius = 11f;

        [Header("Population Bounds")]
        [SerializeField] private int _minEnemy = 4;
        [SerializeField] private int _maxEnemy = 14;
        [SerializeField] private float _baseSpawnInterval = 2.5f;

        [Header("Enemy Scaling")]
        [SerializeField] private int _startingEnemyLevel = 1;
        [SerializeField] [Range(0f, 1f)] private float _eliteChance = 0.10f;

        private readonly List<EnemyController> _activeEnemies = new List<EnemyController>();
        private float _spawnTimer;

        public int ActiveEnemyCount => _activeEnemies.Count;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerTransform == null || _playerHealth == null || _playerExperience == null)
            {
                Debug.LogError($"[{nameof(EnemySpawner)}] Thiếu tham chiếu (_matchStateController, _playerTransform, _playerHealth hoặc _playerExperience) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_enemyPrefabs == null || _enemyPrefabs.Count == 0)
            {
                Debug.LogError($"[{nameof(EnemySpawner)}] Danh sách _enemyPrefabs đang trống trên {gameObject.name}. Hãy gán ít nhất 1 Prefab quái.", this);
                enabled = false;
                return;
            }

            // Bước 2: Đảm bảo ngưỡng bán kính và số lượng hợp lệ
            _minRadius = Mathf.Max(0.5f, _minRadius);
            _maxRadius = Mathf.Max(_minRadius, _maxRadius);
            _minEnemy = Mathf.Max(0, _minEnemy);
            _maxEnemy = Mathf.Max(_minEnemy, _maxEnemy);
            _baseSpawnInterval = Mathf.Max(0.1f, _baseSpawnInterval);
            _spawnTimer = 0f;
        }

        private void Update()
        {
            // Bước 1: Chỉ spawn quái khi trận đấu đang ở trạng thái Playing
            if (_matchStateController.CurrentState != MatchState.Playing)
            {
                return;
            }

            // Bước 2: Dọn dẹp tham chiếu quái đã bị hủy khỏi danh sách theo dõi
            PruneDeadOrDestroyedEnemies();

            // Bước 3: Nếu số lượng nhỏ hơn minEnemy thì lập tức spawn thêm cho đủ
            while (_activeEnemies.Count < _minEnemy)
            {
                SpawnOneEnemy();
                _spawnTimer = 0f;
            }

            // Bước 4: Nếu đã đạt hoặc vượt maxEnemy thì không spawn thêm nữa
            if (_activeEnemies.Count >= _maxEnemy)
            {
                _spawnTimer = 0f;
                return;
            }

            // Bước 5: Ở khoảng giữa [minEnemy, maxEnemy), tính tốc độ spawn (càng gần minEnemy càng nhanh, tối đa x2)
            float currentInterval = ComputeCurrentSpawnInterval(_activeEnemies.Count);
            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= currentInterval)
            {
                _spawnTimer -= currentInterval;
                SpawnOneEnemy();
            }
        }

        private float ComputeCurrentSpawnInterval(int currentCount)
        {
            // Bước 1: Tính độ gần với minEnemy trong khoảng [0..1] (1 khi tại minEnemy, 0 khi tiến tới maxEnemy)
            if (_maxEnemy <= _minEnemy)
            {
                return _baseSpawnInterval * 0.5f;
            }

            float normalizedFromMin = Mathf.Clamp01((float)(currentCount - _minEnemy) / (_maxEnemy - _minEnemy));
            float proximityToMin = 1f - normalizedFromMin;

            // Bước 2: Hệ số tốc độ tăng từ 1.0x lên tối đa 2.0x khi càng gần minEnemy
            float speedMultiplier = Mathf.Lerp(1f, 2f, proximityToMin);
            return _baseSpawnInterval / speedMultiplier;
        }

        private void SpawnOneEnemy()
        {
            // Bước 1: Chọn ngẫu nhiên một Prefab quái hợp lệ từ danh sách
            EnemyController prefab = PickRandomValidPrefab();
            if (prefab == null)
            {
                return;
            }

            // Bước 2: Tính vị trí spawn ngẫu nhiên trong vành khuyên [minR, maxR] quanh Player trên mặt phẳng XZ
            float angleRad = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(_minRadius, _maxRadius);
            Vector3 offsetXZ = new Vector3(Mathf.Cos(angleRad) * radius, 0f, Mathf.Sin(angleRad) * radius);
            Vector3 spawnPosXZ = new Vector3(_playerTransform.position.x, 0f, _playerTransform.position.z) + offsetXZ;

            // Bước 3: Sinh quái, truyền các tham chiếu trận đấu và đăng ký sự kiện chết
            EnemyController instance = Instantiate(prefab, spawnPosXZ, Quaternion.identity);
            bool isElite = Random.value < _eliteChance;
            instance.InitializeRuntimeDependencies(
                _matchStateController,
                _playerHealth,
                _playerExperience,
                _startingEnemyLevel,
                isElite);

            instance.OnEnemyDied += HandleEnemyDied;
            _activeEnemies.Add(instance);
        }

        private EnemyController PickRandomValidPrefab()
        {
            int count = _enemyPrefabs.Count;
            int startIndex = Random.Range(0, count);
            for (int i = 0; i < count; i++)
            {
                EnemyController candidate = _enemyPrefabs[(startIndex + i) % count];
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private void HandleEnemyDied(EnemyController deadEnemy)
        {
            // Bước 1: Gỡ quái đã chết khỏi danh sách theo dõi ngay lập tức
            if (deadEnemy != null)
            {
                deadEnemy.OnEnemyDied -= HandleEnemyDied;
                _activeEnemies.Remove(deadEnemy);
            }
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
                    }

                    _activeEnemies.RemoveAt(i);
                }
            }
        }
    }
}
