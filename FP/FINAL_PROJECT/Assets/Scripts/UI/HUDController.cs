using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using SkyGate.Core;
using SkyGate.World;

namespace SkyGate.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Top-Left Vital & Stats Panel")]
        [SerializeField] private Image hpFillBar;
        [SerializeField] private Image shieldFillBar;
        [SerializeField] private TMP_Text hpValueText;
        [SerializeField] private TMP_Text livesValueText;
        [SerializeField] private TMP_Text statsLineText;

        [Header("Top-Center Room Progress Banner")]
        [SerializeField] private TMP_Text islandDepthText;
        [SerializeField] private TMP_Text objectiveBannerText;
        [SerializeField] private Image objectiveProgressFill;

        [Header("Aesthetic Studio Ghibli Challenge Briefing Card ([H] Toggle)")]
        [SerializeField] private GameObject briefingCardRoot;
        [SerializeField] private CanvasGroup briefingCanvasGroup;
        [SerializeField] private Image briefingAccentBar;
        [SerializeField] private TMP_Text briefingBadgeText;
        [SerializeField] private TMP_Text briefingTitleText;
        [SerializeField] private TMP_Text briefingBodyText;
        [SerializeField] private TMP_Text briefingFooterText;

        [Header("Bottom-Center Interaction Prompt")]
        [SerializeField] private GameObject interactionPromptRoot;
        [SerializeField] private TMP_Text interactionPromptText;

        private float briefingTimer;
        private bool briefingPinnedByUser;
        private float targetProgressRatio;
        private float displayedProgressRatio;
        private IslandNode currentIsland;

        private void OnEnable()
        {
            GameEvents.OnPlayerStatsDetailed += HandlePlayerStatsChanged;
            GameEvents.OnRoomEntered += HandleRoomEntered;
            GameEvents.OnRoomClearedWithTime += HandleRoomCleared;
            GameEvents.OnObjectiveProgressUpdated += HandleObjectiveUpdated;
            GameEvents.OnInteractionPromptChanged += HandleInteractionPromptChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerStatsDetailed -= HandlePlayerStatsChanged;
            GameEvents.OnRoomEntered -= HandleRoomEntered;
            GameEvents.OnRoomClearedWithTime -= HandleRoomCleared;
            GameEvents.OnObjectiveProgressUpdated -= HandleObjectiveUpdated;
            GameEvents.OnInteractionPromptChanged -= HandleInteractionPromptChanged;
        }

        private void Start()
        {
            if (interactionPromptRoot != null)
                interactionPromptRoot.SetActive(false);

            if (objectiveProgressFill != null)
                objectiveProgressFill.fillAmount = 0f;

            // Show welcoming initial briefing ONLY if player has not yet entered Stage 1 arena
            if (briefingCardRoot != null && currentIsland == null)
            {
                ShowBriefing(
                    "SELAMAT DATANG  •  SKYGATE TACTICS",
                    "MULAI PETUALANGAN DI TAMAN LANGIT",
                    "• Gerak pakai [WASD], putar kamera pakai [Tombol Panah], serang [Klik Kiri], dodge [Space].\n• Setiap kali kamu menyerang [Klik Kiri], semua Sky Spirits ikut menembakkan Burst Volley!",
                    new Color(0.28f, 0.88f, 0.84f, 1f),
                    5.5f
                );
            }
        }

        private void Update()
        {
            // Toggle Challenge Briefing Card anytime with [H]
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame && briefingCardRoot != null)
            {
                if (briefingCardRoot.activeSelf && (briefingPinnedByUser || briefingTimer > 0.2f))
                {
                    briefingPinnedByUser = false;
                    briefingTimer = 0f;
                    briefingCardRoot.SetActive(false);
                }
                else
                {
                    if (currentIsland != null)
                        ShowIslandChallengeBriefing(currentIsland, 999f);
                    briefingPinnedByUser = true;
                    briefingCardRoot.SetActive(true);
                    if (briefingCanvasGroup != null) briefingCanvasGroup.alpha = 1f;
                }
            }

            // Smooth objective progress bar interpolation (Image.Type.Filled fills cleanly left-to-right!)
            if (objectiveProgressFill != null)
            {
                displayedProgressRatio = Mathf.MoveTowards(displayedProgressRatio, targetProgressRatio, Time.deltaTime * 2.2f);
                objectiveProgressFill.fillAmount = displayedProgressRatio;
                objectiveProgressFill.transform.localScale = Vector3.one;
                objectiveProgressFill.color = displayedProgressRatio >= 0.99f
                    ? new Color(0.38f, 0.86f, 0.44f, 1f)
                    : new Color(0.32f, 0.88f, 0.80f, 1f);
            }

            // Smooth fade-in / fade-out for Challenge Briefing Card
            if (briefingCardRoot != null && briefingCardRoot.activeSelf && !briefingPinnedByUser)
            {
                briefingTimer -= Time.deltaTime;
                if (briefingCanvasGroup != null)
                {
                    if (briefingTimer <= 0f)
                    {
                        briefingCanvasGroup.alpha = 0f;
                        briefingCardRoot.SetActive(false);
                    }
                    else if (briefingTimer < 0.55f)
                    {
                        briefingCanvasGroup.alpha = Mathf.Clamp01(briefingTimer / 0.55f);
                    }
                    else
                    {
                        briefingCanvasGroup.alpha = Mathf.MoveTowards(briefingCanvasGroup.alpha, 1f, Time.deltaTime * 4.5f);
                    }
                }
                else if (briefingTimer <= 0f)
                {
                    briefingCardRoot.SetActive(false);
                }
            }
        }

        private void HandlePlayerStatsChanged(
            float currentHP,
            float maxHP,
            float currentShield,
            int remainingLives,
            float attackDamage,
            float moveSpeed,
            float attackSpeedMult)
        {
            float hpRatio = maxHP > 0f ? Mathf.Clamp01(currentHP / maxHP) : 0f;
            float shieldRatio = maxHP > 0f ? Mathf.Clamp01(currentShield / (maxHP * 0.5f)) : 0f;

            if (hpFillBar != null)
            {
                hpFillBar.fillAmount = hpRatio;
                hpFillBar.transform.localScale = new Vector3(hpRatio, 1f, 1f);
            }
            if (shieldFillBar != null)
            {
                shieldFillBar.fillAmount = shieldRatio;
                shieldFillBar.transform.localScale = new Vector3(shieldRatio, 1f, 1f);
            }

            if (hpValueText != null)
            {
                string shieldSuffix = currentShield > 0.5f ? $" (+{Mathf.RoundToInt(currentShield)} SHD)" : "";
                hpValueText.text = $"HP: {Mathf.CeilToInt(currentHP)} / {Mathf.RoundToInt(maxHP)}{shieldSuffix}";
            }

            if (livesValueText != null)
            {
                string hearts = new string('*', Mathf.Clamp(remainingLives, 0, 5));
                livesValueText.text = $"LIVES: {remainingLives} [{hearts}]";
            }

            if (statsLineText != null)
            {
                var squad = FindAnyObjectByType<SkyGate.Player.PlayerSpiritSquad>();
                int spirits = squad != null ? squad.SpiritCount : 1;
                statsLineText.text = $"SPIRITS: {spirits}  |  ATK: {Mathf.RoundToInt(attackDamage)}  |  SPD: {moveSpeed:F1}";
            }
        }

        private void HandleRoomEntered(IslandNode node)
        {
            if (node == null) return;
            currentIsland = node;
            targetProgressRatio = 0f;
            displayedProgressRatio = 0f;

            if (islandDepthText != null)
            {
                islandDepthText.text = $"STAGE {node.Depth + 1} / 4  •  {GetFriendlyChallengeTitle(node.EncounterType)}";
            }

            briefingPinnedByUser = false;
            ShowIslandChallengeBriefing(node, 7.5f);
        }

        private void HandleRoomCleared(IslandNode node, float clearTime)
        {
            targetProgressRatio = 1f;
            briefingPinnedByUser = false;

            if (node != null && node.EncounterType == IslandEncounterType.BossSanctum)
            {
                ShowBriefing(
                    "KEMENANGAN  •  STAGE 4 / 4",
                    "CELESTIAL ZEPHYR DIKALAHKAN!",
                    "• Dekati Peti Kemenangan di tengah Paviliun Matahari dan tekan [E] untuk menamatkan permainan!",
                    new Color(1.0f, 0.80f, 0.28f, 1f),
                    5.5f
                );
            }
            else
            {
                ShowBriefing(
                    $"PULAU SELESAI!  •  WAKTU {clearTime:F1} DETIK",
                    "PILIH PORTAL MATHGATE DI DEPAN",
                    "• Jalan menembus salah satu dari 2 Portal Bunga di sisi utara pulau untuk mengambil buff-nya!\n• Baca efek di tiap portal (Spirits / ATK / HP / SPD) lalu seberangi jembatannya ke Stage berikutnya!",
                    new Color(0.36f, 0.86f, 0.44f, 1f),
                    5.5f
                );
            }
        }

        private void ShowIslandChallengeBriefing(IslandNode node, float duration)
        {
            string badge = $"STAGE {node.Depth + 1} / 4  •  PANDUAN CHALLENGE";
            string title;
            string body;
            Color accent;

            switch (node.EncounterType)
            {
                case IslandEncounterType.SunBeaconSanctuary:
                    title = "SUN BEACON RITUAL  (TIMER 12 DETIK)";
                    body = "• Dekati Mercusuar Cahaya lalu tekan [E] untuk menyalakannya.\n• HATI-HATI: Setelah Beacon #1 menyala, kamu hanya punya 12 DETIK untuk nyalakan sisanya sebelum padam lagi!";
                    accent = new Color(1.0f, 0.74f, 0.14f, 1f);
                    break;

                case IslandEncounterType.StormSurgeTower:
                    title = "STORM SURGE TOWER  (KRISTAL PEMANGGIL)";
                    body = "• PRIORITAS: Hancurkan semua Storm Crystal bercahaya dengan serangan [Klik Kiri]!\n• Jika dibiarkan, kristal menjatuhkan petir merah & memanggil musuh baru setiap 10 detik!";
                    accent = new Color(0.76f, 0.48f, 1.0f, 1f);
                    break;

                case IslandEncounterType.ColossusArena:
                    title = "COLOSSUS ARENA  (ARMOR GOLEM)";
                    body = "• Armor Blossom Golem sangat keras! Aktifkan 2 Rune Anchor [E] (atau pancing menabrak Pilar).\n• Setelah Armor pecah, serang habis-habisan selama 14 DETIK sebelum Armor aktif kembali!";
                    accent = new Color(0.42f, 0.86f, 0.42f, 1f);
                    break;

                case IslandEncounterType.WindSanctuary:
                    title = "WIND SANCTUARY  (TAHAN LINGKARAN ANGIN)";
                    body = "• Berdiri di dalam Lingkaran Angin Bercahaya sampai charge mencapai 100%!\n• Jangan keluar terlalu lama agar progress tidak turun — siapkan dodge [Space] saat ambush di 50%!";
                    accent = new Color(0.24f, 0.90f, 0.88f, 1f);
                    break;

                case IslandEncounterType.BossSanctum:
                    title = "BOSS SANCTUM  —  CELESTIAL ZEPHYR (2 FASE)";
                    body = "• Kalahkan Celestial Zephyr! Serang [Klik Kiri] agar semua Sky Spirits menembakkan Burst Volley!\n• Saat HP Boss < 50%, FASE BADAI aktif (muncul Gale Bird & 2 Storm Crystal) — hancurkan kristal dulu!";
                    accent = new Color(0.96f, 0.36f, 0.42f, 1f);
                    break;

                default: // StartingSkirmish / Skirmish
                    title = "SKY SKIRMISH  (2 WAVE SERANGAN)";
                    body = "• Kalahkan seluruh musuh di Wave 1 — lalu bersiap menghadapi Wave 2 yang datang dari sisi samping!\n• Manfaatkan pohon & batu sebagai pelindung, dodge [Space], dan serang [Klik Kiri] untuk Volley Sky Spirits!";
                    accent = new Color(0.32f, 0.86f, 0.92f, 1f);
                    break;
            }

            ShowBriefing(badge, title, body, accent, duration);
        }

        private void ShowBriefing(string badge, string title, string body, Color accent, float duration)
        {
            if (briefingCardRoot == null) return;
            briefingCardRoot.SetActive(true);
            briefingTimer = duration;
            if (briefingCanvasGroup != null) briefingCanvasGroup.alpha = 1f;
            if (briefingAccentBar != null) briefingAccentBar.color = accent;
            if (briefingBadgeText != null)
            {
                briefingBadgeText.text = badge;
                briefingBadgeText.color = accent;
            }
            if (briefingTitleText != null) briefingTitleText.text = title;
            if (briefingBodyText != null) briefingBodyText.text = body;
            if (briefingFooterText != null) briefingFooterText.text = "Tekan [H] kapan saja untuk melihat / menyembunyikan panduan challenge";
        }

        private static string GetFriendlyChallengeTitle(IslandEncounterType type)
        {
            switch (type)
            {
                case IslandEncounterType.SunBeaconSanctuary: return "SUN BEACON RITUAL";
                case IslandEncounterType.StormSurgeTower:    return "STORM SURGE TOWER";
                case IslandEncounterType.ColossusArena:      return "COLOSSUS ARENA";
                case IslandEncounterType.WindSanctuary:      return "WIND SANCTUARY";
                case IslandEncounterType.BossSanctum:        return "CELESTIAL ZEPHYR BOSS";
                default:                                     return "SKY SKIRMISH (2 WAVE)";
            }
        }

        private void HandleObjectiveUpdated(string description, int currentCount, int requiredCount)
        {
            if (objectiveBannerText != null)
            {
                objectiveBannerText.text = description;
            }

            if (requiredCount > 0)
            {
                targetProgressRatio = Mathf.Clamp01(currentCount / (float)requiredCount);
            }
        }

        private void HandleInteractionPromptChanged(string prompt, bool visible)
        {
            if (interactionPromptRoot != null)
                interactionPromptRoot.SetActive(visible && !string.IsNullOrEmpty(prompt));
            if (interactionPromptText != null && visible)
                interactionPromptText.text = prompt;
        }
    }
}
