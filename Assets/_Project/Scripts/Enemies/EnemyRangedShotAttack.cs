using System.Collections.Generic;
using Swiping.Audio;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyRangedShotAttack : EnemyAttackBehaviourBase
    {
        [Header("Ranged Attack References")]
        [SerializeField] private EnemyProjectile _projectilePrefab;
        [SerializeField] private LayerMask _obstacleLayerMask;

        [Header("Ranged Attack Settings")]
        [SerializeField] private float _lungeDistance = 0.45f;
        [SerializeField] private float _projectileSpeed = 7.5f;
        [SerializeField] private float _castCheckHeight = 0.55f;

        [Header("Homing Settings")]
        [SerializeField] private bool _enableHoming;
        [SerializeField] private float _homingTurnSpeedDeg = 45f;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _projectileLaunchClip;

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra Prefab đạn thật và AudioSource từ Inspector
            if (_projectilePrefab == null || _audioSource == null)
            {
                Debug.LogError($"[{nameof(EnemyRangedShotAttack)}] Thiếu _projectilePrefab hoặc _audioSource trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
            }
        }

        protected override bool CanExecuteAttack()
        {
            // Bước 1: Kiểm tra tầm nhìn thẳng tới mục tiêu có bị vật cản che khuất hay không
            Transform targetTf = _rangeSensor.CurrentTargetTransform;
            if (targetTf == null)
            {
                return false;
            }

            Vector3 origin = transform.position + Vector3.up * _castCheckHeight;
            Vector3 targetPos = targetTf.position + Vector3.up * _castCheckHeight;
            return !Physics.Linecast(origin, targetPos, _obstacleLayerMask);
        }

        protected override void ExecuteAttack()
        {
            // Bước 1: Lấy vị trí mục tiêu và xoay hướng nhìn về phía mục tiêu
            Transform targetTf = _rangeSensor.CurrentTargetTransform;
            if (targetTf == null)
            {
                return;
            }

            FaceTarget(targetTf.position);
            Vector3 shotDirectionXZ = targetTf.position - transform.position;
            shotDirectionXZ.y = 0f;
            if (shotDirectionXZ.sqrMagnitude < 0.001f)
            {
                shotDirectionXZ = Vector3.forward;
            }
            shotDirectionXZ.Normalize();

            // Bước 2: Lao một đoạn ngắn về hướng mục tiêu rồi bắn đạn thật tại đỉnh cú lao
            _enemyController.SetAttacking(true);
            CooldownRemaining = _attackCooldown;
            Vector3 shortLungeTarget = transform.position + shotDirectionXZ * _lungeDistance;

            _lungeMotion.PlayLunge(
                shortLungeTarget,
                onReachApex: () =>
                {
                    // Bước 3: Sinh đối tượng đạn thật tại độ cao _castCheckHeight và bắn thẳng theo hướng mục tiêu
                    if (!_enemyController.IsDead && _projectilePrefab != null)
                    {
                        Vector3 spawnPos = transform.position + shotDirectionXZ * 0.45f + Vector3.up * _castCheckHeight;
                        EnemyProjectile projectile = Instantiate(_projectilePrefab, spawnPos, Quaternion.identity);
                        projectile.Initialize(
                            shotDirectionXZ,
                            _projectileSpeed,
                            _enemyController.CurrentATK,
                            _enemyController.CurrentLevel,
                            _enemyController.MatchStateController,
                            homingTarget: _enableHoming ? targetTf : null,
                            homingTurnSpeedDeg: _enableHoming ? _homingTurnSpeedDeg : 0f);

                        LocalAudioUtility.TryPlayThrottled(_audioSource, _projectileLaunchClip, _lastPlayedSfxTimes, 0.1f, 0.6f, 0.95f, 1.05f);
                    }
                },
                onCompleted: () =>
                {
                    // Bước 4: Mở lại di chuyển sau khi rụt về vị trí gốc
                    _enemyController.SetAttacking(false);
                });
        }
    }
}
