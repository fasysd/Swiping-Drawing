using System;
using UnityEngine;

namespace Swiping.WorldCurve
{
    public enum WorldCurveAxisMode
    {
        Disabled = 0,
        Symmetric = 1,
        PositiveOnly = 2,
        NegativeOnly = 3
    }

    public enum WorldCurveFocusMode
    {
        CameraRayGroundIntersection = 0,
        CameraOffset = 1,
        WorldPoint = 2
    }

    public enum WorldCurveAxisAlignment
    {
        CameraAligned = 0,
        CustomYaw = 1
    }

    [Serializable]
    public struct WorldCurveAxisSettings
    {
        [Tooltip("Chế độ cong cho trục này: Disabled (tắt), Symmetric (cong đối xứng 2 phía kiểu cũ), PositiveOnly (chỉ cong phía dương kiểu 1 phía), NegativeOnly (chỉ cong phía âm).")]
        [SerializeField] private WorldCurveAxisMode _mode;

        [Tooltip("Bán kính hình trụ uốn cong (càng nhỏ thì thế giới cong càng gắt).")]
        [Min(5f)]
        [SerializeField] private float _radius;

        [Tooltip("Độ dời điểm bắt đầu uốn cong tính từ tâm Camera theo trục này (mét).")]
        [SerializeField] private float _startOffset;

        [Tooltip("Góc cong tối đa theo mỗi phía (độ) để tránh cuộn gập ngược ra sau.")]
        [Range(5f, 89f)]
        [SerializeField] private float _maxAngleDegrees;

        public WorldCurveAxisMode Mode
        {
            get => _mode;
            set => _mode = value;
        }

        public float Radius
        {
            get => _radius;
            set => _radius = Mathf.Max(5f, value);
        }

        public float StartOffset
        {
            get => _startOffset;
            set => _startOffset = value;
        }

        public float MaxAngleDegrees
        {
            get => _maxAngleDegrees;
            set => _maxAngleDegrees = Mathf.Clamp(value, 5f, 89f);
        }

        public float MaxAngleRadians => Mathf.Clamp(_maxAngleDegrees, 5f, 89f) * Mathf.Deg2Rad;

        public bool IsActive => _mode != WorldCurveAxisMode.Disabled && _radius > 0.01f;

        public WorldCurveAxisSettings(
            WorldCurveAxisMode mode,
            float radius = 60f,
            float startOffset = 0f,
            float maxAngleDegrees = 88.8f)
        {
            _mode = mode;
            _radius = Mathf.Max(5f, radius);
            _startOffset = startOffset;
            _maxAngleDegrees = Mathf.Clamp(maxAngleDegrees, 5f, 89f);
        }

        public void Sanitize()
        {
            // Bước 1: Chuẩn hóa bán kính tối thiểu và góc cong tối đa an toàn
            if (_radius < 5f)
            {
                _radius = _radius <= 0.001f ? 60f : 5f;
            }

            if (_maxAngleDegrees < 5f)
            {
                _maxAngleDegrees = _maxAngleDegrees <= 0.001f ? 88.8f : 5f;
            }
            else if (_maxAngleDegrees > 89f)
            {
                _maxAngleDegrees = 89f;
            }
        }

        public Vector4 ToShaderVector()
        {
            // Bước 1: Đóng gói cấu hình trục thành Vector4 (mode, radius, startOffset, maxAngleRad) cho HLSL
            return new Vector4(
                (float)_mode,
                Mathf.Max(0.01f, _radius),
                _startOffset,
                MaxAngleRadians);
        }

        public static WorldCurveAxisSettings CreateDisabled()
        {
            return new WorldCurveAxisSettings(WorldCurveAxisMode.Disabled, 60f, 0f, 88.8f);
        }

        public static WorldCurveAxisSettings CreateOneSidedPositive(float radius = 60f, float startOffset = 5f, float maxAngleDegrees = 88.8f)
        {
            return new WorldCurveAxisSettings(WorldCurveAxisMode.PositiveOnly, radius, startOffset, maxAngleDegrees);
        }

        public static WorldCurveAxisSettings CreateSymmetric(float radius = 45f, float startOffset = 0f, float maxAngleDegrees = 88.8f)
        {
            return new WorldCurveAxisSettings(WorldCurveAxisMode.Symmetric, radius, startOffset, maxAngleDegrees);
        }
    }
}
