using UnityEngine;
using UnityEngine.InputSystem;
using SkyGate.Combat;

namespace SkyGate.Player
{
    /// <summary>
    /// Manages switching between the Female and Male VRoid Studio characters on the Player.
    /// Persists the player's choice via PlayerPrefs and lets you toggle anytime in-game with [C].
    /// </summary>
    public class PlayerCharacterSelector : MonoBehaviour
    {
        public const string PrefKey = "SkyGate_SelectedCharacter";
        public const int FemaleIndex = 0;
        public const int MaleIndex = 1;

        [Header("VRoid Character Rigs")]
        [SerializeField] private GameObject femaleModelRoot;
        [SerializeField] private GameObject maleModelRoot;
        [SerializeField] private RuntimeAnimatorController sharedController;
        [SerializeField] private bool allowInGameToggleKey = true;

        [Header("Ghibli MToon10 Lighting Calibration")]
        [SerializeField] private bool calibrateGhibliLighting = true;
        [SerializeField] private Color ghibliLitTint = new Color(0.76f, 0.74f, 0.72f, 1f);
        [SerializeField] private Color ghibliShadeTint = new Color(0.62f, 0.59f, 0.63f, 1f);

        private PlayerController playerController;
        private PlayerCombat playerCombat;
        private HitFeedback hitFeedback;
        private int currentIndex = FemaleIndex;
        private bool materialsCalibrated;

        public int CurrentIndex => currentIndex;
        public string CurrentLabel => currentIndex == MaleIndex ? "Cowok" : "Cewek";

        public static int SavedCharacterIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, FemaleIndex), FemaleIndex, MaleIndex);
            set
            {
                PlayerPrefs.SetInt(PrefKey, Mathf.Clamp(value, FemaleIndex, MaleIndex));
                PlayerPrefs.Save();
            }
        }

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            playerCombat = GetComponent<PlayerCombat>();
            hitFeedback = GetComponent<HitFeedback>();

            if (calibrateGhibliLighting && !materialsCalibrated)
            {
                CalibrateVrmMaterials(femaleModelRoot);
                CalibrateVrmMaterials(maleModelRoot);
                materialsCalibrated = true;
            }

            ApplyCharacter(SavedCharacterIndex, savePreference: false);
        }

        private void CalibrateVrmMaterials(GameObject modelRoot)
        {
            if (modelRoot == null) return;
            var renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.materials; // creates runtime instances without mutating imported VRM assets
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    // Pre-calibrated custom Ghibli outfit materials already have tuned lighting colors
                    if (m.name.Contains("_Ghibli_")) continue;
                    // Tone down MToon10 albedo & GI equalization so anime faces & white outfits stay crisp under bright URP sun + Bloom
                    if (m.HasProperty("_Color"))
                    {
                        Color cur = m.GetColor("_Color");
                        m.SetColor("_Color", new Color(cur.r * ghibliLitTint.r, cur.g * ghibliLitTint.g, cur.b * ghibliLitTint.b, cur.a));
                    }
                    if (m.HasProperty("_ShadeColor"))
                    {
                        Color curShade = m.GetColor("_ShadeColor");
                        m.SetColor("_ShadeColor", new Color(curShade.r * ghibliShadeTint.r, curShade.g * ghibliShadeTint.g, curShade.b * ghibliShadeTint.b, curShade.a));
                    }
                    if (m.HasProperty("_GiEqualization"))
                    {
                        m.SetFloat("_GiEqualization", 0.35f);
                    }
                    if (m.HasProperty("_RimLightingMix"))
                    {
                        m.SetFloat("_RimLightingMix", 0.25f);
                    }
                }
                r.materials = mats;
            }
        }

        private void Update()
        {
            if (!allowInGameToggleKey) return;
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                ToggleCharacter();
            }
        }

        public void ToggleCharacter()
        {
            int next = currentIndex == FemaleIndex ? MaleIndex : FemaleIndex;
            ApplyCharacter(next, savePreference: true);
        }

        public void SelectFemale() => ApplyCharacter(FemaleIndex, savePreference: true);
        public void SelectMale() => ApplyCharacter(MaleIndex, savePreference: true);

        public void ApplyCharacter(int index, bool savePreference = true)
        {
            currentIndex = Mathf.Clamp(index, FemaleIndex, MaleIndex);
            if (savePreference)
                SavedCharacterIndex = currentIndex;

            bool useFemale = (currentIndex == FemaleIndex);
            if (femaleModelRoot != null) femaleModelRoot.SetActive(useFemale);
            if (maleModelRoot != null) maleModelRoot.SetActive(!useFemale);

            GameObject activeRoot = useFemale ? femaleModelRoot : maleModelRoot;
            if (activeRoot == null)
                activeRoot = femaleModelRoot != null ? femaleModelRoot : maleModelRoot;

            if (activeRoot != null)
            {
                Animator activeAnim = activeRoot.GetComponentInChildren<Animator>(true);
                if (activeAnim != null)
                {
                    if (sharedController != null && activeAnim.runtimeAnimatorController != sharedController)
                        activeAnim.runtimeAnimatorController = sharedController;
                    activeAnim.applyRootMotion = false;
                    activeAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    activeAnim.Rebind();
                    activeAnim.Update(0f);

                    if (playerController != null) playerController.SetActiveAnimator(activeAnim);
                    if (playerCombat != null) playerCombat.SetActiveAnimator(activeAnim);
                }
            }

            if (hitFeedback != null)
                hitFeedback.CacheRenderers();
        }
    }
}
