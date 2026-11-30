using UnityEngine;

namespace SkyGate.MathGate
{
    /// <summary>
    /// Generates balanced, honest paired MathGate options with NO "SAFE" or "RISK" labels,
    /// shuffling left/right placement so the player reads the math & decides freely!
    /// Includes Orbital Sky Spirit multipliers (+1/+2/x2 SPIRITS) alongside stat modifiers.
    /// </summary>
    public static class MathGateSelector
    {
        public static void GenerateGatePair(
            System.Random rng,
            int targetIslandA,
            int targetIslandB,
            float ddaMultiplier,
            out MathGateOptionData gateOptionA,
            out MathGateOptionData gateOptionB)
        {
            float healBonus = ddaMultiplier < 0.95f ? 10f : 0f;

            // Pool 1: Additive / Steady growth options
            MathGateOptionData steadyOpt;
            int roll1 = rng != null ? rng.Next(0, 4) : 0;
            switch (roll1)
            {
                case 0:
                    steadyOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = false,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.AddSpirits, value = 1f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.HealHP, value = 20f + healBonus, allowOverhealShield = true }
                    };
                    break;

                case 1:
                    steadyOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = false,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.AddSpirits, value = 2f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.None, value = 0f }
                    };
                    break;

                case 2:
                    steadyOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = false,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.MaxHPFlat, value = 20f + healBonus * 0.5f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.DamageFlat, value = 3f }
                    };
                    break;

                default:
                    steadyOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = false,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.HealHP, value = 30f + healBonus, allowOverhealShield = true },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.MoveSpeedPercent, value = 0.12f }
                    };
                    break;
            }

            // Pool 2: High-impact Multiplier / Trade-off options
            MathGateOptionData boldOpt;
            int roll2 = rng != null ? rng.Next(0, 4) : 0;
            switch (roll2)
            {
                case 0:
                    boldOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = true,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.MultiplySpirits, value = 2f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.TakeFlatDamage, value = 15f }
                    };
                    break;

                case 1:
                    boldOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = true,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.DamageFlat, value = 7f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.TakeFlatDamage, value = 15f }
                    };
                    break;

                case 2:
                    boldOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = true,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.AttackSpeedPercent, value = 0.25f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.MaxHPFlat, value = -15f }
                    };
                    break;

                default:
                    boldOpt = new MathGateOptionData
                    {
                        gateTitle = "SKY GATE",
                        isHighRisk = true,
                        positiveModifier = new MathGateModifier { effectType = MathGateEffectType.MultiplySpirits, value = 2f },
                        negativeModifier = new MathGateModifier { effectType = MathGateEffectType.MoveSpeedPercent, value = -0.08f }
                    };
                    break;
            }

            // Shuffle left/right order randomly so players genuinely evaluate the math themselves!
            bool swapSides = rng != null && rng.Next(0, 2) == 1;
            gateOptionA = swapSides ? boldOpt : steadyOpt;
            gateOptionB = swapSides ? steadyOpt : boldOpt;

            gateOptionA.gateTitle = "PORTAL I";
            gateOptionA.targetIslandId = targetIslandA;
            gateOptionB.gateTitle = "PORTAL II";
            gateOptionB.targetIslandId = targetIslandB;
        }
    }
}
