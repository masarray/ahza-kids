"""Require all actual Unity NUnit tests to have passed."""
import sys
from pathlib import Path
import xml.etree.ElementTree as ET

EXPECTED = {"AutomaticCarWashCycle", "CanyonJumpCheckpointAndReward", "RoadsideServicesRoundTrip", "FleetDrivingExpressionsAndApertureRaster", "CityBoutiqueReverseAndCabinRegistration", "LivingCharacterAndGardenVehicleTouch", "FleetVisualWheelOcclusionAllVehicles", "FleetStartupVisibilityAndPointerNavigation", "CommittedPrefabImportsAndRegisters", "NativePrefabRoundTrip", "NativeRasterCapture", "MotionIdleBlinkReaction", "MotionWheelsSteeringAndGrip", "MotionResetAndBoundedAdvance", "MotionPrefabRoundTripAndRaster", "GameplayMaskedBrushAndReset", "GameplayPointerDepartmentsAndAccessories", "GameplayFeedbackIsBounded", "GameplayPrefabRoundTripAndRaster", "PremiumHeldToolSnapAndCancel", "PremiumPaintToolFollowsPointer", "PremiumWashPreservesCustomization", "PremiumWashRaster", "PremiumWholeCoatNoResidualColor", "FleetRegisteredSelectionAndPaintIsolation", "FleetAdventureContinuityAndLoop", "FleetAdventureNativeRaster", "PedalAudioWorldAndServiceFleet", "IndonesianMotionRigAndScenery", "ProgressiveRoadDirtAndGarageCareLoop", "PremiumFleetWashFoamRinseAndFeedback", "DrivingFeelTerrainLightingAndCleanShine", "IndependentAxleSpringsAndFenderPose", "AirborneBrakeGravityAndDaylightRecovery", "MechanicalPedalsAndCompactServiceLights", "SeamlessLivingWorldRouteContinuity", "WheelStudioChoicesAndFixedReflection", "LivingDriveEffectsAndStickerPlacement", "DriverWardrobeCombinationAndContinuity", "FinalGarageCustomizationRoundTrip"}
def verify(directory):
    results = {}
    for p in Path(directory).rglob("*.xml"):
        try:
            root = ET.parse(p).getroot()
        except ET.ParseError:
            continue
        for case in root.iter("test-case"):
            name = case.get("fullname", "")
            if "BrightPlayAdmissionTests." not in name:
                continue
            short = name.rsplit(".", 1)[-1]
            if short in EXPECTED:
                results.setdefault(short, []).append(case.get("result"))
    if set(results) != EXPECTED or any(v != ["Passed"] for v in results.values()):
        raise SystemExit("Native qualification failed or incomplete: " + repr(results))
    print("Native NUnit tests PASS: " + ", ".join(sorted(results)))
if __name__ == "__main__":
    verify(sys.argv[1])
