using System.Collections.Generic;
using UnityEngine;

namespace Swiping.Audio
{
    public static class LocalAudioUtility
    {
        public static void PlayOneShot(
            AudioSource source,
            AudioClip clip,
            float volumeScale = 1f,
            float pitchMin = 1f,
            float pitchMax = 1f)
        {
            // Bước 1: Bỏ qua nếu AudioSource hoặc AudioClip không hợp lệ
            if (source == null || clip == null)
            {
                return;
            }

            // Bước 2: Áp dụng biến thiên pitch (kết hợp hệ số giảm tốc nếu có) và nhân với hệ số âm lượng SFX chung
            float basePitch = Mathf.Approximately(pitchMin, pitchMax) ? pitchMin : Random.Range(pitchMin, pitchMax);
            float globalPitchScale = GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxPitchMultiplier : 1f;
            float globalSfxScale = GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxVolumeMultiplier : 1f;
            source.pitch = basePitch * globalPitchScale;
            source.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * globalSfxScale);
        }

        public static bool TryPlayThrottled(
            AudioSource source,
            AudioClip clip,
            Dictionary<AudioClip, float> lastPlayedTimes,
            float minInterval,
            float volumeScale = 1f,
            float pitchMin = 1f,
            float pitchMax = 1f)
        {
            // Bước 1: Kiểm tra nguồn phát, clip và ngưỡng giãn cách chống spam theo thời gian thực
            if (source == null || clip == null)
            {
                return false;
            }

            float now = Time.unscaledTime;
            if (minInterval > 0f && lastPlayedTimes != null
                && lastPlayedTimes.TryGetValue(clip, out float lastTime)
                && now - lastTime < minInterval)
            {
                return false;
            }

            if (lastPlayedTimes != null)
            {
                lastPlayedTimes[clip] = now;
            }

            // Bước 2: Phát clip một lần trên chính AudioSource của đối tượng
            PlayOneShot(source, clip, volumeScale, pitchMin, pitchMax);
            return true;
        }

        public static AudioClip PickRandomClip(AudioClip[] clips)
        {
            // Bước 1: Chọn ngẫu nhiên một AudioClip khác null trong mảng
            if (clips == null || clips.Length == 0)
            {
                return null;
            }

            int startIdx = Random.Range(0, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip candidate = clips[(startIdx + i) % clips.Length];
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        public static void PlayRandomOneShot(
            AudioSource source,
            AudioClip[] clips,
            Dictionary<AudioClip, float> lastPlayedTimes = null,
            float minInterval = 0f,
            float volumeScale = 1f,
            float pitchMin = 0.95f,
            float pitchMax = 1.05f)
        {
            // Bước 1: Chọn ngẫu nhiên clip hợp lệ và phát qua TryPlayThrottled
            AudioClip chosen = PickRandomClip(clips);
            if (chosen == null)
            {
                return;
            }

            if (minInterval > 0f && lastPlayedTimes != null)
            {
                TryPlayThrottled(source, chosen, lastPlayedTimes, minInterval, volumeScale, pitchMin, pitchMax);
            }
            else
            {
                PlayOneShot(source, chosen, volumeScale, pitchMin, pitchMax);
            }
        }
    }
}
