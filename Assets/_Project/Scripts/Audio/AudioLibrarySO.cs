using UnityEngine;

namespace Swiping.Audio
{
    [CreateAssetMenu(fileName = "GameAudioLibrary", menuName = "Swiping/Audio/Game Audio Library")]
    public class AudioLibrarySO : ScriptableObject
    {
        [Header("BGM & Ambient")]
        [SerializeField] private AudioClip _bgmDay;
        [SerializeField] private AudioClip _bgmNight;
        [SerializeField] private AudioClip _bgmBoss;
        [SerializeField] private AudioClip _ambientNightWind;

        [Header("Jingles & Alerts")]
        [SerializeField] private AudioClip _jingleLevelUp;
        [SerializeField] private AudioClip _jingleGameOver;
        [SerializeField] private AudioClip _jingleBossDefeated;
        [SerializeField] private AudioClip _alertBossSpawn;
        [SerializeField] private AudioClip _alertPendingBuff;

        [Header("UI & Buff Cards")]
        [SerializeField] private AudioClip _uiHover;
        [SerializeField] private AudioClip _uiConfirm;
        [SerializeField] private AudioClip _uiCancel;
        [SerializeField] private AudioClip _uiDenied;
        [SerializeField] private AudioClip _uiPause;
        [SerializeField] private AudioClip _uiUnpause;
        [SerializeField] private AudioClip _uiCardFlip;
        [SerializeField] private AudioClip _uiCardSlide;
        [SerializeField] private AudioClip _uiBuffStat;
        [SerializeField] private AudioClip _uiBuffSkill;
        [SerializeField] private AudioClip _uiBuffUtility;

        [Header("Core Combat & Movement")]
        [SerializeField] private AudioClip[] _slashClips;
        [SerializeField] private AudioClip[] _enemyHitClips;
        [SerializeField] private AudioClip _critHitClip;
        [SerializeField] private AudioClip _playerHitClip;
        [SerializeField] private AudioClip _shieldBlockClip;
        [SerializeField] private AudioClip _shieldGainClip;
        [SerializeField] private AudioClip _healClip;
        [SerializeField] private AudioClip _statusDebuffClip;
        [SerializeField] private AudioClip _enemyDeathClip;
        [SerializeField] private AudioClip _enemyProjectileLaunchClip;
        [SerializeField] private AudioClip _playerStepClip;
        [SerializeField] private AudioClip _drawPaintbrushLoopClip;

        [Header("Skills (Draw & Slash)")]
        [SerializeField] private AudioClip _skillAstralStarfallLoop;
        [SerializeField] private AudioClip _skillAstralStarfallFinal;
        [SerializeField] private AudioClip _skillSolarPillarCast;
        [SerializeField] private AudioClip _skillCrimsonConvergenceCast;
        [SerializeField] private AudioClip _skillTidalGeyserPull;
        [SerializeField] private AudioClip _skillTidalGeyserErupt;
        [SerializeField] private AudioClip _skillVoidAbsorb;
        [SerializeField] private AudioClip _skillVoidVortexExplode;
        [SerializeField] private AudioClip _skillBlazingTrailFire;
        [SerializeField] private AudioClip _skillLightningZap;
        [SerializeField] private AudioClip _skillSoulHarvestSpawn;

        [Header("Bosses")]
        [SerializeField] private AudioClip _bossGiantSlimeJump;
        [SerializeField] private AudioClip _bossGiantSlimeSlam;
        [SerializeField] private AudioClip _bossGiantFrogJump;
        [SerializeField] private AudioClip _bossGiantFrogCharge;
        [SerializeField] private AudioClip[] _bossGiantFrogRoarClips;
        [SerializeField] private AudioClip _bossGiantFlamBurn;
        [SerializeField] private AudioClip _bossGiantFlamDash;
        [SerializeField] private AudioClip _bossGiantFlamEnlarge;

        public AudioClip BgmDay => _bgmDay;
        public AudioClip BgmNight => _bgmNight;
        public AudioClip BgmBoss => _bgmBoss;
        public AudioClip AmbientNightWind => _ambientNightWind;

        public AudioClip JingleLevelUp => _jingleLevelUp;
        public AudioClip JingleGameOver => _jingleGameOver;
        public AudioClip JingleBossDefeated => _jingleBossDefeated;
        public AudioClip AlertBossSpawn => _alertBossSpawn;
        public AudioClip AlertPendingBuff => _alertPendingBuff;

        public AudioClip UiHover => _uiHover;
        public AudioClip UiConfirm => _uiConfirm;
        public AudioClip UiCancel => _uiCancel;
        public AudioClip UiDenied => _uiDenied;
        public AudioClip UiPause => _uiPause;
        public AudioClip UiUnpause => _uiUnpause;
        public AudioClip UiCardFlip => _uiCardFlip;
        public AudioClip UiCardSlide => _uiCardSlide;
        public AudioClip UiBuffStat => _uiBuffStat;
        public AudioClip UiBuffSkill => _uiBuffSkill;
        public AudioClip UiBuffUtility => _uiBuffUtility;

        public AudioClip[] SlashClips => _slashClips;
        public AudioClip[] EnemyHitClips => _enemyHitClips;
        public AudioClip CritHitClip => _critHitClip;
        public AudioClip PlayerHitClip => _playerHitClip;
        public AudioClip ShieldBlockClip => _shieldBlockClip;
        public AudioClip ShieldGainClip => _shieldGainClip;
        public AudioClip HealClip => _healClip;
        public AudioClip StatusDebuffClip => _statusDebuffClip;
        public AudioClip EnemyDeathClip => _enemyDeathClip;
        public AudioClip EnemyProjectileLaunchClip => _enemyProjectileLaunchClip;
        public AudioClip PlayerStepClip => _playerStepClip;
        public AudioClip DrawPaintbrushLoopClip => _drawPaintbrushLoopClip;

        public AudioClip SkillAstralStarfallLoop => _skillAstralStarfallLoop;
        public AudioClip SkillAstralStarfallFinal => _skillAstralStarfallFinal;
        public AudioClip SkillSolarPillarCast => _skillSolarPillarCast;
        public AudioClip SkillCrimsonConvergenceCast => _skillCrimsonConvergenceCast;
        public AudioClip SkillTidalGeyserPull => _skillTidalGeyserPull;
        public AudioClip SkillTidalGeyserErupt => _skillTidalGeyserErupt;
        public AudioClip SkillVoidAbsorb => _skillVoidAbsorb;
        public AudioClip SkillVoidVortexExplode => _skillVoidVortexExplode;
        public AudioClip SkillBlazingTrailFire => _skillBlazingTrailFire;
        public AudioClip SkillLightningZap => _skillLightningZap;
        public AudioClip SkillSoulHarvestSpawn => _skillSoulHarvestSpawn;

        public AudioClip BossGiantSlimeJump => _bossGiantSlimeJump;
        public AudioClip BossGiantSlimeSlam => _bossGiantSlimeSlam;
        public AudioClip BossGiantFrogJump => _bossGiantFrogJump;
        public AudioClip BossGiantFrogCharge => _bossGiantFrogCharge;
        public AudioClip[] BossGiantFrogRoarClips => _bossGiantFrogRoarClips;
        public AudioClip BossGiantFlamBurn => _bossGiantFlamBurn;
        public AudioClip BossGiantFlamDash => _bossGiantFlamDash;
        public AudioClip BossGiantFlamEnlarge => _bossGiantFlamEnlarge;
    }
}
