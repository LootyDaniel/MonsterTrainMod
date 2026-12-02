// Auto-generated from Trainers_Native_VFX_Editor_R03_GhostFilled.xlsx
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    public sealed class TrainersNativeVfxWatcher : MonoBehaviour
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private float next;
        private bool done;
        private bool announced;
        private int attempts;
        private static void Info(string s) => global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersNativeVFX] " + s);
        private static void Warn(string s) => global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersNativeVFX] " + s);
        private sealed class Plan
        {
            internal readonly string TargetId;
            internal readonly string TargetField;
            internal readonly string Selection;
            internal Plan(string targetId, string targetField, string selection) { TargetId = targetId; TargetField = targetField; Selection = selection; }
        }
        private static readonly Plan[] CharacterPlans = {
            new Plan("TrainersPocketMonCuttlfishForm1Character", "attackVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm1Character", "impactVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm1Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2Character", "attackVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2Character", "impactVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3Character", "attackVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3Character", "impactVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm1Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm1Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1Character", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2Character", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3Character", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm3Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm3Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonGarhoundForm1Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm2Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonGarhoundForm2Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm2Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm3Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonGarhoundForm3Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm3Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonFirearyForm1Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonFirearyForm1Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFirearyForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm1Character", "attackVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm1Character", "impactVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm2Character", "attackVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm2Character", "impactVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm3Character", "attackVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm3Character", "impactVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm1Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonMagmothForm1Character", "impactVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm2Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonMagmothForm2Character", "impactVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm2Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1Character", "impactVFX", "V133 | FX_GenericHitSlash | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1Character", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2Character", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3Character", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1Character", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2Character", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm1Character", "impactVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm1Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm2Character", "impactVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm2Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3Character", "impactVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1Character", "impactVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2Character", "impactVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3Character", "impactVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1Character", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm1Character", "attackVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm1Character", "impactVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm2Character", "attackVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm2Character", "impactVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm3Character", "attackVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm3Character", "impactVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1Character", "attackVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1Character", "impactVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2Character", "attackVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2Character", "impactVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3Character", "attackVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3Character", "impactVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1Character", "attackVFX", "V077 | FX_Dragonsbreath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1Character", "impactVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonDragonFireForm1Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonDragonFireForm1Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonFireForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1Character", "attackVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1Character", "impactVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1Character", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1Character", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1Character", "attackVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1Character", "impactVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1Character", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1Character", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1Character", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1Character", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1Character", "attackVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1Character", "impactVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1Character", "deathVFX", "V001 | DominionDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonShieldWispForm1Character", "attackVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonShieldWispForm1Character", "impactVFX", "V298 | FX_ShieldofWyngh_Parent | CharacterCenter"),
            new Plan("TrainersPocketMonShieldWispForm1Character", "deathVFX", "V001 | DominionDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonSpearWispForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSpearWispForm1Character", "impactVFX", "V133 | FX_GenericHitSlash | CharacterCenter"),
            new Plan("TrainersPocketMonSpearWispForm1Character", "deathVFX", "V001 | DominionDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonSentryWispForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSentryWispForm1Character", "impactVFX", "V133 | FX_GenericHitSlash | CharacterCenter"),
            new Plan("TrainersPocketMonSentryWispForm1Character", "deathVFX", "V001 | DominionDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1Character", "attackVFX", "V077 | FX_Dragonsbreath | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1Character", "impactVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm2Character", "attackVFX", "V077 | FX_Dragonsbreath | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm2Character", "impactVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm2Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1Character", "impactVFX", "V346 | FX_Windblade | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm2Character", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm2Character", "impactVFX", "V346 | FX_Windblade | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm2Character", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm2Character", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm2Character", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm2Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm1Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm1Character", "impactVFX", "V342 | FX_WaxImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm1Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm2Character", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm2Character", "impactVFX", "V342 | FX_WaxImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm2Character", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2CharacterWildNoAbility", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3CharacterWildNoAbility", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1CharacterWildNoAbility", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonGarhoundForm1CharacterWildNoAbility", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm2CharacterWildNoAbility", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonGarhoundForm2CharacterWildNoAbility", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm2CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm3CharacterWildNoAbility", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonGarhoundForm3CharacterWildNoAbility", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm3CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1CharacterWildNoAbility", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1CharacterWildNoAbility", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2CharacterWildNoAbility", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2CharacterWildNoAbility", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3CharacterWildNoAbility", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3CharacterWildNoAbility", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1CharacterWildNoAbility", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1CharacterWildNoAbility", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2CharacterWildNoAbility", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2CharacterWildNoAbility", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1CharacterWildNoAbility", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1CharacterWildNoAbility", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2CharacterWildNoAbility", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2CharacterWildNoAbility", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1CharacterWildNoAbility", "impactVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2CharacterWildNoAbility", "impactVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3CharacterWildNoAbility", "impactVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1CharacterWildNoAbility", "impactVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1CharacterWildNoAbility", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1CharacterWildNoAbility", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2CharacterWildNoAbility", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2CharacterWildNoAbility", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3CharacterWildNoAbility", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3CharacterWildNoAbility", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1CharacterWildNoAbility", "attackVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1CharacterWildNoAbility", "impactVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2CharacterWildNoAbility", "attackVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2CharacterWildNoAbility", "impactVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3CharacterWildNoAbility", "attackVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3CharacterWildNoAbility", "impactVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1CharacterWildNoAbility", "attackVFX", "V077 | FX_Dragonsbreath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1CharacterWildNoAbility", "impactVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonDragonFireForm1CharacterWildNoAbility", "attackVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonDragonFireForm1CharacterWildNoAbility", "impactVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonFireForm1CharacterWildNoAbility", "deathVFX", "V115 | FX_FhyraPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1CharacterWildNoAbility", "attackVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1CharacterWildNoAbility", "impactVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1CharacterWildNoAbility", "attackVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1CharacterWildNoAbility", "impactVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1CharacterWildNoAbility", "attackVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1CharacterWildNoAbility", "impactVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1CharacterWildNoAbility", "deathVFX", "V014 | FX_AquathPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1CharacterWildNoAbility", "attackVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1CharacterWildNoAbility", "impactVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1CharacterWildNoAbility", "deathVFX", "V032 | FX_BogwurmPyreDeath | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1CharacterWildNoAbility", "attackVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1CharacterWildNoAbility", "impactVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1CharacterWildNoAbility", "deathVFX", "V002 | EntropyDeathFX | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1CharacterWildNoAbility", "attackVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1CharacterWildNoAbility", "impactVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1CharacterWildNoAbility", "deathVFX", "V001 | DominionDeathFX | CharacterCenter"),
        };
        private static readonly Plan[] EffectPlans = {
            new Plan("TrainersPocketMonCuttlfishForm2MuteEffect", "appliedVFX", "V006 | FX_Agonize | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3ApplySpellWeakness", "appliedVFX", "V015 | FX_ArbitraryVerdict | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3MuteEffect", "appliedVFX", "V006 | FX_Agonize | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm1SummonMarkEffect1", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2SummonMarkEffect1", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2BurstAbilityEffect", "appliedVFX", "V333 | FX_UnholyCommunion | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2BurstAbilityEffect", "appliedToSelfVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonBloodWormForm1PullTarget", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1StealthAfterPull", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2PullTarget", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2StealthAfterPull", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2ActiveSnapEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3ActiveSnapEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1TeslaChargeGain", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1TeslaChargeGain", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2TeslaChargeGain", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2TeslaChargeGain", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm3TeslaChargeGain", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm3TeslaChargeGain", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm2TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm2TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm3TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm3TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonFirearyForm1FloorEntryEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFirearyForm1FloorEntryEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonFrossetForm1StrikeFreezeEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm2StrikeFreezeEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm3StrikeFreezeEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1ShadowVeilEffect", "appliedVFX", "V333 | FX_UnholyCommunion | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1ShadowVeilEffect", "appliedToSelfVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonUmbrabeakForm2ShadowVeilEffect", "appliedVFX", "V333 | FX_UnholyCommunion | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2ShadowVeilEffect", "appliedToSelfVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonUmbrabeakForm3ShadowVeilEffect", "appliedVFX", "V333 | FX_UnholyCommunion | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3ShadowVeilEffect", "appliedToSelfVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonMagmothForm1RevengePyregelEffect1", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm2RevengePyregelEffect1", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1RevengeFrostbiteEffect1", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1StrikeFrostbiteEffect1", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1ResolveArmorEffect1", "appliedToSelfVFX", "V200 | FX_MeatShield | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1ResolveFrostbiteFromArmor", "appliedToSelfVFX", "V200 | FX_MeatShield | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1StringShotSelect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1StringShotApply", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2ResolveArmorEffect1", "appliedToSelfVFX", "V200 | FX_MeatShield | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2StringShotSelect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2StringShotApply", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3DeathDustingDamage", "appliedVFX", "V216 | FX_MushroomCloud | CharacterBottom"),
            new Plan("TrainersPocketMonDragonMothForm3DeathDustingWeb", "appliedVFX", "V216 | FX_MushroomCloud | CharacterBottom"),
            new Plan("TrainersPocketMonLeafshrewForm1SeedingEffect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1SeedingEffect", "appliedToSelfVFX", "V150 | FX_HealImpactSmall_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2SeedingEffect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2SeedingEffect", "appliedToSelfVFX", "V150 | FX_HealImpactSmall_PS | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm2StrikePushbackEffect", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3ResolveBurstEffect1", "appliedVFX", "V333 | FX_UnholyCommunion | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3ResolveBurstEffect1", "appliedToSelfVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonManshrimpForm3StrikePushbackEffect", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1ElectricCoilEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1ElectricCoilEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2CoilResolveEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2CoilResolveEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2ElectricCoilEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2ElectricCoilEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1GainBloodstore", "appliedVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1BloodstoreEndTurnEffect", "appliedToSelfVFX", "V150 | FX_HealImpactSmall_PS | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1BloodbagHealEffect", "appliedVFX", "V149 | FX_HealImpactNormal_PS | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1BloodbagHealEffect", "appliedToSelfVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2GainBloodstore", "appliedVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2BloodstoreEndTurnEffect", "appliedToSelfVFX", "V150 | FX_HealImpactSmall_PS | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2BloodbagHealEffect", "appliedVFX", "V149 | FX_HealImpactNormal_PS | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2BloodbagHealEffect", "appliedToSelfVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3GainBloodstore", "appliedVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3BloodstoreEndTurnEffect", "appliedToSelfVFX", "V150 | FX_HealImpactSmall_PS | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3BloodbagHealEffect", "appliedVFX", "V149 | FX_HealImpactNormal_PS | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3BloodbagHealEffect", "appliedToSelfVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1RestoreElementEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonParriotForm1RestoreElementEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonParriotForm1ElementalConversionEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonParriotForm1ElementalConversionEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonChameleonForm1ChargeIfStealthedEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1ChargeIfStealthedEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1ChargedSapEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1ChargedSapEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2ChargeIfStealthedEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2ChargeIfStealthedEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2ChargedSapEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2ChargedSapEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3ChargeIfStealthedEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3ChargeIfStealthedEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3ExtinguishDamage", "appliedVFX", "V265 | FX_RemnantSpike | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3ChargedSapEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3ChargedSapEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm1PaybackGainEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm1PaybackGainEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm2PaybackGainEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm2PaybackGainEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm3PaybackGainEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm3PaybackGainEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonWhelpForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonFireForm1FloorEntryEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonFireForm1FloorEntryEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonDragonFireForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonFireForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonIceForm1FloorEntryEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1FloorEntryEffect", "appliedToSelfVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonIceForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonElectricForm1FloorEntryEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1FloorEntryEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonElectricForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonWaterForm1FloorEntryEffect", "appliedVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1FloorEntryEffect", "appliedToSelfVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1FloorEntryCleanse", "appliedVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1FloorEntryCleanse", "appliedToSelfVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonWaterForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonPlantForm1FloorEntryEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1FloorEntryEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonPlantForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonShadowForm1FloorEntryEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1FloorEntryEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1TeleportEffect", "appliedVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonShadowForm1TeleportEffect", "appliedToSelfVFX", "V144 | FX_GrimFlight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonLightForm1FloorEntryEffect", "appliedVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1FloorEntryEffect", "appliedToSelfVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1TeleportEffect", "appliedVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonLightForm1TeleportEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonShieldWispForm1FuseEffect", "appliedToSelfVFX", "V024 | FX_BeaconsLight | RoomCenter"),
            new Plan("TrainersPocketMonSpearWispForm1FuseEffect", "appliedToSelfVFX", "V024 | FX_BeaconsLight | RoomCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1Sacrifice", "appliedVFX", "V216 | FX_MushroomCloud | CharacterBottom"),
            new Plan("TrainersPocketMonGassyWhelpForm1Sacrifice", "appliedToSelfVFX", "V235 | FX_Pox | RoomCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1GasDamage", "appliedVFX", "V216 | FX_MushroomCloud | CharacterBottom"),
            new Plan("TrainersPocketMonGassyWhelpForm1GasDamage", "appliedToSelfVFX", "V235 | FX_Pox | RoomCenter"),

            new Plan("TrainersPocketMonFavoredImplingForm1SummonDamage1", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),

            new Plan("TrainersPocketMonFavoredImplingForm2SummonDamage1", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),

            new Plan("TrainersPocketMonFavoredImplingForm2SummonDamage2", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonCuttlfishForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonCuttlfishForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonCuttlfishForm1SpawnEffect", "appliedVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm1SpawnEffect", "appliedToSelfVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2SpawnEffect", "appliedVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm2SpawnEffect", "appliedToSelfVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3SpawnEffect", "appliedVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonCuttlfishForm3SpawnEffect", "appliedToSelfVFX", "V013 | FX_AquathPyreAttack | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonHyenaForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonHyenaForm1SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonHyenaForm2SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonBloodWormForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonBloodWormForm1SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonBloodWormForm2SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1SpawnEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2SpawnEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm2SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3SpawnEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonSnapsaurusForm3SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm1SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm2SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm3SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonTeslasaurusForm3SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonGarhoundForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonGarhoundForm1SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonGarhoundForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonGarhoundForm2SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm2SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonGarhoundForm3SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonGarhoundForm3SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonFirearyForm1SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFirearyForm1SpawnEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonFrossetForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonFrossetForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonFrossetForm1SpawnEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm1SpawnEffect", "appliedToSelfVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonFrossetForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonFrossetForm2SpawnEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm2SpawnEffect", "appliedToSelfVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm3SpawnEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonFrossetForm3SpawnEffect", "appliedToSelfVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonUmbrabeakForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm2SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonUmbrabeakForm3SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonUmbrabeakForm3SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonMagmothForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonMagmothForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonMagmothForm1SpawnEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm1SpawnEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonMagmothForm2SpawnEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonMagmothForm2SpawnEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonChilloadForm1SpawnEffect", "appliedVFX", "V133 | FX_GenericHitSlash | CharacterCenter"),
            new Plan("TrainersPocketMonChilloadForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonDragonMothForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonDragonMothForm1SpawnEffect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm1SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonDragonMothForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonDragonMothForm2SpawnEffect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm2SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3SpawnEffect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonMothForm3SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1SpawnEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm1SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2SpawnEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonLeafshrewForm2SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonManshrimpForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonManshrimpForm1SpawnEffect", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonManshrimpForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonManshrimpForm2SpawnEffect", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm2SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3SpawnEffect", "appliedVFX", "V318 | FX_SurgicalStrike | CharacterCenter"),
            new Plan("TrainersPocketMonManshrimpForm3SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm1SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonJourmancoilForm2SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonVampirantForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonVampirantForm1SpawnEffect", "appliedVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonVampirantForm2EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonVampirantForm2SpawnEffect", "appliedVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm2SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3SpawnEffect", "appliedVFX", "V030 | FX_BloodyMoonSpell | CharacterCenter"),
            new Plan("TrainersPocketMonVampirantForm3SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1SpawnEffect", "appliedVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonParriotForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm1SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm2SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonChameleonForm3SpawnEffect", "appliedToSelfVFX", "V008 | FX_AmbientCharge | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm1SpawnEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm1SpawnEffect", "appliedToSelfVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm2SpawnEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm2SpawnEffect", "appliedToSelfVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm3SpawnEffect", "appliedVFX", "V155 | FX_HeavyImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonYetiForm3SpawnEffect", "appliedToSelfVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1SpawnEffect", "appliedVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm1SpawnEffect", "appliedToSelfVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2SpawnEffect", "appliedVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm2SpawnEffect", "appliedToSelfVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3SpawnEffect", "appliedVFX", "V203 | FX_MetalStoneImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonForgeSnailForm3SpawnEffect", "appliedToSelfVFX", "V262 | FX_RailgunAttack | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1SpawnEffect", "appliedVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWhelpForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonFireForm1SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonFireForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonIceForm1SpawnEffect", "appliedVFX", "V128 | FX_Frostpiercer | CharacterCenter"),
            new Plan("TrainersPocketMonDragonIceForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonElectricForm1SpawnEffect", "appliedVFX", "V046 | FX_CelestialStorm | CharacterCenter"),
            new Plan("TrainersPocketMonDragonElectricForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonWaterForm1SpawnEffect", "appliedVFX", "V012 | FX_AquathAbility | CharacterCenter"),
            new Plan("TrainersPocketMonDragonWaterForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonPlantForm1SpawnEffect", "appliedVFX", "V022 | FX_BanishedSpike | CharacterCenter"),
            new Plan("TrainersPocketMonDragonPlantForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonShadowForm1SpawnEffect", "appliedVFX", "V295 | FX_ShadowImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonDragonShadowForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonDragonLightForm1SpawnEffect", "appliedVFX", "V109 | FX_EverlastingLight | CharacterCenter"),
            new Plan("TrainersPocketMonDragonLightForm1SpawnEffect", "appliedToSelfVFX", "V122 | FX_Flight | CharacterBottom"),
            new Plan("TrainersPocketMonShieldWispForm1SpawnEffect", "appliedVFX", "V298 | FX_ShieldofWyngh_Parent | CharacterCenter"),
            new Plan("TrainersPocketMonShieldWispForm1SpawnEffect", "appliedToSelfVFX", "V131 | FX_GenericHitBlunt | CharacterCenter"),
            new Plan("TrainersPocketMonSpearWispForm1SpawnEffect", "appliedVFX", "V133 | FX_GenericHitSlash | CharacterCenter"),
            new Plan("TrainersPocketMonSpearWispForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonSentryWispForm1SpawnEffect", "appliedVFX", "V133 | FX_GenericHitSlash | CharacterCenter"),
            new Plan("TrainersPocketMonSentryWispForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1SpawnEffect", "appliedVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm1SpawnEffect", "appliedToSelfVFX", "V077 | FX_Dragonsbreath | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm2SpawnEffect", "appliedVFX", "V078 | FX_DragonsbreathDamage | CharacterCenter"),
            new Plan("TrainersPocketMonGassyWhelpForm2SpawnEffect", "appliedToSelfVFX", "V077 | FX_Dragonsbreath | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1SpawnEffect", "appliedVFX", "V346 | FX_Windblade | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm1SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm2SpawnEffect", "appliedVFX", "V346 | FX_Windblade | CharacterCenter"),
            new Plan("TrainersPocketMonBladeSpiderForm2SpawnEffect", "appliedToSelfVFX", "V134 | FX_GenericHitSlashHorizontal | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm1SpawnEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm2SpawnEffect", "appliedVFX", "V167 | FX_ImpactFire_PS | CharacterCenter"),
            new Plan("TrainersPocketMonFavoredImplingForm2SpawnEffect", "appliedToSelfVFX", "V117 | FX_Firebreathing | CharacterSideFwdCenter"),
            new Plan("TrainersPocketMonWaxForm1EvolveEffect", "appliedVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonWaxForm1EvolveEffect", "appliedToSelfVFX", "V007 | FX_Alchemy | RoomCenter"),
            new Plan("TrainersPocketMonWaxForm1SpawnEffect", "appliedVFX", "V342 | FX_WaxImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm1SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm2SpawnEffect", "appliedVFX", "V342 | FX_WaxImpact_PS | CharacterCenter"),
            new Plan("TrainersPocketMonWaxForm2SpawnEffect", "appliedToSelfVFX", "V302 | FX_SmallImpact_PS | CharacterCenter"),
        };

        private sealed class RefComparer : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) => ReferenceEquals(a, b);
            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
        private sealed class CatalogEntry
        {
            internal readonly object Value;
            internal readonly string Canonical;
            internal CatalogEntry(object value, string canonical) { Value = value; Canonical = canonical; }
        }
        private static bool Has(string s, string part) => (s ?? string.Empty).IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool Simple(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal);
        private static bool IsData(Type t)
        {
            if (t == null) return false;
            var n = t.Name;
            return n == "CharacterData" || n == "CardData" || n == "CardEffectData" || n == "CharacterTriggerData" || n == "CardTriggerEffectData" || n == "CardUpgradeData" || n == "StatusEffectData" || n == "RelicData" || n == "RoomData" || n == "EquipmentData" || n == "CharacterStatChangeData" || (Has(n, "EffectData") || Has(n, "TriggerData") || Has(n, "VfxAtLoc"));
        }
        private static IEnumerable<FieldInfo> GetFields(Type t)
        {
            for (var k = t; k != null && k != typeof(object) && k != typeof(UnityEngine.Object) && k != typeof(ScriptableObject); k = k.BaseType)
                foreach (var f in k.GetFields(Flags)) if (!f.IsStatic) yield return f;
        }
        private static object Read(FieldInfo f, object o) { try { return f.GetValue(o); } catch { return null; } }
        private static object Property(object o, string name)
        {
            if (o == null) return null;
            try
            {
                var p = o.GetType().GetProperty(name, Members);
                return p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(o) : null;
            }
            catch { return null; }
        }
        private static string CleanName(string s)
        {
            s = s ?? string.Empty;
            int slash = Math.Max(s.LastIndexOf('/'), s.LastIndexOf('\\'));
            if (slash >= 0 && slash + 1 < s.Length) s = s.Substring(slash + 1);
            if (s.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 7);
            return s.Replace("(Clone)", string.Empty).Trim();
        }
        private static string Normalize(string s) => new string((s ?? string.Empty).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        private static bool HasAsset(object v, int depth = 0)
        {
            if (v == null || depth > 4) return false;
            if (v is GameObject go) return go != null;
            var t = v.GetType();
            if (t.IsPrimitive || t.IsEnum || v is string) return false;
            try
            {
                var p = t.GetProperty("AssetGUID", Members);
                if (p != null && p.PropertyType == typeof(string) && p.GetIndexParameters().Length == 0)
                {
                    string guid = p.GetValue(v) as string;
                    if (!string.IsNullOrWhiteSpace(guid) && guid.Any(ch => ch != '0')) return true;
                }
                var m = t.GetMethod("RuntimeKeyIsValid", Members, null, Type.EmptyTypes, null);
                if (m != null && m.ReturnType == typeof(bool) && (bool)m.Invoke(v, null)) return true;
                if (v is UnityEngine.Object) return false;
                foreach (var f in GetFields(t))
                {
                    var ft = f.FieldType;
                    if (ft.IsPrimitive || ft.IsEnum || ft == typeof(string)) continue;
                    if (HasAsset(f.GetValue(v), depth + 1)) return true;
                }
            }
            catch { }
            return false;
        }
        private static string FindEmbeddedName(object v, int depth = 0)
        {
            if (v == null || depth > 4) return string.Empty;
            if (v is GameObject go) return CleanName(go.name);
            if (v is UnityEngine.Object uo) return CleanName(uo.name);
            var t = v.GetType();
            try
            {
                foreach (var f in GetFields(t))
                {
                    var val = Read(f, v);
                    if (val == null) continue;
                    if (val is string s)
                    {
                        if (Has(f.Name, "debug") || Has(f.Name, "asset") || s.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                        {
                            var cleaned = CleanName(s);
                            if (!string.IsNullOrWhiteSpace(cleaned)) return cleaned;
                        }
                    }
                    else if (!Simple(val.GetType()))
                    {
                        var nested = FindEmbeddedName(val, depth + 1);
                        if (!string.IsNullOrWhiteSpace(nested)) return nested;
                    }
                }
            }
            catch { }
            return CleanName(t.Name);
        }
        private static string PlacementOf(object v, int depth = 0)
        {
            if (v == null || depth > 4) return "None";
            try
            {
                foreach (var f in GetFields(v.GetType()))
                {
                    var val = Read(f, v);
                    if (val == null) continue;
                    if (f.FieldType.IsEnum && (Has(f.Name, "loc") || Has(f.Name, "spawn") || Has(f.FieldType.Name, "loc")))
                    {
                        var s = Convert.ToString(val) ?? string.Empty;
                        if (!string.IsNullOrWhiteSpace(s)) return s;
                    }
                    if (!Simple(f.FieldType))
                    {
                        var nested = PlacementOf(val, depth + 1);
                        if (!string.IsNullOrWhiteSpace(nested) && nested != "None") return nested;
                    }
                }
            }
            catch { }
            return "None";
        }
        private static string CanonicalFromSelection(string selection)
        {
            if (string.IsNullOrWhiteSpace(selection)) return string.Empty;
            var parts = selection.Split('|').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            if (parts.Count >= 3 && parts[0].StartsWith("V", StringComparison.OrdinalIgnoreCase)) parts.RemoveAt(0);
            string name = parts.Count > 0 ? parts[0] : selection.Trim();
            string placement = parts.Count > 1 ? parts[1] : "None";
            return Normalize(name) + "|" + Normalize(placement);
        }
        private static string CanonicalFromValue(object value)
        {
            return Normalize(FindEmbeddedName(value)) + "|" + Normalize(PlacementOf(value));
        }
        private static void ScanCatalog(object o, Dictionary<string, List<object>> catalog, HashSet<object> stack, int depth)
        {
            if (o == null || depth > 9 || !stack.Add(o)) return;
            try
            {
                foreach (var f in GetFields(o.GetType()))
                {
                    var val = Read(f, o);
                    if (val == null) continue;
                    var fType = f.FieldType;
                    bool vfxField = Has(f.Name, "vfx") || Has(f.Name, "projectile") || Has(fType.Name, "Vfx") || Has(fType.Name, "Projectile");
                    if (vfxField && HasAsset(val))
                    {
                        var key = CanonicalFromValue(val);
                        if (!string.IsNullOrWhiteSpace(key))
                        {
                            if (!catalog.TryGetValue(key, out var list)) catalog[key] = list = new List<object>();
                            list.Add(val);
                        }
                    }
                    if (Simple(fType)) continue;
                    if (IsData(fType)) ScanCatalog(val, catalog, stack, depth + 1);
                    else if (val is IEnumerable en && !(val is UnityEngine.Object))
                    {
                        int i = 0;
                        foreach (var e in en)
                        {
                            if (i++ > 2048) break;
                            if (e != null && IsData(e.GetType())) ScanCatalog(e, catalog, stack, depth + 1);
                        }
                    }
                }
            }
            finally { stack.Remove(o); }
        }
        private static IEnumerable<string> Keys(string id, string kind)
        {
            string guid = MyPluginInfo.PLUGIN_GUID;
            yield return guid + "-" + kind + "-" + id;
            yield return guid + "-" + kind + "Data-" + id;
            yield return guid + "-" + id;
            yield return id;
        }
        private static CharacterData FindUnit(IRegister<CharacterData> register, string id)
        {
            foreach (var key in Keys(id, "Character"))
                if (register.TryGetValue(key, out var unit) && unit != null) return unit;
            return null;
        }
        private static CardEffectData FindEffect(IRegister<CardEffectData> register, string id)
        {
            foreach (var key in Keys(id, "Effect").Concat(Keys(id, "CardEffect")))
                if (register.TryGetValue(key, out var effect) && effect != null) return effect;
            return null;
        }
        private static FieldInfo FindField(Type t, string name)
        {
            for (var k = t; k != null && k != typeof(object); k = k.BaseType)
            {
                var f = k.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f;
            }
            return null;
        }
        private static object Resolve(Dictionary<string, List<object>> catalog, string selection, Type targetType)
        {
            if (selection == "KEEP" || selection == "REMOVE") return null;
            var key = CanonicalFromSelection(selection);
            if (string.IsNullOrWhiteSpace(key) || !catalog.TryGetValue(key, out var list)) return null;
            foreach (var v in list)
                if (v != null && targetType.IsInstanceOfType(v)) return v;
            return null;
        }
        private static bool ApplyCharacter(IRegister<CharacterData> registry, Dictionary<string, List<object>> catalog, Plan plan)
        {
            var unit = FindUnit(registry, plan.TargetId);
            if (unit == null) { Warn("Character not registered: " + plan.TargetId); return false; }
            var field = FindField(typeof(CharacterData), plan.TargetField);
            if (field == null) { Warn("Character field missing: " + plan.TargetField); return false; }
            if (plan.Selection == "KEEP") return false;
            if (plan.Selection == "REMOVE")
            {
                if (!field.FieldType.IsValueType) { field.SetValue(unit, null); return true; }
                return false;
            }
            var value = Resolve(catalog, plan.Selection, field.FieldType);
            if (value == null) { Warn("Unresolved character VFX selection: " + plan.Selection + " for " + plan.TargetId + "." + plan.TargetField); return false; }
            field.SetValue(unit, value);
            return true;
        }
        private static bool ApplyEffect(IRegister<CardEffectData> registry, Dictionary<string, List<object>> catalog, Plan plan)
        {
            var effect = FindEffect(registry, plan.TargetId);
            if (effect == null) { Warn("Effect not registered: " + plan.TargetId); return false; }
            var field = FindField(effect.GetType(), plan.TargetField);
            if (field == null) { Warn("Effect field missing: " + plan.TargetId + "." + plan.TargetField); return false; }
            if (plan.Selection == "KEEP") return false;
            if (plan.Selection == "REMOVE")
            {
                if (!field.FieldType.IsValueType) { field.SetValue(effect, null); return true; }
                return false;
            }
            var value = Resolve(catalog, plan.Selection, field.FieldType);
            if (value == null) { Warn("Unresolved effect VFX selection: " + plan.Selection + " for " + plan.TargetId + "." + plan.TargetField); return false; }
            field.SetValue(effect, value);
            return true;
        }

        private string lastDiagnosticStage;
        private void DiagnosticStage(string stage)
        {
            if (lastDiagnosticStage == stage) return;
            lastDiagnosticStage = stage;
            Info("[R04 diagnostics] " + stage);
        }
        private void OnEnable() { Info("[R06] Watcher enabled."); }
        private void OnDisable() { Info("[R04 diagnostics] Watcher disabled."); }
        private void Update() { Tick(); }

        internal void Tick()
        {
            if (done || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 2f;
            try
            {
                var game = AllGameManagers.Instance;
                var save = game?.GetSaveManager();
                if (save == null) { DiagnosticStage("Waiting: SaveManager unavailable."); return; }
                if (save.PreviewMode) { DiagnosticStage("Waiting: SaveManager is in preview mode."); return; }
                if (game.GetCombatManager()?.GetIsRunningCombat() == true) { DiagnosticStage("Waiting: combat is active."); return; }
                var all = save.GetAllGameData()?.GetAllCardData();
                if (all == null || !all.Any()) { DiagnosticStage("Waiting: game card data unavailable."); return; }
                var container = Railend.GetContainer();
                if (container == null) { DiagnosticStage("Waiting: Trainworks container unavailable."); return; }
                var charRegistry = container.GetInstance<IRegister<CharacterData>>();
                var effectRegistry = container.GetInstance<IRegister<CardEffectData>>();
                if (charRegistry == null || effectRegistry == null) { DiagnosticStage("Waiting: character or effect registry unavailable."); return; }
                CharacterData first = FindUnit(charRegistry, "TrainersPocketMonCuttlfishForm1Character");
                if (first == null && ++attempts < 6) { DiagnosticStage("Waiting: Cuttlet not registered."); return; }
                done = true;
                if (!announced)
                {
                    announced = true;
                    Info("Applying requested native VFX selections from the ghost-filled editor sheet.");
                }
                var roots = new HashSet<object>(new RefComparer());
                foreach (var c in all)
                {
                    if (c == null) continue;
                    roots.Add(c);
                    try { var unit = c.GetSpawnCharacterData(); if (unit != null) roots.Add(unit); } catch { }
                }
                if (first != null) roots.Add(first);
                foreach (var r in Resources.FindObjectsOfTypeAll<ScriptableObject>()) if (r != null && IsData(r.GetType())) roots.Add(r);
                var catalog = new Dictionary<string, List<object>>(StringComparer.Ordinal);
                foreach (var root in roots)
                {
                    try { ScanCatalog(root, catalog, new HashSet<object>(new RefComparer()), 0); }
                    catch (Exception ex) { Warn("Catalog scan failed for " + root + ": " + ex.Message); }
                }
                int charApplied = 0, effectApplied = 0;
                foreach (var plan in CharacterPlans)
                {
                    try { if (ApplyCharacter(charRegistry, catalog, plan)) charApplied++; }
                    catch (Exception ex) { Warn(plan.TargetId + "." + plan.TargetField + ": " + ex.Message); }
                }
                foreach (var plan in EffectPlans)
                {
                    try { if (ApplyEffect(effectRegistry, catalog, plan)) effectApplied++; }
                    catch (Exception ex) { Warn(plan.TargetId + "." + plan.TargetField + ": " + ex.Message); }
                }
                Info("Complete: " + charApplied + " character fields updated, " + effectApplied + " effect fields updated, using " + catalog.Count + " native VFX catalog keys.");
            }
            catch (Exception ex)
            {
                Warn("[R04 diagnostics] Initialization attempt failed: " + ex);
                if (++attempts >= 6) { done = true; Warn("Native VFX initialization skipped: " + ex); }
            }
        }
    }
}