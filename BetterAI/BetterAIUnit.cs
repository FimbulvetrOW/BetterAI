using System;
using System.Reflection;
using System.Collections.Generic;
using System.Xml;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TenCrowns.AppCore;
using TenCrowns.GameCore;
using TenCrowns.GameCore.Text;
using static TenCrowns.GameCore.Text.TextExtensions;
using Constants = TenCrowns.GameCore.Constants;
using Enum = System.Enum;
using TenCrowns.ClientCore;
using Mohawk.SystemCore;
using Mohawk.UIInterfaces;
using UnityEngine;
using UnityEngine.UI;
using static BetterAI.BetterAIInfos;
using System.Text.RegularExpressions;
using System.IO;
using Random = Mohawk.SystemCore.Random;

namespace BetterAI
{
    public partial class BetterAIUnit : Unit
    {

        //lines 1682-1734
        //restoring version from before v1.0.84365: faster spawning after tribe unit killing
        protected override void makeDead()
        {
            //UnityEngine.Debug.Log("Unit.makeDead");

            if (isAlive())
            {
                loadAlive(false);

                Character pGeneral = general();
                int iGeneralHopFrom = -1;

                if (pGeneral != null)
                {
                    if (hasGeneralHopping())
                    {
                        iGeneralHopFrom = getTileID();
                    }
                    else
                    {
                        pGeneral.addTrait(infos().Globals.UNAVAILABLE_TRAIT);
                    }
                }

                clearGeneral();

                Character pExplorer = explorer();

                if (pExplorer != null)
                {
                    pExplorer.addTrait(infos().Globals.UNAVAILABLE_TRAIT);
                }

                clearExplorer();

                for (PlayerType eLoopPlayer = 0; eLoopPlayer < game().getNumPlayers(); eLoopPlayer++)
                {
                    setPlayerFamily(eLoopPlayer, FamilyType.NONE);
                }

                if (isTribe())
                {
                    Tile pBarbarianTile = game().findNearestTribeSettlement(tile(), getTribe());

                    if (pBarbarianTile != null)
                    {
                        if (pBarbarianTile.getImprovementUnitTurns() > 4)
                        {
                            pBarbarianTile.setImprovementUnitTurns((pBarbarianTile.getImprovementUnitTurns() * 4) / 5);
                        }
                    }
                }

                setTileID(-1, player());

                if (hasPlayer())
                {
                    if (canDamage())
                    {
                        game().updateLeaderOpinionAll();
                    }

                    if (iGeneralHopFrom != -1 && pGeneral != null)
                    {
                        pGeneral.makeGeneralOfClosestUnit(iGeneralHopFrom, false, true);
                    }
                }
            }
        }

        //lines 2052-2080

        protected override void setGeneralID(int iNewValue)
        {
            //UnityEngine.Debug.Log("Unit.setGeneralID");

            if (getGeneralID() != iNewValue)
            {
                Character pOldGeneral = general();

                if (pOldGeneral != null)
                {
                    pOldGeneral.resetAllTraitEffectUnit(-1);
                    pOldGeneral.setUnitID(-1);
/*####### Better Old World AI - Base DLL #######
  ### Alternative GV bonuses           START ###
  ##############################################*/
                    ((BetterAICharacter)general()).resetJobTraitEffectPlayer(infos().Globals.GENERAL_JOB, -1);
/*####### Better Old World AI - Base DLL #######
  ### Alternative GV bonuses             END ###
  ##############################################*/
                }

                updateLastData(DirtyType.miGeneralID, mpCurrentData.miGeneralID, ref mpLastUpdateData.miGeneralID);
                mpCurrentData.miGeneralID = iNewValue;

                if (hasGeneral())
                {
                    general().setUnitID(getID());
                    general().resetAllTraitEffectUnit(1);
/*####### Better Old World AI - Base DLL #######
  ### Alternative GV bonuses           START ###
  ##############################################*/
                    ((BetterAICharacter)general()).resetJobTraitEffectPlayer(infos().Globals.GENERAL_JOB, 1);
/*####### Better Old World AI - Base DLL #######
  ### Alternative GV bonuses             END ###
  ##############################################*/
                }

                if (pOldGeneral != null)
                {
                    foreach (TraitType eTrait in pOldGeneral.getTraits())
                    {
                        clearSelfApplyBonusEffects(infos().trait(eTrait).meGeneralEffectUnit);
                        clearSelfApplyBonusEffects(infos().trait(eTrait).meLeaderEffectUnit);
                    }
                    if (infos().Globals.LEADER_GENERAL_EFFECTUNIT != EffectUnitType.NONE)
                    {
                        clearSelfApplyBonusEffects(infos().Globals.LEADER_GENERAL_EFFECTUNIT);
                    }
                }
            }

        }

        //bugfix from Test branch
        public override int getFatigueLimit()
        {
            int iValue = info().miFatigue;

            if (isTribe())
            {
                if (!tribe().mbNoFatigueBonus)
                {
                    iValue += game().tribeLevel().miFatigue;
                }

                Tribe pTribe = game().tribe(getTribe());
                if (pTribe.hasPlayerAlly())
                {
                    iValue += pTribe.playerAlly().getTribeFatigueLimitChange();
                }
            }
            else
            {
                iValue = Math.Max(infos().Globals.UNIT_MIN_BASE_FATIGUE, iValue);
            }

            return Math.Max(1, iValue + getFatigueExtra());
        }


        /*####### Better Old World AI - Base DLL #######
          ### Land Unit Water Movement         START ###
          ##############################################*/
        //this whole DirtyType and NetworkData part is still opague to me, so I'm hoping this works without
        //ToDo: do this with DirtyType and NetworkData

        public bool mbAmphibiousEmbark = false;
        public int miAmphibiousEmbarkCount = 0;


        public virtual void changeEffectUnitDictionaryPublic(EffectUnitType eKey, int iChange)
        {
            changeEffectUnitDictionary(eKey, iChange);
        }
        //lines 3989-4005
        protected override void changeEffectUnitDictionary(EffectUnitType eKey, int iChange)
        {
            base.changeEffectUnitDictionary(eKey, iChange);
            if (((BetterAIInfoEffectUnit)infos().effectUnit(eKey)).mbAmphibiousEmbark)
            {
                miAmphibiousEmbarkCount += iChange;
                if (iChange > 0)
                {
                    mbAmphibiousEmbark = true;
                }
                else
                {
                    if (miAmphibiousEmbarkCount <= 0)
                    {
                        mbAmphibiousEmbark = false;
                        //miAmphibiousCount = 0;
                    }
                    else mbAmphibiousEmbark = true;
                }
            }
        }
/*####### Better Old World AI - Base DLL #######
  ### Land Unit Water Movement           END ###
  ##############################################*/

/*####### Better Old World AI - Base DLL #######
  ### No Family for Enlisted Units     START ###
  ##############################################*/
        //lines 4438-4473
        public override Unit convert(PlayerType ePlayer, TribeType eTribe)
        {
            //UnityEngine.Debug.Log("Unit.convert");

            Unit pUnit = base.convert(ePlayer, eTribe);
            if (pUnit != null)
            {
                if ((ePlayer != PlayerType.NONE) && ((BetterAIInfoGlobals)infos().Globals).BAI_ENLIST_NO_FAMILY == 1)
                {
                    if (pUnit.hasFamily())
                    {
                        pUnit.setPlayerFamily(ePlayer, FamilyType.NONE);
                    }
                }
            }

            return pUnit;
        }
/*####### Better Old World AI - Base DLL #######
  ### No Family for Enlisted Units       END ###
  ##############################################*/


        //copied for stacktrace log, no changes
        public override void changeEffectUnit(EffectUnitType eKey, SourceEffectUnitType eSource, int iChange, bool bForce = false)
        {
            if (iChange != 0 && eKey != EffectUnitType.NONE)
            {
                if (bForce || isEffectUnitValid(eKey))
                {
                    int iAnchoredTurns = getAnchoredTurns();

                    if (getTileID() != -1) // gets called from init method
                    {
                        if (infos().effectUnit(eKey).miVisionExtra != 0)
                        {
                            resetVisibility(-1);
                        }

                        if (infos().effectUnit(eKey).miWaterControlExtra != 0)
                        {
                            setAnchoredTurns(0);
                        }
                    }

                    updateLastData(DirtyType.mdEffectUnits, mpCurrentData.mdEffectUnits, ref mpLastUpdateData.mdEffectUnits);
                    changeEffectUnitDictionary(eKey, iChange);
                    MohawkAssert.Assert(getEffectUnitCount(eKey) >= 0, "negative effectUnit");

                    //stacktrace
                    if (getEffectUnitCount(eKey) < 0)
                    {
                        string effectUnitDescr = infos().effectUnit(eKey).mzType;
                        if (eSource != SourceEffectUnitType.NONE)
                        {
                            effectUnitDescr += " [Source: "+((int)eSource).ToStringCached()+"]";
                        }
                        UnityEngine.Debug.Log(effectUnitDescr);
                        UnityEngine.Debug.Log(System.Environment.StackTrace);
                    }

                    updateLastData(DirtyType.mdEffectUnitSources, mpCurrentData.mdEffectUnitSources, ref mpLastUpdateData.mdEffectUnitSources);
                    (EffectUnitType, SourceEffectUnitType) kKey = (eKey, eSource);
                    if (!mpCurrentData.mdEffectUnitSources.TryGetValue(kKey, out int iNumSources))
                    {
                        iNumSources = 0;
                    }
                    mpCurrentData.mdEffectUnitSources[kKey] = iNumSources + iChange;
                    MohawkAssert.Assert(iNumSources + iChange >= 0, "negative effectUnit source count");

                    changeRoadMovementModifier(infos().effectUnit(eKey).miRoadMovementModifier * iChange);

                    if (infos().effectUnit(eKey).mbZOC)
                    {
                        setZocCount(getZocCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbIgnoreZOC)
                    {
                        setIgnoreZocCount(getIgnoreZocCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbIgnoresDistance)
                    {
                        setIgnoreDistanceCount(getIgnoreDistanceCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbImmobile)
                    {
                        setImmobileCount(getImmobileCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbLastStand)
                    {
                        setLastStandCount(getLastStandCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbStunned)
                    {
                        setStunnedCount(getStunnedCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbCriticalImmune)
                    {
                        setCriticalImmuneCount(getCriticalImmuneCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbSpreadReligion)
                    {
                        setSpreadReligionCount(getSpreadReligionCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbTheology)
                    {
                        setEstablishTheologyCount(getEstablishTheologyCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbPromote)
                    {
                        setPromotableCount(getPromotableCount() + iChange);
                    }
                    if (infos().effectUnit(eKey).mbFamilyTerritoryOnly)
                    {
                        setFamilyTerritoryOnlyCount(getFamilyTerritoryOnlyCount() + iChange);
                    }
                    foreach (UnitTraitType eUnitTrait in infos().effectUnit(eKey).maeUnitTraitZOC)
                    {
                        changeUnitTraitZoc(eUnitTrait, iChange);
                    }
                    foreach (HeightType eHeight in infos().effectUnit(eKey).maeIgnoreHeightCost)
                    {
                        changeHeightIgnoreCount(eHeight, iChange);
                    }
                    foreach (VegetationType eVegetation in infos().effectUnit(eKey).maeIgnoreVegetationCost)
                    {
                        changeVegetationIgnoreCount(eVegetation, iChange);
                    }
                    foreach (VegetationType eVegetation in infos().effectUnit(eKey).maeIgnoreVegetationDefense)
                    {
                        changeIgnoreVegetationDefenseCount(eVegetation, iChange);
                    }
                    foreach (EffectUnitType eLoopEffectUnit in infos().effectUnit(eKey).maeEffectUnitImmune)
                    {
                        changeEffectUnitImmuneCount(eLoopEffectUnit, iChange);
                    }
                    foreach (EffectUnitType eLoopEffectUnit in infos().effectUnit(eKey).maeEffectUnitInvalid)
                    {
                        changeEffectUnitInvalidCount(eLoopEffectUnit, iChange);
                    }
                    foreach ((AttackType eAttack, int iValue) in infos().effectUnit(eKey).maiAttackValue)
                    {
                        changeAttackValue(eAttack, iChange * iValue);
                    }
                    foreach ((AttackType eAttack, int iPercent) in infos().effectUnit(eKey).maiAttackPercent)
                    {
                        changeAttackPercent(eAttack, iChange * iPercent);
                    }
                    foreach ((TerrainType eTerrain, int iModifier) in infos().effectUnit(eKey).maiTerrainFromModifier)
                    {
                        changeTerrainFromModifier(eTerrain, iChange * iModifier);
                    }
                    foreach ((HeightType eHeight, int iModifier) in infos().effectUnit(eKey).maiHeightFromModifier)
                    {
                        changeHeightFromModifier(eHeight, iChange * iModifier);
                    }
                    foreach ((VegetationType eVegetation, int iModifier) in infos().effectUnit(eKey).maiVegetationFromModifier)
                    {
                        changeVegetationFromModifier(eVegetation, iChange * iModifier);
                    }
                    foreach ((ImprovementType eVegetation, int iModifier) in infos().effectUnit(eKey).maiImprovementToModifier)
                    {
                        changeImprovementToModifier(eVegetation, iChange * iModifier);
                    }
                    foreach ((OccurrenceType eOccurrence, int iModifier) in infos().effectUnit(eKey).maiOccurrenceFromModifier)
                    {
                        changeOccurrenceFromModifier(eOccurrence, iChange * iModifier);
                    }
                    foreach ((UnitTraitType eUnitTrait, int iModifier) in infos().effectUnit(eKey).maiUnitTraitModifier)
                    {
                        changeUnitTraitModifier(eUnitTrait, iChange * iModifier);
                    }
                    foreach ((UnitTraitType eUnitTrait, int iModifier) in infos().effectUnit(eKey).maiUnitTraitModifierAttack)
                    {
                        changeUnitTraitAttackModifier(eUnitTrait, iChange * iModifier);
                    }
                    foreach ((UnitTraitType eUnitTrait, int iModifier) in infos().effectUnit(eKey).maiUnitTraitModifierDefense)
                    {
                        changeUnitTraitDefenseModifier(eUnitTrait, iChange * iModifier);
                    }
                    foreach ((UnitTraitType eUnitTrait, int iModifier) in infos().effectUnit(eKey).maiUnitTraitModifierMelee)
                    {
                        changeMeleeUnitTraitModifier(eUnitTrait, iChange * iModifier);
                    }
                    foreach ((TerrainTargetType eTerrainTarget, bool bHide) in infos().effectUnit(eKey).mabHideTerrainTarget)
                    {
                        if (bHide)
                        {
                            changeHideTerrainTargetCount(eTerrainTarget, iChange);
                        }
                    }
                    foreach ((TerrainTargetType eTerrainTarget, int iModifier) in infos().effectUnit(eKey).maiMeleeToClearTerrainTargetModifier)
                    {
                        changeMeleeToClearTerrainTargetModifier(eTerrainTarget, iChange * iModifier);
                    }

                    setFatigueExtra(getFatigueExtra() + infos().effectUnit(eKey).miFatigueExtra * iChange);
                    setMovementExtra(getMovementExtra() + infos().effectUnit(eKey).miMovementExtra * iChange);
                    setRangeExtra(getRangeExtra() + infos().effectUnit(eKey).miRangeExtra * iChange);
                    setWaterControlExtra(getWaterControlExtra() + infos().effectUnit(eKey).miWaterControlExtra * iChange);
                    setEffectStrengthModifier(getEffectStrengthModifier() + infos().effectUnit(eKey).miStrengthModifier * iChange);
                    setEffectAttackModifier(getEffectAttackModifier() + infos().effectUnit(eKey).miAttackModifier * iChange);
                    setEffectDefenseModifier(getEffectDefenseModifier() + infos().effectUnit(eKey).miDefenseModifier * iChange);
                    setAttackPerLevelModifier(getAttackPerLevelModifier() + infos().effectUnit(eKey).miPerLevelAttackModifier * iChange);
                    setEffectCriticalChance(getEffectCriticalChance() + infos().effectUnit(eKey).miCriticalChance * iChange);
                    setMeleeCounter(getMeleeCounter() + infos().effectUnit(eKey).miMeleeCounter * iChange);
                    setMeleeCounterAttackPercent(getMeleeCounterAttackPercent() + infos().effectUnit(eKey).miMeleeCounterPercent * iChange);
                    setAdjacentSameModifier(getAdjacentSameModifier() + infos().effectUnit(eKey).miAdjacentSameModifier * iChange);
                    setAdjacentSameAttackModifier(getAdjacentSameAttackModifier() + infos().effectUnit(eKey).miAdjacentSameAttackModifier * iChange);
                    setAdjacentSameDefenseModifier(getAdjacentSameDefenseModifier() + infos().effectUnit(eKey).miAdjacentSameDefenseModifier * iChange);
                    setAdjacentDifferentModifier(getAdjacentDifferentModifier() + infos().effectUnit(eKey).miAdjacentDifferentModifier * iChange);
                    setMarchCostModifier(getMarchCostModifier() + infos().effectUnit(eKey).miMarchCostModifier * iChange);
                    setRiverAttackModifier(getRiverAttackModifier() + infos().effectUnit(eKey).miRiverAttackModifier * iChange);
                    setWaterLandAttackModifier(getWaterLandAttackModifier() + infos().effectUnit(eKey).miWaterLandAttackModifier * iChange);
                    setHomeModifier(getHomeModifier() + infos().effectUnit(eKey).miHomeModifier * iChange);
                    setSettlementAttackModifier(getSettlementAttackModifier() + infos().effectUnit(eKey).miSettlementAttackModifier * iChange);
                    setConnectedAttackModifier(getConnectedAttackModifier() + infos().effectUnit(eKey).miConnectedAttackModifier * iChange);
                    setConnectedDefenseModifier(getConnectedDefenseModifier() + infos().effectUnit(eKey).miConnectedDefenseModifier * iChange);
                    setUrbanAttackModifier(getUrbanAttackModifier() + infos().effectUnit(eKey).miUrbanAttackModifier * iChange);
                    setUrbanDefenseModifier(getUrbanDefenseModifier() + infos().effectUnit(eKey).miUrbanDefenseModifier * iChange);
                    setDamagedUsModifier(getDamagedUsModifier() + infos().effectUnit(eKey).miDamagedUsModifier * iChange);
                    setDamagedUsDefenseModifier(getDamagedUsDefenseModifier() + infos().effectUnit(eKey).miDamagedUsDefenseModifier * iChange);
                    setDamagedThemModifier(getDamagedThemModifier() + infos().effectUnit(eKey).miDamagedThemModifier * iChange);
                    setVsGeneralModifier(getVsGeneralModifier() + infos().effectUnit(eKey).miVsGeneralModifier * iChange);
                    setVsGeneralDefenseModifier(getVsGeneralDefenseModifier() + infos().effectUnit(eKey).miVsGeneralDefenseModifier * iChange);
                    setHasGeneralModifier(getHasGeneralModifier() + infos().effectUnit(eKey).miHasGeneralModifier * iChange);
                    setFlankingAttackModifier(getFlankingAttackModifier() + infos().effectUnit(eKey).miFlankingAttackModifier * iChange);


                    if (!hasMoved())
                    {
                        changeEffectUnit(infos().effectUnit(eKey).meNoMoveEffectUnit, SourceEffectUnitType.MOVES, iChange, bForce);
                    }

                    if (getTileID() != -1) // gets called from init method
                    {
                        if (infos().effectUnit(eKey).miVisionExtra != 0)
                        {
                            resetVisibility(1);
                        }

                        if (infos().effectUnit(eKey).miRevealExtra != 0)
                        {
                            doTileReveal(tile(), player());
                        }

                        if (infos().effectUnit(eKey).miWaterControlExtra != 0)
                        {
                            setAnchoredTurns(iAnchoredTurns);
                        }
                    }

                    if (!game().IsInitializing) // we take care of adjacent effects after initialization
                    {
                        changeAdjacentEffectUnitOthers(infos().effectUnit(eKey).meAdjacentEffectUnit, iChange);
                    }

                    foreach (EffectUnitType eEffectUnitUnlock in infos().effectUnit(eKey).maeEffectUnitUnlock)
                    {
                        changeEffectUnit(eEffectUnitUnlock, eSource, iChange, bForce);
                    }
                    changeEffectUnit(infos().effectUnit(eKey).meAdjacentEffectUnit, eSource, iChange, bForce); // adjacent effect affects us too
                }
            }
        }

        public override void changeAdjacentEffectUnitUs(Tile pTile, int iChange, bool bPreview = false)
        {
            //UnityEngine.Debug.Log("Unit.changeAdjacentEffectUnitUs");

            if (iChange != 0 && pTile != null)
            {
                base.changeAdjacentEffectUnitUs(pTile, iChange, bPreview);

/*####### Better Old World AI - Base DLL #######
  ### Improvement gives Unit Effect    START ###
  ##############################################*/
                //replace with
                ((BetterAITile)pTile).doImprovementUnitEffect(iChange: iChange, iUnit: getID(), bPreview: bPreview);

                //if (pTile.hasActiveImprovement() && pTile.isFriendly(getTeam(), getTribe()))
                //{
                //    BetterAIInfoImprovement pImprovementInfo = (BetterAIInfoImprovement)(infos().improvement(pTile.getActiveImprovement()));
                //    EffectUnitType eImprovementEffectUnit = pImprovementInfo.meApplyEffectUnit;
                //    if (eImprovementEffectUnit != EffectUnitType.NONE)
                //    {
                //        if (isEffectUnitValid(eImprovementEffectUnit))
                //        {
                //            if (bPreview)
                //            {
                //                changeEffectUnitDictionary(eImprovementEffectUnit, iChange);
                //            }
                //            else
                //            {
                //                changeEffectUnit(eImprovementEffectUnit, SourceEffectUnitType.ADJACENT, iChange);
                //            }
                //        }
                //    }
                //}
/*####### Better Old World AI - Base DLL #######
  ### Improvement gives Unit Effect      END ###
  ##############################################*/

            }
        }

/*####### Better Old World AI - Base DLL #######
  ### Improvement Extra Range          START ###
  ##############################################*/
        public override int range(Tile pFromTile = null)
        {
            int iValue = base.range(pFromTile);
            if (pFromTile != null && iValue > 0 && !info().mbRangeFlat && pFromTile.hasActiveImprovement())
            {
                BetterAIInfoImprovement pImprovementInfo = (BetterAIInfoImprovement)(infos().improvement(pFromTile.getActiveImprovement()));
                iValue += pImprovementInfo.miRangeChange;
                return infos().utils().range(iValue, 1, infos().Globals.MAX_RANGE);
            }
            else
            {
                return iValue;
            }
        }
/*####### Better Old World AI - Base DLL #######
  ### Improvement Extra Range            END ###
  ##############################################*/

        //lines 6143-6233
        // used by pathfinder
        public override int getMovementCost(Tile pFromTile, Tile pToTile, int iCostSoFar, bool bForceWaterControl)
        {
            //using var profileScope = new UnityProfileScope("Unit.getMovementCost");
            //using (new UnityProfileScope("Unit.getMovementCost"))
            {
                int iCost = 0;

                if (pToTile.isWater() && !(info().mbWater))
                {
/*####### Better Old World AI - Base DLL #######
  ### Land Unit Water Movement         START ###
  ##############################################*/
                    if (!pFromTile.isWater())
                    {
                        iCost += ((BetterAIInfoGlobals)infos().Globals).BAI_EMBARKING_COST_EXTRA;
                        if (mbAmphibiousEmbark)
                        {
                            iCost -= ((BetterAIInfoGlobals)infos().Globals).BAI_HARBOR_OR_AMPHIBIOUS_EMBARKING_DISCOUNT;
                        }
                        else
                        {
                            if (pToTile.getImprovement() != ImprovementType.NONE)
                            {
                                if (pToTile.improvement().mbRotateTowardsLand) //this is how I detect harbor-type Improvements. True only for Harbor and Colossus
                                {
                                    iCost -= ((BetterAIInfoGlobals)infos().Globals).BAI_HARBOR_OR_AMPHIBIOUS_EMBARKING_DISCOUNT;
                                }
                            }
                        }
                    }

                    if (bForceWaterControl || pToTile.isWaterMovement(getTeam(), getTribe(), TeamType.NONE))
                    {
                        if (pToTile.getMovementCostExtra() == 0)
                        {
                            //return getWaterMovementCost();
                            return Math.Max(iCost, getWaterMovementCost());
                        }
                    }
/*####### Better Old World AI - Base DLL #######
  ### Land Unit Water Movement           END ###
  ##############################################*/
                }

                DirectionType eDirection = pFromTile.getDirection(pToTile);

                //moved to top
                //int iCost = 0;

                if (pToTile.getTerrain() != TerrainType.NONE)
                {
                    iCost += pToTile.terrain().miMovementCost;
                }

                if (pToTile.getHeight() != HeightType.NONE && !hasIgnoreHeightCost(pToTile.getHeight()))
                {
                    iCost += pToTile.height().miMovementCost;
                }

                if (pToTile.hasVegetation() && !hasIgnoreVegetationCost(pToTile.getVegetation()))
                {
                    iCost += infos().vegetation(pToTile.getVegetation()).miMovementCost;
                }

                iCost += game().getTerrainCostBonus(pToTile.getTerrain());
                iCost += pToTile.getMovementCostExtra();

                bool bRiverCrossing = (pFromTile.isRiver(eDirection) && !pFromTile.isBridge(pToTile, getPlayer()));
                if (bRiverCrossing)
                {
                    iCost += infos().Globals.RIVER_CROSSING_COST_EXTRA;

/*####### Better Old World AI - Base DLL #######
  ### Land Unit Water Movement         START ###
  ##############################################*/
                    if (mbAmphibiousEmbark)
                    {
                        iCost -= ((BetterAIInfoGlobals)infos().Globals).BAI_AMPHIBIOUS_RIVER_CROSSING_DISCOUNT;
                    }
                    else
                    {
                        if (pFromTile.isRoad() && pToTile.isRoad())
                        {
                            if (getTeam() != TeamType.NONE && pFromTile.getTeam() != TeamType.NONE && pToTile.getTeam() != TeamType.NONE)
                            {
                                //if (getTeam() == pFromTile.getTeam() && getTeam() == pToTile.getTeam())
                                //if (game().areTeamsAllied(pFromTile.getTeam(), getTeam()) && game().areTeamsAllied(pToTile.getTeam(), getTeam()))
                                if (isAlliedWith(pFromTile.getTeam(), TribeType.NONE) && isAlliedWith(pToTile.getTeam(), TribeType.NONE))
                                {
                                    iCost -= ((BetterAIInfoGlobals)infos().Globals).BAI_TEAM_TERRITORY_ROAD_RIVER_CROSSING_DISCOUNT;
                                }
                            }
                        }
                    }
/*####### Better Old World AI - Base DLL #######
  ### Land Unit Water Movement           END ###
  ##############################################*/
                }

                if (pToTile.isRiver())
                {
                    iCost += game().getRiverCostBonus();
                }

                if (pFromTile.isNeutralOrFriendly(getTeam(), getTribe()) && pToTile.isNeutralOrFriendly(getTeam(), getTribe()))
                {
                    if (infos().Globals.RIVER_MOVEMENT_COST != -1)
                    {
                        if (hasPlayer())
                        {
                            if (player().isRiverMovementUnlock() || (game().areTeamsAllied(pFromTile.getTeam(), getTeam()) && game().areTeamsAllied(pToTile.getTeam(), getTeam())))
                            {
                                if (pFromTile.isRiverMovement(pToTile, eDirection, this))
                                {
                                    iCost = Math.Min(iCost, infos().Globals.RIVER_MOVEMENT_COST + game().getRiverCostBonus());
                                }
                            }
                        }
                    }

                    if (!bRiverCrossing)
                    {
                        int iFinishedMovementFrom = 0;

                        if (pFromTile.isRoad())
                        {
                            iFinishedMovementFrom = infos().utils().modify(infos().Globals.ROAD_MOVEMENT_COST, getRoadMovementModifier());
                        }

                        int iFinishedMovementTo = 0;

                        if (pToTile.isRoad())
                        {
                            iFinishedMovementTo = infos().utils().modify(infos().Globals.ROAD_MOVEMENT_COST, getRoadMovementModifier());
                        }

                        if ((iFinishedMovementFrom != 0) && (iFinishedMovementTo != 0))
                        {
                            iCost = Math.Min(iCost, Math.Max(iFinishedMovementFrom, iFinishedMovementTo));
                        }
                    }
                }

                return iCost;
            }
        }

/*####### Better Old World AI - Base DLL #######
  ### Better bounce tile search        START ###
  ##############################################*/
        public virtual bool isHiddenTileFrom(TeamType eTeam, Tile pTile, bool bSameArea, bool bIncludeTemp = true)
        {

            if (bSameArea && pTile.getArea() != tile().getArea())
            {
                return false;
            }

            return base.isHiddenTileFrom(eTeam, pTile, bIncludeTemp: bIncludeTemp);
        }
        public virtual bool isHiddenTileFromAndCloser(TeamType eTeam, Tile pTestTile, HashSet<Tile> otherTiles, bool bSameArea = false)
        {
            if (pTestTile.impassable())
            {
                return false;
            }

            if (bSameArea && pTestTile.getArea() != tile().getArea())
            {
                return false;
            }

            if (!(isHiddenTileFrom(eTeam, pTestTile)))
            {
                return false;
            }

            if (!(isTileCloserOrTeamTerritory(eTeam, pTestTile, otherTiles)))
            {
                return false;
            }

            return true;
        }

        public virtual bool isTileCloserOrTeamTerritory(TeamType eTeam, Tile pTestTile, HashSet<Tile> otherTiles, bool bSameArea = false)
        {
            if (tile() == pTestTile)
            {
                return true;
            }

            if (pTestTile.impassable())
            {
                return false;
            }

            if (otherTiles == null || otherTiles.Count() == 0)
            {
                return true;
            }

            if (bSameArea) //for land units on water, or water units on land, bSameArea will always be false, so info().mbWater implies tile().isWater() here
            {
                if (info().mbWater ? pTestTile.getArea() != tile().getArea() : pTestTile.getLandSection() != tile().getLandSection())
                {
                    return false;
                }

                //no check for team territory here. Could have somewhat undesired results if city territory crosses blockers but that should be extremely rare.

                if (!(((BetterAITile)pTestTile).isPathShorterToOtherTiles(tile(), otherTiles, eTeam, info().mbWater)))
                {
                    return false;
                }
            }
            else
            {
                if (tile().getTeam() != TeamType.NONE && tile().getTeam() == getTeam())
                {
                    return true;
                }

                if (!(((BetterAITile)pTestTile).isDistanceCloserToOtherTiles(tile(), otherTiles)))
                {
                    return false;
                }
            }

            return true;
        }
/*####### Better Old World AI - Base DLL #######
  ### Better bounce tile search          END ###
  ##############################################*/

        //lines 6929-6939
        public override Tile bounceTile(TeamType eTeamTerritoryAvoid = TeamType.NONE, Tile pAvoidTile = null, Unit pIgnoreUnit = null, bool bHiddenOnly = false)
        {
            //UnityEngine.Debug.Log("Unit.bounceTile");

            if (((BetterAIInfoGlobals)infos().Globals).BAI_BETTER_BOUNCE == 0 || player() == null || player().getCities() == null || player().getCities().Count() == 0)
            {
                return base.bounceTile(eTeamTerritoryAvoid, pAvoidTile, pIgnoreUnit, bHiddenOnly);
            }

/*####### Better Old World AI - Base DLL #######
  ### Better bounce tile search        START ###
  ##############################################*/
            //collect tile IDs of cities on the same land section / water area
            using (var citytileListScoped = CollectionCache.GetHashSetScoped<Tile>())
            {
                HashSet<Tile> aiCityTiles = citytileListScoped.Value;
                bool bSameArea = true;
                int iRequiresArea = tile().getArea();
                Tile pTile;

                bool switchOffAreaLimit()
                {
                    if (bSameArea)
                    {
                        bSameArea = false;
                        iRequiresArea = -1;

                        aiCityTiles.Clear();

                        //if we couldn't place it on the same continent, add all other remaining cities too
                        foreach (int iCityID in player().getCities())
                        {
                            City pLoopCity = game().city(iCityID);
                            if (pLoopCity != null)
                            {
                                Tile pLoopCityTile = pLoopCity.tile();
                                aiCityTiles.Add(pLoopCityTile);
                            }
                        }

                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }

                if (tile().isLand())
                {
                    foreach (int iCityID in player().getCities())
                    {
                        City pLoopCity = game().city(iCityID);
                        if (pLoopCity != null)
                        {
                            Tile pLoopCityTile = pLoopCity.tile();
                            if (tile().getLandSection() == pLoopCityTile.getLandSection())
                            {
                                aiCityTiles.Add(pLoopCityTile);
                            }
                        }

                    }
                }
                else //isWater
                {
                    foreach (int iCityID in player().getCities())
                    {
                        City pLoopCity = game().city(iCityID);
                        if (pLoopCity != null)
                        {
                            foreach (int iLoopTileID in pLoopCity.getTerritoryTiles())
                            {
                                Tile pLoopTile = game().tile(iLoopTileID);
                                if (pLoopTile.isWater() && tile().getArea() == pLoopTile.getArea())
                                {
                                    aiCityTiles.Add(pLoopTile);
                                }
                            }
                        }
                    }
                }
                if (aiCityTiles.Count() == 0 || tile().isWater() != info().mbWater)
                {
                    switchOffAreaLimit();
                }

                //Tile pTile = game().findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, -1, null, x => isHiddenTileFrom(TeamType.NONE, x));

                //first, try to stay in the same area
                do
                {
                    if (bHiddenOnly || isHiddenFrom())
                    {
                        pTile = ((BetterAIGame)game()).findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, iRequiresArea, null, x => isHiddenTileFromAndCloser(TeamType.NONE, x, aiCityTiles, bSameArea: bSameArea), pAvoidTile: pAvoidTile, pIgnoreUnit: pIgnoreUnit);
                        if (pTile != null) return pTile;

                        pTile = ((BetterAIGame)game()).findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, iRequiresArea, null, x => isHiddenTileFrom(TeamType.NONE, x), pAvoidTile: pAvoidTile, pIgnoreUnit: pIgnoreUnit);
                        if (pTile != null) return pTile;
                    }
                    else
                    {
                        pTile = ((BetterAIGame)game()).findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, iRequiresArea, null, x => isTileCloserOrTeamTerritory(TeamType.NONE, x, aiCityTiles, bSameArea: bSameArea), pAvoidTile: pAvoidTile, pIgnoreUnit: pIgnoreUnit);
                        if (pTile != null) return pTile;

                        //units won't jump to different land masses/water bodies if there is any tile available, even if it's further away.
                        //pTile = game().findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, iRequiresArea, null, pRequiresHidden: null, pAvoidTile: pAvoidTile, pIgnoreUnit: pIgnoreUnit);
                        pTile = ((BetterAIGame)game()).findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, iRequiresArea, null, null, pAvoidTile: pAvoidTile, pIgnoreUnit: pIgnoreUnit);
                        if (pTile != null) return pTile;
                    }
                } while (switchOffAreaLimit());

/*####### Better Old World AI - Base DLL #######
  ### Better bounce tile search          END ###
  ##############################################*/

                //pTile = game().findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, false, -1, null, pRequiresHidden: null, pAvoidTile: pAvoidTile, pIgnoreUnit: pIgnoreUnit);
                pTile = game().findUnitTileNearby(getType(), tile(), getPlayer(), getTribe(), eTeamTerritoryAvoid, false, null, -1, null, null, pAvoidTile, pIgnoreUnit);

                return pTile;
            }
        }

        //lines 6933-7061
        public override bool canTargetTile(Tile pFromTile, Tile pToTile)
        {
            if (base.canTargetTile(pFromTile, pToTile))
            {
                if (!info().mbMelee && getCooldown() == infos().Globals.ROUT_COOLDOWN && ((BetterAIInfoGlobals)infos().Globals).BAI_RANGED_UNIT_ROUTING_REQUIRES_MELEE_RANGE == 1)
                {
                    return pFromTile.isTileAdjacent(pToTile);
                }
                return true;
            }
            return false;
        }

        //there are no real changes here but I got null ref errors before so this stays
        //lines 8219-8534
        public override void attackUnitOrCity(Tile pToTile, Player pActingPlayer)
        {

            MohawkAssert.Assert(canAttackUnitOrCity(pToTile, pActingPlayer));

            bool bSettlementAttack = pToTile.hasImprovementTribeSite();
            bool bCityAttack = canDamageCity(pToTile);
            bool bOwnerActing = pActingPlayer != null && pActingPlayer == player();

            Unit pDefendingUnit = pToTile.defendingUnit();
            Character pToGeneral = pDefendingUnit?.general();
            using var defendingUnitsScoped = CollectionCache.GetListScoped<Attack>();
            List<Attack> apDefendingTileOutcomes = defendingUnitsScoped.Value;
            City pCity = pToTile.city();

            int cityHpBeforeAttacked = -1;
            if (pCity != null)
            {
                cityHpBeforeAttacked = pCity.getHP();
            }

            game().startClientMessageQueuing();

            Tile pFromTile = tile();

            using (var unitListScoped = CollectionCache.GetListScoped<int>())
            using (var playerSetScoped = CollectionCache.GetHashSetScoped<PlayerType>())
            {
                pToTile.getAliveUnits(unitListScoped.Value);
                foreach (int iLoopUnit in unitListScoped.Value)
                {
                    Unit pLoopUnit = game().unit(iLoopUnit);
                    if (pLoopUnit.hasPlayer())
                    {
                        playerSetScoped.Value.Add(pLoopUnit.getPlayer());
                    }
                }
                if (pCity != null && pCity.hasPlayer())
                {
                    playerSetScoped.Value.Add(pCity.getPlayer());
                }
                for (PlayerType ePlayer = 0; ePlayer < game().getNumPlayers(); ++ePlayer)
                {
                    if (playerSetScoped.Value.Contains(ePlayer))
                    {
                        Player pLoopPlayer = game().player(ePlayer);
                        pFromTile.startVisibleTime(pLoopPlayer, 1);
                    }
                }
            }

            using var tileTextScoped = CollectionCache.GetListScoped<TileText>();
            List<TileText> azTileTexts = tileTextScoped.Value;

            int iCounterDamage = getCounterAttackDamage(pDefendingUnit, pToTile, TeamType.NONE);

            int iKills = attackTile(pFromTile, pToTile, true, 100, pActingPlayer, azTileTexts, apDefendingTileOutcomes);

            for (AttackType eLoopAttack = 0; eLoopAttack < infos().attacksNum(); eLoopAttack++)
            {
                int iValue = getAttackValue(eLoopAttack);
                if (iValue > 0)
                {
                    using (var tilesScoped = CollectionCache.GetListScoped<int>())
                    {
                        pFromTile.getAttackTiles(tilesScoped.Value, pToTile, getType(), eLoopAttack, iValue);

                        foreach (int iLoopTile in tilesScoped.Value)
                        {
                            Tile pLoopTile = game().tile(iLoopTile);

                            if (canDamageUnitOrCity(pLoopTile) && pLoopTile.isVisible(getTeam()))
                            {
                                Unit pLoopDefendingUnit = pLoopTile.defendingUnit();

                                iKills += attackTile(pFromTile, pLoopTile, false, attackPercent(eLoopAttack), pActingPlayer, azTileTexts, apDefendingTileOutcomes);
                            }
                        }
                    }
                }
            }

            changeDamageText(iCounterDamage, azTileTexts);

            if (iKills > 0 && hasHealKill())
            {
                heal(pActingPlayer, bActive: false);
            }

            if (info().mbMelee && pDefendingUnit != null && pToTile.isWater() == pFromTile.isWater())
            {
                if (pDefendingUnit.isFortify())
                {
                    ((BetterAIUnit)pDefendingUnit).changeFortifyTurns(-1);
                }
                if (pDefendingUnit.isFormation())
                {
                    ((BetterAIUnit)pDefendingUnit).changeFormationTurns(-1);
                }
            }

            if (!bCityAttack && pDefendingUnit != null && pDefendingUnit.isAlive())
            {
                if (hasPush(pDefendingUnit))
                {
                    using (var unitListScoped = CollectionCache.GetListScoped<int>())
                    {
                        pToTile.getAliveUnits(unitListScoped.Value);

                        foreach (int iLoopUnit in unitListScoped.Value)
                        {
                            Unit pLoopUnit = game().unit(iLoopUnit);

                            if (canDamageUnit(pLoopUnit))
                            {
                                Tile pPushTile = getPushTile(pLoopUnit, pFromTile, pToTile);
                                if (pPushTile != null)
                                {
                                    ((BetterAIUnit)pLoopUnit).setTileID(pPushTile.getID(), true, true, pActingPlayer, azTileTexts);

                                    if ((pLoopUnit.getCooldown() == infos().Globals.UNLIMBERED_COOLDOWN) || (pLoopUnit.getCooldown() == infos().Globals.ANCHORED_COOLDOWN))
                                    {
                                        pLoopUnit.doCooldown(infos().Globals.ATTACKED_COOLDOWN, bForce: true);
                                    }


/*####### Better Old World AI - Base DLL #######
  ### Protect against Null Ref         START ###
  ##############################################*/
                                    //game().addTileTextAllPlayers(ref azTileTexts, pLoopUnit.getTileID(), () => TextManager.TEXT(infos().effectUnit(getPushEffectUnit()).mName));
                                    //game().addTileTextAllPlayers(azTileTexts, pLoopUnit.getTileID(), () => TextManager.TEXT(infos().effectUnit(getPushEffect()).mName));
                                    game().addTileTextAllPlayers(azTileTexts, pLoopUnit.getTileID(), () => TextManager.TEXT("TEXT_EFFECTUNIT_PANIC"));
/*####### Better Old World AI - Base DLL #######
  ### Protect against Null Ref           END ###
  ##############################################*/


                                }
                                else if (infos().Globals.PANIC_NO_ESCAPE_EFFECTUNIT != EffectUnitType.NONE)
                                {
                                    pLoopUnit.applyEffectUnitTurns(infos().Globals.PANIC_NO_ESCAPE_EFFECTUNIT, 1, infos().Globals.PANIC_NO_ESCAPE_EFFECTUNIT_TURNS, azTileTexts);
                                }
                            }
                        }
                    }
                }
            }

            act(pActingPlayer);

            if (getHP() > 0)
            {
                doCombatXP(iKills, azTileTexts);

                if (apDefendingTileOutcomes.Count > 0 && apDefendingTileOutcomes[0].eOutcome.HasFlag(AttackOutcome.ADVANCE))
                {
                    setTileID(pToTile.getID(), true, true, pActingPlayer, azTileTexts);
                }

                if (apDefendingTileOutcomes.Count > 0 && apDefendingTileOutcomes[0].eOutcome.HasFlag(AttackOutcome.ROUT))
                {
                    doCooldown(infos().Globals.ROUT_COOLDOWN);
                    if (hasPlayer())
                    {
                        changeRoutChain(1, pActingPlayer);
                    }

/*####### Better Old World AI - Base DLL #######
  ### Protect against Null Ref         START ###
  ##############################################*/
                    //game().addTileTextAllPlayers(ref azTileTexts, pLoopUnit.getTileID(), () => TextManager.TEXT(infos().effectUnit(getPushEffectUnit()).mName));
                    //game().addTileTextAllPlayers(azTileTexts, pFromTile.getID(), () => TextManager.TEXT(infos().effectUnit(getDefenderRoutEffectUnit(pDefendingUnit)).mName));
                    game().addTileTextAllPlayers(azTileTexts, pFromTile.getID(), () => TextManager.TEXT("TEXT_EFFECTUNIT_PANIC"));
/*####### Better Old World AI - Base DLL #######
  ### Protect against Null Ref           END ###
  ##############################################*/

                }
                else
                {
                    if (getCooldown() == infos().Globals.ROUT_COOLDOWN)
                    {
                        changeRoutChain(1, pActingPlayer);
                        // don't allow infinite attacks after rout
                        setCooldown(infos().Globals.ATTACK_COOLDOWN);
                    }

                    doCooldown(infos().Globals.ATTACK_COOLDOWN, bTestTurn: true);
                }
            }
            else
            {
                killBones();
            }

            if (hasPlayer())
            {
                player().setRecentAttacks(pToTile.getID(), player().getRecentAttacks(pToTile.getID()) + 1);

                if (pDefendingUnit != null)
                {
                    if (isHuman() && pDefendingUnit.isHuman())
                    {
                        game().incrementRecentHumanAttacks();
                    }

                    if (pDefendingUnit.isTribe())
                    {
                        player().addMemory(infos().Globals.TRIBE_ATTACKED_UNIT_MEMORY, eTribe: pDefendingUnit.getTribe());
                    }
                    else
                    {
                        player().addMemory(infos().Globals.PLAYER_ATTACKED_UNIT_MEMORY, ePlayer: pDefendingUnit.getPlayer());
                    }

                    if (pDefendingUnit.isTribe())
                    {
                        for (TeamType eLoopTeam = 0; eLoopTeam < game().getNumTeams(); eLoopTeam++)
                        {
                            if (game().isTeamAlive(eLoopTeam) && !(game().teamDiplomacy(getTeam(), eLoopTeam).mbHostile))
                            {
                                if (getTeam() != eLoopTeam)
                                {
                                    if ((pDefendingUnit.getRebelTeam() == eLoopTeam) || pDefendingUnit.isRaidTeam(eLoopTeam))
                                    {
                                        player().addMemoryTeam(infos().Globals.PLAYER_ATTACKED_ENEMY_MEMORY, eLoopTeam);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        for (TeamType eLoopTeam = 0; eLoopTeam < game().getNumTeams(); eLoopTeam++)
                        {
                            if (game().isTeamAlive(eLoopTeam) && !(game().teamDiplomacy(getTeam(), eLoopTeam).mbHostile))
                            {
                                if ((getTeam() != eLoopTeam) && (pDefendingUnit.getTeam() != eLoopTeam))
                                {
                                    if (game().isHostileUnit(eLoopTeam, TribeType.NONE, pDefendingUnit))
                                    {
                                        player().addMemoryTeam(infos().Globals.PLAYER_ATTACKED_ENEMY_MEMORY, eLoopTeam);
                                    }
                                }
                            }
                        }

                        for (TribeType eLoopTribe = 0; eLoopTribe < infos().tribesNum(); eLoopTribe++)
                        {
                            if (game().isDiplomacyTribeAlive(eLoopTribe) && !(game().tribeDiplomacy(eLoopTribe, getTeam()).mbHostile))
                            {
                                if (game().isHostileUnit(TeamType.NONE, eLoopTribe, pDefendingUnit))
                                {
                                    player().addMemory(infos().Globals.TRIBE_ATTACKED_ENEMY_MEMORY, eTribe: eLoopTribe);
                                }
                            }
                        }
                    }
                }

                if (bCityAttack)
                {
                    if (pCity.isTribe())
                    {
                        player().addMemory(infos().Globals.TRIBE_ATTACKED_SETTLEMENT_MEMORY, eTribe: pCity.getTribe());
                    }
                    else
                    {
                        player().addMemory(infos().Globals.PLAYER_ATTACKED_CITY_MEMORY, ePlayer: pCity.getPlayer());
                    }

                    if (!(pCity.isTribe()))
                    {
                        for (TeamType eLoopTeam = 0; eLoopTeam < game().getNumTeams(); eLoopTeam++)
                        {
                            if (game().isTeamAlive(eLoopTeam) && !(game().teamDiplomacy(getTeam(), eLoopTeam).mbHostile))
                            {
                                if ((getTeam() != eLoopTeam) && (pCity.getTeam() != eLoopTeam))
                                {
                                    if (game().isHostileCity(eLoopTeam, TribeType.NONE, pCity))
                                    {
                                        player().addMemoryTeam(infos().Globals.PLAYER_ATTACKED_ENEMY_MEMORY, eLoopTeam);
                                    }
                                }
                            }
                        }

                        for (TribeType eLoopTribe = 0; eLoopTribe < infos().tribesNum(); eLoopTribe++)
                        {
                            if (game().isDiplomacyTribeAlive(eLoopTribe) && !(game().tribeDiplomacy(eLoopTribe, getTeam()).mbHostile))
                            {
                                if (game().isHostileCity(TeamType.NONE, eLoopTribe, pCity))
                                {
                                    player().addMemory(infos().Globals.TRIBE_ATTACKED_ENEMY_MEMORY, eTribe: eLoopTribe);
                                }
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < apDefendingTileOutcomes.Count; ++i)
            {
                if (doAttackEvents(apDefendingTileOutcomes[i], i == 0, pActingPlayer))
                {
                    break;
                }
            }

            // Ordering note: do not move this check before doAttackEvents because the events we may trigger
            // depend on whether the unit routed naturally. so this is a followup check specifically for advancing the attacker
            if (getHP() > 0 && pDefendingUnit != null && pDefendingUnit.isDead())
            {
                for (int i = 0; i < apDefendingTileOutcomes.Count; ++i)
                {
                    Attack zAttack = apDefendingTileOutcomes[i];
                    if (zAttack.pUnit != pDefendingUnit)
                    {
                        continue;
                    }
                    if (!zAttack.eOutcome.HasFlag(AttackOutcome.KILL) && !zAttack.eOutcome.HasFlag(AttackOutcome.CAPTURED) && !zAttack.eOutcome.HasFlag(AttackOutcome.ADVANCE)
                        && canAdvanceAfterAttack(pFromTile, pToTile, pDefendingUnit, true, bTestUnits: true, pActingPlayer))
                    {
                        setTileID(pToTile.getID(), true, true, pActingPlayer, azTileTexts);
                        zAttack.eOutcome |= AttackOutcome.ADVANCE;

                        if (canHaveRoutCooldown(pToTile, pToTile, pDefendingUnit, pActingPlayer))
                        {
                            zAttack.eOutcome |= AttackOutcome.ROUT;
                            doCooldown(infos().Globals.ROUT_COOLDOWN, bForce: true);
                            if (hasPlayer())
                            {
                                changeRoutChain(1, pActingPlayer);
                            }
                            game().addTileTextAllPlayers(azTileTexts, pFromTile.getID(), () => TextManager.TEXT(infos().effectUnit(getDefenderRoutEffectUnit(pDefendingUnit)).mName));
                        }

                        apDefendingTileOutcomes[i] = zAttack;
                    }
                    break;
                }
            }


            if (hasPlayer())
            {
                if (!(pToTile.hasNotHiddenUnit(getTeam())))
                {
                    if (pToTile.hasImprovementTribeSite())
                    {
                        player().addMemory(infos().Globals.TRIBE_ATTACKED_SETTLEMENT_MEMORY, eTribe: pToTile.getImprovementTribeSite());

                        player().pushLogData(() => TextManager.TEXT("TEXT_GAME_CAMP_DESTROYED_LOG_DATA", HelpText.buildTribeLinkVariable(pToTile.getImprovementTribeSite(), game()), HelpText.buildImprovementLinkVariable(pToTile.getImprovement(), game(), pToTile)), GameLogType.CAMP_DESTROYED, getTileID());
                    }

                    if (pActingPlayer != null)
                    {
                        game().doTileTexts(mapBuilders => pToTile.doImprovementBonus(mapBuilders, this, pActingPlayer, bOwnerActing), pToTile.getID(), azTileTexts, ePlayer => game().areTeamsAllied(game().player(ePlayer).getTeam(), pActingPlayer.getTeam()));
                    }
                }
            }

            if (apDefendingTileOutcomes.Count > 0)
            {
                game().sendUnitBattleAction(this, pDefendingUnit, pFromTile, pToTile, pDefendingUnit?.tile(), apDefendingTileOutcomes, azTileTexts, pActingPlayer?.getPlayer() ?? PlayerType.NONE, bSettlementAttack, cityHpBeforeAttacked);    // send asap, since unit may have been removed
                game().doNetwork(); // to update health bars
                game().sendPendingClientMessages();
            }

        }

        //lines 8432-8470
        //getPushTile no longer uses bounce


        //lines 8904-9037
        //attackTile: Cities immune to critial no longer needed


/*####### Better Old World AI - Base DLL #######
  ### Attack Heal                      START ###
  ##############################################*/
        public virtual int getAttackHeal(Tile pFromTile, Tile pToTile, Unit pToUnit)
        {
            int iValue = 0;
            if (pFromTile != null && pToTile != null)
            {
                if (pFromTile.isTileAdjacent(pToTile) && pFromTile.isWater() == pToTile.isWater())
                {
                    foreach (EffectUnitType eLoopEffectUnit in getEffectUnits())
                    {
                        if (((BetterAIInfoEffectUnit)infos().effectUnit(eLoopEffectUnit)).miHealAttack != 0 && !(pToUnit.isImmuneEffectUnit(eLoopEffectUnit)))
                        {
                            iValue += ((BetterAIInfoEffectUnit)infos().effectUnit(eLoopEffectUnit)).miHealAttack;
                        }
                    }
                }
            }

            return iValue;
        }
/*####### Better Old World AI - Base DLL #######
  ### Attack Heal                        END ###
  ##############################################*/

        //lines 8844-8898
        public override int getCounterAttackDamage(Tile pFromTile, Unit pToUnit, Tile pToTile, TeamType eVisibilityTeam, bool bCheckHostileCity = true)
        {
            //slightly rearranged to fit in Attack Heal

            if (!info().mbMelee)
            {
                return 0;
            }
            if (getHP() == 0)
            {
                return 0;
            }

            int iValue = 0;

            if (canDamageCity(pToTile, bCheckHostileCity))
            {
                iValue += infos().Globals.COUNTER_CITY_DAMAGE;
            }
            else if (pToUnit != null)
            {

                if (pToUnit.info().mbWater == info().mbWater && ((BetterAIUnit)pToUnit).canCounterattack(pToTile, this, pFromTile, eVisibilityTeam))
                {
                    int iPercentAttack = ((BetterAIUnit)pToUnit).getCounterPercentOfAttack();
                    if (iPercentAttack > 0)
                    {
                        iValue += pToUnit.attackUnitDamage(pFromTile, pToTile, this, getTeam(), false) * iPercentAttack / 100;
                    }
                    else
                    {
                        iValue += ((BetterAIUnit)pToUnit).getMeleeCounter();
                    }
                    
                    if (getCooldown() == infos().Globals.ROUT_COOLDOWN)
                    {
                        iValue += infos().Globals.COUNTER_ROUT_DAMAGE;
                    }
/*####### Better Old World AI - Base DLL #######
  ### Attack Heal                      START ###
  ##############################################*/
                    //not while routing, only for melee
                    else
                    {
                        int iAttackHeal = getAttackHeal(pFromTile, pToTile, pToUnit);
                        if (iAttackHeal != 0)
                        {
                            iValue -= iAttackHeal;
                            iValue = Math.Max(iValue, getHP() - getHPMax());
                        }
                    }
/*####### Better Old World AI - Base DLL #######
  ### Attack Heal                        END ###
  ##############################################*/
                }
            }

            return Math.Min(iValue, (getHP() - 1));
        }


        protected override bool canCounterattack(Tile pFromTile, Unit pToUnit, Tile pToTile, TeamType eVisibilityTeam)
        {
            if (!canDamage())
            {
                return false;
            }
            if (info().mbUnlimber)
            {
                if (!isUnlimbered())
                {
                    return false;
                }
                if (!at(pFromTile))
                {
                    return false;
                }
            }
            if (isStunned())
            {
                return false;
            }
            if (!canTargetTile(pFromTile, pToTile))
            {
                return false;
            }

/*####### Better Old World AI - Base DLL #######
  ### Flanking/Counterattack           START ###
  ##############################################*/
            //if (pToTile.flankingAttack(pToUnit, pFromTile, eVisibilityTeam))
            if (((BetterAIInfoGlobals)infos().Globals).BAI_FLANKING_DISABLES_COUNTERATTACK > 0 && pToTile.flankingAttack(pToUnit, pFromTile, eVisibilityTeam))
/*####### Better Old World AI - Base DLL #######
  ### Flanking/Counterattack             END ###
  ##############################################*/
            {
                return false;
            }
            return true;
        }

        //lines 9063-9089
        public override bool canPillage(Tile pTile, Player pActingPlayer, bool bTestEnabled = true)
        {
            if (base.canPillage(pTile, pActingPlayer, bTestEnabled))
            {
/*####### Better Old World AI - Base DLL #######
  ### No Raider Ships                  START ###
  ##############################################*/
                TribeType eTribe = getTribe();
                if (eTribe != TribeType.NONE && pTile.isWater() && !(info().mbWater) && infos().tribe(eTribe).mbWaterMove
                    && ((BetterAIInfoGlobals)infos().Globals).BAI_RAIDER_WATER_PILLAGE_DELAY_TURNS > 0)
                {
                    //stolen from City.doDistantRaidTurn
                    if (game().getTurn() < (game().tribeLevel().miRaidStartTurn + ((BetterAIInfoGlobals)infos().Globals).BAI_RAIDER_WATER_PILLAGE_DELAY_TURNS))
                    {
                        return false;
                    }
                }
/*####### Better Old World AI - Base DLL #######
  ### No Raider Ships                    END ###
  ##############################################*/

                return true;
            }
            else return false;
        }

/*####### Better Old World AI - Base DLL #######
  ### Agent Network Cost Scaling       START ###
  ##############################################*/
        //lines 10543-10553
        public virtual int getAgentNetworkCost(City pCity)
        {
            int iCost = base.getAgentNetworkCost();

            iCost += ((BetterAIInfoGlobals)infos().Globals).BAI_AGENT_NETWORK_COST_PER_CULTURE_LEVEL * (((int)pCity.getCulture()) + pCity.getCultureStep() + 1);

            return iCost;
        }

        //lines 10554-10613
        public override bool canCreateAgentNetwork(Tile pTile, City pCity, Player pActingPlayer, bool bTestEnabled = true)
        {
            bool bNoTest = base.canCreateAgentNetwork(pTile, pCity, pActingPlayer, false);
            if (!bNoTest)
            {
                return false;
            }
            else
            {
                if (bTestEnabled)
                {
                    if (pActingPlayer.getMoneyWhole() < getAgentNetworkCost(pCity)) //now with a parameter
                    {
                        return false;
                    }

                    if (!canUseUnit(pActingPlayer))
                    {
                        return false;
                    }

                    if (!canAct(pActingPlayer, 0))
                    {
                        return false;
                    }

                    if (!(player().isAgentUnlock()))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        //lines 10618-10628
        public override void createAgentNetwork(City pCity, Player pActingPlayer)
        {
            MohawkAssert.Assert(canCreateAgentNetwork(tile(), pCity, pActingPlayer));

            pActingPlayer.changeMoneyWhole(-(getAgentNetworkCost(pCity)));
            makeAgent(pCity);
        }
/*####### Better Old World AI - Base DLL #######
  ### Agent Network Cost Scaling         END ###
  ##############################################*/

        public override bool canUpgradeFromToUnit(UnitType eFromUnit, UnitType eToUnit, int iTimeout = 0)
        {
/*####### Better Old World AI - Base DLL #######
  ### Circular Upgrades                START ###
  ##############################################*/
            if (eFromUnit == eToUnit)
            {
                return false;
            }

            //if (iTimeout > 100)
            //{
            //    MohawkAssert.Assert(false, "unit upgrade circular reference");
            //    return false;
            //}


            //if (infos().unit(eFromUnit).maeUpgradeUnit.Contains(eToUnit))
            //{
            //    return true;
            //}
            
            //if (infos().unit(eFromUnit).maeDirectUpgradeUnit.Contains(eToUnit))
            //{
            //    return true;
            //}

            ////tribe upgrade moved to the end

            //foreach (UnitType eLoopUnit in infos().unit(eFromUnit).maeUpgradeUnit)
            //{
            //    if (canUpgradeFromToUnit(eLoopUnit, eToUnit, (iTimeout + 1)))
            //    {
            //        return true;
            //    }
            //}

            if (((BetterAIInfoUnit)infos().unit(eFromUnit)).mseUpgradeUnitAccumulated.Contains(eToUnit))
            {
                return true;
            }
/*####### Better Old World AI - Base DLL #######
  ### Circular Upgrades                  END ###
  ##############################################*/

            if (hasOriginalTribe())
            {
                if (infos().unit(eFromUnit).maeTribeUpgradeUnit[getOriginalTribe()] == eToUnit)
                {
                    return true;
                }
            }

            return false;
        }

/*####### Better Old World AI - Base DLL #######
  ### No chopping with invisible units START ###
  ##############################################*/
        //lines 13401-13432
        public override bool canRemoveVegetation(Tile pTile, Player pActingPlayer, bool bTestEnabled = true, bool bTestImprovement = true, bool bTestOrders = true)
        {
            return base.canRemoveVegetation(pTile, pActingPlayer, bTestEnabled, bTestImprovement, bTestOrders) && (((BetterAIInfoGlobals)infos().Globals).BAI_NO_INVISIBLE_CHOP == 0
                || (!isHiddenFrom() || pTile.isFriendly(getTeam(), getTribe())));
        }
/*####### Better Old World AI - Base DLL #######
  ### No chopping with invisible units   END ###
  ##############################################*/

/*####### Better Old World AI - Base DLL #######
  ### No tile buying with invisible units START#
  ##############################################*/
        //lines 13684-13710
        public override bool canBuyTile(Tile pTile, City pCity, YieldType eYield, Player pActingPlayer, bool bTestEnabled = true)
        {
            return base.canBuyTile(pTile, pCity, eYield, pActingPlayer, bTestEnabled) && (((BetterAIInfoGlobals)infos().Globals).BAI_NO_INVISIBLE_BUY == 0
                || (!isHiddenFrom() || pTile.isFriendly(getTeam(), getTribe())));
        }
/*####### Better Old World AI - Base DLL #######
  ### No tile buying with invisible units END ##
  ##############################################*/

    }
}
