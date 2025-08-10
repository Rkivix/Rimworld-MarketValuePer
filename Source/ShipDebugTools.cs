using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace SellValuePer
{
    public static class ShipDebugTools
    {
        [DebugAction("Spawning", "Spawn Ships Until X", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnShipsUntil()
        {
            var orbitalOptions = new List<DebugMenuOption>();
            foreach (var traderKind in DefDatabase<TraderKindDef>.AllDefs.Where(def => def.orbital))
            {
                orbitalOptions.Add(new DebugMenuOption(traderKind.label, DebugMenuOptionMode.Action, () => { PickThing(traderKind); }));
            }
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(orbitalOptions));
        }

        private static void PickThing(TraderKindDef traderKind)
        {
	        var thingOptions = new List<DebugMenuOption>();
	        foreach (var desiredDef in DefDatabase<ThingDef>.AllDefs.Where(traderKind.WillTrade).OrderBy(def => def.defName))
	        {
		        thingOptions.Add(new DebugMenuOption(desiredDef.defName, DebugMenuOptionMode.Action, delegate()
		        {
			        if (desiredDef.HasComp(typeof(CompQuality)))
				        PickQuality(traderKind, desiredDef);
			        else
				        SpawnShipsUntil(traderKind, desiredDef, null, null);
		        }));
	        }

	        Find.WindowStack.Add(new Dialog_DebugOptionListLister(thingOptions));
        }

        private static void PickQuality(TraderKindDef traderKind, ThingDef desiredDef)
        {
	        var qualityOptions = new List<DebugMenuOption>();
	        qualityOptions.Add(new DebugMenuOption("Any", DebugMenuOptionMode.Action, delegate()
	        {
		        PickWeaponTrait(traderKind, desiredDef, null, new List<WeaponTraitDef>());
	        }));
	        foreach (var desiredQuality in Enum.GetValues(typeof(QualityCategory)).Cast<QualityCategory>())
	        {
		        if (desiredQuality == QualityCategory.Legendary) // traders can't generate legendaries
			        continue;

		        qualityOptions.Add(new DebugMenuOption(desiredQuality.ToString(), DebugMenuOptionMode.Action, delegate()
		        {
			        PickWeaponTrait(traderKind, desiredDef, desiredQuality, new List<WeaponTraitDef>());
		        }));
	        }

	        Find.WindowStack.Add(new Dialog_DebugOptionListLister(qualityOptions));
        }

        private static void PickWeaponTrait(TraderKindDef traderKind, ThingDef desiredDef, QualityCategory? desiredQuality, List<WeaponTraitDef> weaponTraitDefs)
        {
	        var compProperties = desiredDef.GetCompProperties<CompProperties_UniqueWeapon>();
	        if (compProperties != null)
	        {
		        var weaponTraitOptions = new List<DebugMenuOption>();
		        weaponTraitOptions.Add(new DebugMenuOption("DONE", DebugMenuOptionMode.Action, () => { SpawnShipsUntil(traderKind, desiredDef, desiredQuality, weaponTraitDefs); }));
                foreach (var weaponTraitDef in DefDatabase<WeaponTraitDef>.AllDefs)
		        {
			        if (!compProperties.weaponCategories.Contains(weaponTraitDef.weaponCategory))
				        continue;

			        if (weaponTraitDefs.Any(d => d.Overlaps(weaponTraitDef)))
				        continue;

                    weaponTraitOptions.Add(new DebugMenuOption(weaponTraitDef.label, DebugMenuOptionMode.Action,
	                    () =>
	                    {
                            PickWeaponTrait(traderKind, desiredDef, desiredQuality, weaponTraitDefs.Concat(weaponTraitDef).ToList());
	                    }));
		        }

		        if (weaponTraitOptions.Count > 0)
		        {
			        Find.WindowStack.Add(new Dialog_DebugOptionListLister(weaponTraitOptions));
			        return;
		        }
	        }

	        SpawnShipsUntil(traderKind, desiredDef, desiredQuality, weaponTraitDefs);
        }

        private static void SpawnShipsUntil(TraderKindDef traderKind, ThingDef desiredDef, QualityCategory? qualityCategory, List<WeaponTraitDef> weaponTraitDefs)
        {
	        foreach (var s in Find.CurrentMap.passingShipManager.passingShips.ToArray())
		        s.Depart();
            
	        IncidentParms incidentParms = new IncidentParms();
	        incidentParms.target = Find.CurrentMap;
	        incidentParms.traderKind = traderKind;
	        IncidentDefOf.OrbitalTraderArrival.Worker.TryExecute(incidentParms);

	        var ship = Find.CurrentMap.passingShipManager.passingShips.OfType<TradeShip>().First();
	        
	        var thing = ThingMaker.MakeThing(desiredDef, GenStuff.RandomStuffFor(desiredDef));
	        var compQuality = thing.TryGetComp<CompQuality>();
            if (compQuality != null && qualityCategory != null)
            {
	            compQuality.SetQuality(qualityCategory.Value, ArtGenerationContext.Colony);
            }
            var compUnique = thing.TryGetComp<CompUniqueWeapon>();
            if (compUnique != null && weaponTraitDefs != null && weaponTraitDefs.Count > 0)
            {
	            compUnique.TraitsListForReading.Clear();
	            foreach (var weaponTraitDef in weaponTraitDefs)
	            {
		            if (compUnique.CanAddTrait(weaponTraitDef))
			            compUnique.AddTrait(weaponTraitDef);
	            }
	            compUnique.Setup(false);
            }

            if (thing.def.Minifiable)
            {
	            thing = thing.MakeMinified();
            }
            if (thing.def.CanHaveFaction)
            {
	            if (thing.def.building != null && thing.def.building.isInsectCocoon)
	            {
		            thing.SetFaction(Faction.OfInsects);
	            }
	            else
	            {
		            thing.SetFaction(Faction.OfPlayerSilentFail);
	            }
            }
            thing.stackCount = desiredDef.stackLimit;
            ship.GetDirectlyHeldThings().TryAdd(thing);

            /*var i = 0;
            while (true)
            {
	            if (ship.Goods.Any(t => t.GetInnerIfMinified().def == desiredDef && (qualityCategory == null || t.TryGetComp<CompQuality>().Quality == qualityCategory)))
	            {
		            Messages.Message($"Found good ship after {i + 1} spawns.", MessageTypeDefOf.SituationResolved);
		            return;
	            }

	            if (i++ >= 1000)
		            break;

	            ship.GetDirectlyHeldThings().ClearAndDestroyContentsOrPassToWorld();
	            ship.GenerateThings();
            }

            Messages.Message($"Couldn't find ship after {i + 1} spawns.", MessageTypeDefOf.NegativeEvent);*/
        }
    }
}