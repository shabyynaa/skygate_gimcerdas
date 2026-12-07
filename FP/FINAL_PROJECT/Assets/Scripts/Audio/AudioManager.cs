using System.Collections;
using UnityEngine;
using SkyGate.Core;
using SkyGate.EnemyAI;
using SkyGate.MathGate;
using SkyGate.World;

namespace SkyGate.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        [Header("Ghibli BGM Tracks")]
        [SerializeField] private AudioClip bgmExploration;
        [SerializeField] private AudioClip bgmBoss;
        [SerializeField] [Range(0f, 1f)] private float bgmVolume = 0.42f;
        [SerializeField] private float bgmCrossfadeSeconds = 1.6f;

        [Header("SFX Clips (Assets/Audio)")]
        [SerializeField] private AudioClip sfxSwing;
        [SerializeField] private AudioClip sfxHitImpact;
        [SerializeField] private AudioClip sfxHeavyImpact;
        [SerializeField] private AudioClip sfxDodge;
        [SerializeField] private AudioClip sfxGateChoose;
        [SerializeField] private AudioClip sfxRoomClear;
        [SerializeField] private AudioClip sfxPlayerHurt;
        [SerializeField] private AudioClip sfxEnemyDefeat;
        [SerializeField] private AudioClip sfxVictory;

        private AudioSource sfxSource;
        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private bool usingSourceA = true;
        private AudioClip currentBgmClip;
        private Coroutine crossfadeRoutine;

        private void Awake()
        {
            sfxSource = GetComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            bgmSourceA = CreateBgmSource("BGM_ChannelA");
            bgmSourceB = CreateBgmSource("BGM_ChannelB");
        }

        private void Start()
        {
            if (bgmExploration != null)
            {
                SwitchBgm(bgmExploration, instant: false);
            }
        }

        private AudioSource CreateBgmSource(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerAttackSwung += HandleAttackSwung;
            GameEvents.OnPlayerDodgeStarted += HandleDodgeStarted;
            GameEvents.OnPlayerDodgeSuccess += HandleDodgeSuccess;
            GameEvents.OnEnemyDamaged += HandleEnemyDamaged;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnMathGateChosen += HandleGateChosen;
            GameEvents.OnRoomEntered += HandleRoomEntered;
            GameEvents.OnRoomClearedWithTime += HandleRoomCleared;
            GameEvents.OnBossStateUpdated += HandleBossStateUpdated;
            GameEvents.OnBossDefeated += HandleBossDefeated;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerAttackSwung -= HandleAttackSwung;
            GameEvents.OnPlayerDodgeStarted -= HandleDodgeStarted;
            GameEvents.OnPlayerDodgeSuccess -= HandleDodgeSuccess;
            GameEvents.OnEnemyDamaged -= HandleEnemyDamaged;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnMathGateChosen -= HandleGateChosen;
            GameEvents.OnRoomEntered -= HandleRoomEntered;
            GameEvents.OnRoomClearedWithTime -= HandleRoomCleared;
            GameEvents.OnBossStateUpdated -= HandleBossStateUpdated;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        public void SwitchBgm(AudioClip targetClip, bool instant = false)
        {
            if (targetClip == null || targetClip == currentBgmClip) return;
            currentBgmClip = targetClip;

            if (crossfadeRoutine != null)
                StopCoroutine(crossfadeRoutine);

            AudioSource incoming = usingSourceA ? bgmSourceB : bgmSourceA;
            AudioSource outgoing = usingSourceA ? bgmSourceA : bgmSourceB;
            usingSourceA = !usingSourceA;

            incoming.clip = targetClip;
            incoming.time = 0f;
            incoming.Play();

            if (instant || !gameObject.activeInHierarchy)
            {
                incoming.volume = bgmVolume;
                outgoing.volume = 0f;
                outgoing.Stop();
            }
            else
            {
                crossfadeRoutine = StartCoroutine(CrossfadeRoutine(outgoing, incoming, bgmCrossfadeSeconds));
            }
        }

        private IEnumerator CrossfadeRoutine(AudioSource outgoing, AudioSource incoming, float duration)
        {
            float startOutVol = outgoing.volume;
            float elapsed = 0f;
            float dur = Mathf.Max(0.15f, duration);

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float smooth = u * u * (3f - 2f * u);
                outgoing.volume = Mathf.Lerp(startOutVol, 0f, smooth);
                incoming.volume = Mathf.Lerp(0f, bgmVolume, smooth);
                yield return null;
            }

            outgoing.volume = 0f;
            outgoing.Stop();
            incoming.volume = bgmVolume;
            crossfadeRoutine = null;
        }

        private void PlayClip(AudioClip clip, float volume = 0.75f, float pitchMin = 0.96f, float pitchMax = 1.04f)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.pitch = Random.Range(pitchMin, pitchMax);
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private void HandleRunStarted(int seed, bool ddaEnabled)
        {
            if (bgmExploration != null)
                SwitchBgm(bgmExploration);
        }

        private void HandleRoomEntered(IslandNode island)
        {
            if (island == null) return;
            if (island.EncounterType == IslandEncounterType.BossSanctum && bgmBoss != null)
                SwitchBgm(bgmBoss);
            else if (bgmExploration != null)
                SwitchBgm(bgmExploration);
        }

        private void HandleBossStateUpdated(string bossName, float currentHP, float maxHP, int phase)
        {
            if (currentHP > 0f && bgmBoss != null)
                SwitchBgm(bgmBoss);
        }

        private void HandleBossDefeated()
        {
            PlayClip(sfxVictory != null ? sfxVictory : sfxRoomClear, 0.92f, 1f, 1f);
            if (bgmExploration != null)
                SwitchBgm(bgmExploration);
        }

        private void HandleAttackSwung()
        {
            PlayClip(sfxSwing, 0.58f, 0.92f, 1.12f);
        }

        private void HandleDodgeStarted()
        {
            PlayClip(sfxDodge, 0.62f, 0.96f, 1.08f);
        }

        private void HandleDodgeSuccess()
        {
            PlayClip(sfxDodge, 0.72f, 1.12f, 1.22f);
        }

        private void HandleEnemyDamaged(EnemyBrain enemy, DamageInfo info, bool wasStunned)
        {
            PlayClip(info.isCritical || wasStunned ? sfxHeavyImpact : sfxHitImpact, 0.78f, 0.92f, 1.08f);
        }

        private void HandleEnemyKilled(EnemyBrain enemy)
        {
            PlayClip(sfxEnemyDefeat != null ? sfxEnemyDefeat : sfxHeavyImpact, 0.72f, 0.95f, 1.08f);
        }

        private void HandlePlayerDamaged(float amount, float remainingHP, float shield)
        {
            PlayClip(sfxPlayerHurt, 0.85f, 0.95f, 1.05f);
        }

        private void HandleGateChosen(MathGateDoor door, bool isRisky)
        {
            PlayClip(sfxGateChoose, 0.85f, isRisky ? 1.08f : 0.96f, isRisky ? 1.14f : 1.02f);
        }

        private void HandleRoomCleared(IslandNode node, float clearTime)
        {
            PlayClip(sfxRoomClear, 0.88f, 1f, 1f);
        }
    }
}
