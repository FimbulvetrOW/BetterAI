using System;
using System.Collections.Generic;
using UnityEngine;
using TenCrowns.ClientCore;
using TenCrowns.GameCore;
using TenCrowns.GameCore.Text;
using static TenCrowns.GameCore.Text.TextExtensions;
using Mohawk.SystemCore;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Threading.Tasks;
using System.Xml;
using Random = Mohawk.SystemCore.Random;
using BinaryReader = Mohawk.SystemCore.BinaryReader;
using BinaryWriter = Mohawk.SystemCore.BinaryWriter;
using System.Linq;

namespace BetterAI
{
    public class BetterAIGame : Game
    {
        public BetterAIGame(ModSettings pModSettings, IApplication pApp, bool bShowGame) : base(pModSettings, pApp, bShowGame)
        {
        }

        public virtual CultureType getHighestWonderCulture(BetterAIPlayer pPlayer, bool bIncludeHolyCityValid = false)
        {
            //UnityEngine.Debug.Log("Game.getHighestWonderCulture");
            CultureType eHighestWonderCulture = infos().Globals.CITY_START_CULTURE;

            if (pPlayer == null)
            {
                for (PlayerType eLoopPlayer = 0; eLoopPlayer < getNumPlayers(); eLoopPlayer++)
                {
                    BetterAIPlayer pLoopPlayer = (BetterAIPlayer)player(eLoopPlayer);
                    if (pLoopPlayer.isAlive())
                    {
                        CultureType eHighestPlayerWonderCulture = getHighestWonderCulture(pLoopPlayer);
                        if (infos().Helpers.isCultureHigher(eHighestPlayerWonderCulture, eHighestWonderCulture))
                        {
                            eHighestWonderCulture = eHighestPlayerWonderCulture;
                        }
                    }
                }
            }
            else
            {
                for (ImprovementType eLoopImprovement = 0; eLoopImprovement < infos().improvementsNum(); eLoopImprovement++)
                {
                    BetterAIInfoImprovement pLoopImprovementInfo = (BetterAIInfoImprovement)infos().improvement(eLoopImprovement);
                    CultureType eCulturePrereq = pLoopImprovementInfo.meCulturePrereq;
                    if (pLoopImprovementInfo.mbWonder && (bIncludeHolyCityValid || !pLoopImprovementInfo.mbHolyCityValid)
                        && eCulturePrereq != CultureType.NONE && infos().Helpers.isCultureHigher(eCulturePrereq, eHighestWonderCulture))
                    {
                        if (pPlayer.canStartImprovement(eLoopImprovement, pCity: null, bTestTech: false, bForceImprovement: false, bTestLaws: false, bTestEffect: false, bTestTerritory: false))
                        {
                            eHighestWonderCulture = eCulturePrereq;
                        }
                    }

                }
            }

            return eHighestWonderCulture;
        }

/*####### Better Old World AI - Base DLL #######
  ### Better bounce tile search        START ###
  ##############################################*/
        //restored old version of this method with Predicate
        //lines 9232-9359
        public virtual Tile findUnitTileNearby(UnitType eUnit, Tile pTile, PlayerType ePlayer, TribeType eTribe, TeamType eTeamAvoid, bool bTestTile, bool bSpecialTile, int iRequiresArea, City pRequiresCity, Predicate<Tile> predicate = null, Tile pAvoidTile = null, Unit pIgnoreUnit = null)
        {
            //UnityEngine.Debug.Log("Game.findUnitTileNearby");
            TeamType eTeam = getPlayerTeam(ePlayer);
            bool bPredicateTrue = predicate?.Invoke(pTile) ?? false;

            using (var improvementsScoped = CollectionCache.GetListScoped<ImprovementType>())
            {
                List<ImprovementType> aeImprovements = improvementsScoped.Value;
                infos().Helpers.getUnitSpawnImprovements(eUnit, aeImprovements);


                int compareTiles(int iTile1, int iTile2)
                {
                    Tile pTile1 = tile(iTile1);
                    Tile pTile2 = tile(iTile2);

                    if (pTile.isWater())
                    {
                        bool bSameWater1 = pTile1.isWater() && pTile1.getArea() == pTile.getArea();
                        bool bSameWater2 = pTile2.isWater() && pTile2.getArea() == pTile.getArea();
                        if (bSameWater1 != bSameWater2)
                        {
                            return bSameWater1 ? -1 : 1;
                        }
                    }
                    else
                    {
                        bool bSameLandSection1 = pTile1.getLandSection() == pTile.getLandSection();
                        bool bSameLandSection2 = pTile2.getLandSection() == pTile.getLandSection();
                        if (bSameLandSection1 != bSameLandSection2)
                        {
                            return bSameLandSection1 ? -1 : 1;
                        }
                    }

                    bool bSamePlayer1 = pTile1.getOwner() == ePlayer;
                    bool bSamePlayer2 = pTile2.getOwner() == ePlayer;
                    if (bSamePlayer1 != bSamePlayer2)
                    {
                        return bSamePlayer1 ? -1 : 1;
                    }

                    bool bSameTeam1 = pTile1.getTeam() == eTeam;
                    bool bSameTeam2 = pTile2.getTeam() == eTeam;
                    if (bSameTeam1 != bSameTeam2)
                    {
                        return bSameTeam1 ? -1 : 1;
                    }

                    if (ePlayer != PlayerType.NONE)
                    {
                        bool bPathToCity1 = player(ePlayer).hasPathToCity(pTile1);
                        bool bPathToCity2 = player(ePlayer).hasPathToCity(pTile2);
                        if (bPathToCity1 != bPathToCity2)
                        {
                            return bPathToCity1 ? -1 : 1;
                        }
                    }

                    bool bAdjacentHostile1 = pTile1.adjacentToHostileUnit(eTeam, eTribe, eTeam);
                    bool bAdjacentHostile2 = pTile2.adjacentToHostileUnit(eTeam, eTribe, eTeam);
                    if (bAdjacentHostile1 != bAdjacentHostile2)
                    {
                        return bAdjacentHostile2 ? -1 : 1;
                    }

                    bool bDamageTile1 = pTile1.terrain().miUnitDamage > 0;
                    bool bDamageTile2 = pTile2.terrain().miUnitDamage > 0;
                    if (bDamageTile1 != bDamageTile2)
                    {
                        return bDamageTile2 ? -1 : 1;
                    }

                    bool bVacantVisible1 = !pTile1.hasNotHiddenUnit(eTeam);
                    bool bVacantVisible2 = !pTile2.hasNotHiddenUnit(eTeam);
                    if (bVacantVisible1 != bVacantVisible2)
                    {
                        return bVacantVisible1 ? -1 : 1;
                    }

                    bool bVacant1 = !pTile1.hasUnit();
                    bool bVacant2 = !pTile2.hasUnit();
                    if (bVacant1 != bVacant2)
                    {
                        return bVacant1 ? -1 : 1;
                    }

                    return pTile1.getID().CompareTo(pTile2.getID());
                }
                bool isValidTile(Tile pLoopTile, bool bEnforceVacant)
                {
                    if (pLoopTile == pAvoidTile)
                    {
                        return false;
                    }
                    if (bEnforceVacant && pLoopTile.hasUnit())
                    {
                        return false;
                    }
                    if (!pLoopTile.canPlaceUnit(eUnit, ePlayer, eTribe, eTeamAvoid, pTile, aeImprovements, iRequiresArea, pRequiresCity, pIgnoreUnit))
                    {
                        return false;
                    }
                    if (bPredicateTrue && !predicate(pLoopTile))
                    {
                        return false;
                    }
                    if (pLoopTile.hasImprovement() && pLoopTile.improvement().mbBonus)
                    {
                        TribeType eSettlementTribe = pLoopTile.getTribeSettlementOrRuins();
                        if (eSettlementTribe == TribeType.NONE || eSettlementTribe != eTribe)
                        {
                            return false;
                        }
                    }
                    return true;
                }

                if (bTestTile)
                {
                    if (pTile.canPlaceUnit(eUnit, ePlayer, eTribe, eTeamAvoid, pTile, aeImprovements, iRequiresArea, pRequiresCity, pIgnoreUnit))
                    {
                        return pTile;
                    }
                }

                //there is no pRequiresHidden in this version if the method
                for (int iRange = 1; iRange < maxDistance(); ++iRange)
                {
                    if (bPredicateTrue)
                    {
                        if (iRange > (infos().unit(eUnit).miMovement * infos().unit(eUnit).miFatigue))
                        {
                            return null;
                        }
                    }

                    using (var tilesScoped = CollectionCache.GetListScoped<int>())
                    {
                        List<int> liTiles = tilesScoped.Value;
                        pTile.getTilesAtDistance(iRange, liTiles);

                        for (int iIndex = liTiles.Count - 1; iIndex >= 0; --iIndex)
                        {
                            if (!isValidTile(tile(liTiles[iIndex]), bEnforceVacant: false))
                            {
                                liTiles.RemoveAt(iIndex);
                            }
                        }

                        if (liTiles.Count > 0)
                        {
                            return tile(liTiles[liTiles.GetMinValueIndex(compareTiles)]);
                        }
                    }
                }
            }

            return null;
        }
/*####### Better Old World AI - Base DLL #######
  ### Better bounce tile search          END ###
  ##############################################*/

        //lines 12234-12274
        public override ReligionType doReligionFound(PlayerType ePlayer, bool bTestPrereq)
        {
            //UnityEngine.Debug.Log("Game.doReligionFound");
/*####### Better Old World AI - Base DLL #######
  ### Respect Preferred Religion       START ###
  ##############################################*/
            int iBestValue = 1000;
/*####### Better Old World AI - Base DLL #######
  ### Respect Preferred Religion         END ###
  ##############################################*/
            ReligionType eBestReligion = ReligionType.NONE;
            City pBestCity = null;

            using var hashSetScope = CollectionCache.GetHashSetScoped<PlayerType>();
            HashSet<PlayerType> tiedPlayers = hashSetScope.Value;

            void checkBestValue(City pLoopCity, ReligionType eLoopReligion)
            {
                int iValue = getReligionCityFoundValue(eLoopReligion, pLoopCity, bTestPrereq);
                if (iValue > iBestValue)
                {
                    eBestReligion = eLoopReligion;
                    iBestValue = iValue;
                    pBestCity = pLoopCity;
                    tiedPlayers.Clear();
                }
                else if (iValue == iBestValue && pBestCity != null)
                {
                    if (pLoopCity.hasPlayer() && pLoopCity.getPlayer() != pBestCity.getPlayer())
                    {
                        tiedPlayers.Add(pLoopCity.getPlayer());
                    }
                }
            }

            using var cityListScope = CollectionCache.GetListScoped<int>();
            List<int> cityList = cityListScope.Value;

            for (ReligionType eLoopReligion = 0; eLoopReligion < infos().religionsNum(); ++eLoopReligion)
            {
                cityList.Clear();
                foreach (City pLoopCity in getCities())
                {
                    if (ePlayer == PlayerType.NONE || ePlayer == pLoopCity.getPlayer())
                    {
                        cityList.Add(pLoopCity.getID());
                    }
                }
                cityList.Shuffle(nextSeed());

                foreach (int iCityID in cityList)
                {
                    checkBestValue(city(iCityID), eLoopReligion);
                }
            }
            if (pBestCity != null)
            {
                pBestCity.foundReligion(eBestReligion, bTestPrereq);
                foreach (PlayerType eLoopPlayer in tiedPlayers)
                {
                    player(eLoopPlayer).doEventTrigger(infos().Globals.RELIGION_FOUNDED_TIE_LOST_EVENTTRIGGER, lTriggerSubjects: new() { pBestCity, eBestReligion });
                }
            }

            return eBestReligion;
        }

        //lines 12275-12297
        public override ReligionType doReligionFoundCity(City pCity, bool bTestPrereq)
        {
            //UnityEngine.Debug.Log("Game.doReligionFoundCity");
/*####### Better Old World AI - Base DLL #######
  ### Respect Preferred Religion       START ###
  ##############################################*/
            int iBestValue = 1000;
/*####### Better Old World AI - Base DLL #######
  ### Respect Preferred Religion         END ###
  ##############################################*/
            ReligionType eBestReligion = ReligionType.NONE;

            for (ReligionType eLoopReligion = 0; eLoopReligion < infos().religionsNum(); ++eLoopReligion)
            {
                int iValue = getReligionCityFoundValue(eLoopReligion, pCity, bTestPrereq);

                if (iValue > iBestValue)
                {
                    eBestReligion = eLoopReligion;
                    iBestValue = iValue;
                }
            }

            if (eBestReligion != ReligionType.NONE)
            {
                pCity.foundReligion(eBestReligion, bTestPrereq);
            }

            return eBestReligion;
        }


        //lines 12073-12117
        protected override int getReligionCityFoundValue(ReligionType eReligion, City pCity, bool bTestPrereq)
        {
            //UnityEngine.Debug.Log("Game.getReligionCityFoundValue");
            int iValue = 0;

            if (!infos().religion(eReligion).mbHidden && isWorldReligion(eReligion) && pCity.canFoundReligion(eReligion, bTestPrereq))
            {
/*####### Better Old World AI - Base DLL #######
  ### Respect Preferred Religion       START ###
  ##############################################*/
                if (!(pCity.isReligionHolyCityAny()))
                {
                    //iValue += 64000;
                    iValue += 128000;
                }

                if (pCity.player().countWorldReligionsWithHolyCities() == 0)
                {
                    //iValue += 32000;
                    iValue += 64000;
                }

                if (!(pCity.isCapital()))
                {
                    //iValue += 16000;
                    iValue += 32000;

                }

                //Dynasty preference > isHuman()
                if (pCity.isHuman())
                {
                    //iValue += 8000;
                    iValue += 1000;
                }


                //if (pTestCity.player().hasDynasty() && pTestCity.player().dynasty().mePreferredReligion == eLoopReligion)
                //{
                //    iValue += 4000;
                //}

                //Dynasty has no preference: +8000
                //Dynasty has preference, Religion is preference: +16000
                //Dynasty has preference, Religion is not preference: +0
                iValue += 8000;
                if (pCity.getPlayer() != PlayerType.NONE && pCity.player().hasDynasty() && pCity.player().dynasty().mePreferredReligion != ReligionType.NONE)
                {
                    if (pCity.player().dynasty().mePreferredReligion == eReligion)
                    {
                        iValue += 8000;
                    }
                    else
                    {
                        iValue -= 8000;
                    }
                }

                if (!bTestPrereq)
                {
                    if (pCity.canFoundReligion(eReligion, true))
                    {
                        //iValue += 2000;
                        iValue += 4000;
                    }
                    else if (canFoundReligion(eReligion, true))
                    {
                        //iValue += 1000;
                        iValue += 2000;
                    }
                }

                iValue += randomNext(1000);
/*####### Better Old World AI - Base DLL #######
  ### Respect Preferred Religion         END ###
  ##############################################*/

            }
            return iValue;
        }

        //to remove later
        public override Player player(PlayerType eIndex)
        {
            try
            {
                return mapPlayers[(int)eIndex];
            }
            catch
            {
                MohawkAssert.Assert(false, "Invalid player index: " + eIndex);
                Debug.Log(System.Environment.StackTrace); //to see what's going on here
                return null;
            }
        }

        //lines 12090-12154
        protected override void postStart()
        {
            //UnityEngine.Debug.Log("Game.postStart");
            base.postStart();

            foreach (BetterAICity pLoopCity in getCities().Cast<BetterAICity>())
            {
                pLoopCity.calculateCityBiome();
            }

        }

        //lines 13155-13176
        public override void doBorderFill()
        {
            //UnityEngine.Debug.Log("Game.doBorderFill");
            base.doBorderFill();
            if (!IsInitializing)
            {
                foreach (BetterAICity pLoopCity in getCities().Cast<BetterAICity>())
                {
                    pLoopCity.updateCityBiome();
                }
            }
        }

        //lines 14408-14431
        public override bool isEffectPlayerValid(EffectPlayerType eEffectPlayer)
        {
            //using var profileScope = new UnityProfileScope("Game.isEffectPlayerValid");

            InfoEffectPlayer effectPlayerInfo = infos().effectPlayer(eEffectPlayer);

            if (effectPlayerInfo.mbRemoveAllVegetation)
            {
                for (VegetationType eLoopVegetation = 0; eLoopVegetation < infos().vegetationNum(); eLoopVegetation++)
                {
                    InfoVegetation vegetationInfo = infos().vegetation(eLoopVegetation);

                    if (vegetationInfo.mbRequiresUnlock)
                    {
                        //this way can fail if more than 1 type of vegetation with mbRequiresUnlock exists 

                        //if (!mapHasVegetation(eLoopVegetation))
                        //{
                        //    return false;
                        //}

                        //better to do it the other way
                        if (mapHasVegetation(eLoopVegetation))
                        {
                            return true;
                        }

                    }
                }
            }

            //return true;
            return false;
        }

    }
}
