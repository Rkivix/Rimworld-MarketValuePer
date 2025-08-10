using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace SellValuePer
{
    /*[StaticConstructorOnStartup]
    static class RandomPatches
    {
	    static RandomPatches()
	    {
		    new Harmony("doug.randompatches").Patch(typeof(CompPowerPlantSteam).GetMethod(nameof(CompPowerPlantSteam.CompTick)),
			    finalizer: new HarmonyMethod(typeof(RandomPatches), nameof(CompPowerPlantSteam_CompTick_FinalizerSwallowException)));
	    }

        private static Exception CompPowerPlantSteam_CompTick_FinalizerSwallowException()
        {
	        return null;
        }
    }*/
}
