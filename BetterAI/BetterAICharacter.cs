using System;
using System.Reflection;
using System.Xml;
using System.Collections.Generic;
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
using static TenCrowns.ClientCore.ClientUI;
using static BetterAI.BetterAIInfos;
using System.Runtime.Remoting.Messaging;

namespace BetterAI
{
    public class BetterAICharacter : Character
    {


/*####### Better Old World AI - Base DLL #######
  ### Cognomen Progress                START ###
  ##############################################*/
        //this is all invisible to ClientUI
        //public override void readGameXML(XmlNode pNode)
        //{
        //    base.readGameXML(pNode);
        //
        //    if (isLeader())
        //    {
        //        (player() as BetterAIPlayer)?.initCognomenProgress();
        //    }
        //}
/*####### Better Old World AI - Base DLL #######
  ### Cognomen Progress                  END ###
  ##############################################*/

        //lines 2928-2936
        public override TextVariable getAgeTextVariable()
        {
            //UnityEngine.Debug.Log("Character.getAgeTextVariable");
            if (isAgeless())
            {
                return HelpText.TEXTVAR_TYPE("TEXT_UI_CHARACTER_AGELESS");
            }

/*####### Better Old World AI - Base DLL #######
  ### Better TurnsLeftEstimate         START ###
  ##############################################*/
            if (isAlive())
            {
                if (player()?.AI is BetterAIPlayer.BetterAIPlayerAI pPlayerAI) //null-check + assignment + cast
                {
                    int iMaxAgeX10 = (10 * getAge()) + pPlayerAI.getTurnsLeftEstimateX10(this, bGeneral: false, bJob: false);
                    TextVariable maxAge = HelpText.buildValueTextVariable(iMaxAgeX10, 10, false);
                    TextVariable currentAge = HelpText.TEXTVAR_TYPE("TEXT_HELPTEXT_CHARACTER_HELP_AGE", getAge());
                    return HelpText.TEXTVAR_TYPE("TEXT_HELPTEXT_CONCAT_ENCLOSED_PARENTHESIS", currentAge, maxAge);
                }
            }
/*####### Better Old World AI - Base DLL #######
  ### Better TurnsLeftEstimate           END ###
  ##############################################*/

            return HelpText.TEXTVAR_TYPE("TEXT_HELPTEXT_CHARACTER_HELP_AGE", getAge());
        }

/*####### Better Old World AI - Base DLL #######
  ### Cognomen Progress                START ###
  ##############################################*/
        //this is all invisible to ClientUI
        //lines 4913-4969
        //public override void updateCognomen(bool bDisplayPopup = true)
        //{
        //    base.updateCognomen(bDisplayPopup);
        //
        //    Debug.Log("Cognomen Progress: Character.updateCognomen");
        //    (player() as BetterAIPlayer)?.initCognomenProgress();
        //}
/*####### Better Old World AI - Base DLL #######
  ### Cognomen Progress                  END ###
  ##############################################*/

        //lines 4427-4438
        public override int getLegitimacy(int iIndex, int iNumLeaders)
        {
            //UnityEngine.Debug.Log("Character.getLegitimacy");
            if (hasCognomen() && hasPlayer() && isOrWasLeader())
            {
                if (iIndex != -1)
                {
/*####### Better Old World AI - Base DLL #######
  ### Time-based cognomen legitimacy decaySTART#
  ##############################################*/
                    if (((BetterAIInfoGlobals)infos().Globals).BAI_ASSUMED_AVERAGE_REIGN_TURNS == 0 && ((BetterAIInfoGlobals)infos().Globals).BAI_EXTRA_LEGITIMACY_DECAY_TURNS_PER_LEADER == 0)
                    {
                        return (cognomen().miLegitimacy / Math.Max(1, iNumLeaders - iIndex)); //normal legitimacy based on number of leaders since then
                    }
                    else
                    {
                        if (isLeader())
                        {
                            return cognomen().miLegitimacy;
                        }
                        else
                        {
                            int iAssumedAverageReignTurns = ((BetterAIInfoGlobals)infos().Globals).BAI_ASSUMED_AVERAGE_REIGN_TURNS;
                            int iExtraDecayTurnsPerLeader = ((BetterAIInfoGlobals)infos().Globals).BAI_EXTRA_LEGITIMACY_DECAY_TURNS_PER_LEADER;
                            int iEndOfReignTurn = (isAbdicated() ? getAbdicateTurn() : (isDead() ? getDeathTurn() : 0));
                            int iTurnsSinceEnd = game().getTurn() - iEndOfReignTurn;
                            int iExtraDecay = iExtraDecayTurnsPerLeader * Math.Max(1, iNumLeaders - iIndex + ((!isLeader() && isOrWasRegent()) ? ((BetterAIInfoGlobals)infos().Globals).BAI_PROPER_REGENT_LEGITIMACY_DECAY : 0));
                            int iTotalDecayTurns = Math.Max(iAssumedAverageReignTurns, iTurnsSinceEnd + iExtraDecay);
                            return ((cognomen().miLegitimacy * iAssumedAverageReignTurns) / (iAssumedAverageReignTurns + iTotalDecayTurns));
                        }
                    }
/*####### Better Old World AI - Base DLL #######
  ### Time-based cognomen legitimacy decay END #
  ##############################################*/
                }
            }
            return 0;
        }

/*####### Better Old World AI - Base DLL #######
  ### Alternative GV bonuses           START ###
  ##############################################*/

        //lines 5982-5993
        public override bool resetTraitEffectPlayer(TraitType eTrait, int iChange, bool bCheckVictory)
        {
            //UnityEngine.Debug.Log("Character.resetTraitEffectPlayer");
            bool bDoVictoryCheck = base.resetTraitEffectPlayer(eTrait, iChange, bCheckVictory: bCheckVictory);
            if (isJob())
            {
                EffectPlayerType eEffectPlayer = ((BetterAIInfoTrait)(infos().trait(eTrait))).maeJobEffectPlayer[getJob()];

                if (eEffectPlayer != EffectPlayerType.NONE)
                {
                    bDoVictoryCheck |= player().changeEffectPlayerCount(eEffectPlayer, iChange, bCheckVictory);
                }
            }

            if (((BetterAIInfoTrait)(infos().trait(eTrait))).bAnyTraitEffectPlayer)
            {
                foreach (TraitType eLoopTrait in getTraits())
                {
                    if (eTrait != eLoopTrait)
                    {
                        EffectPlayerType eEffectPlayer = ((BetterAIInfoTrait)(infos().trait(eTrait))).maeTraitEffectPlayer[eLoopTrait];
                        if (eEffectPlayer != EffectPlayerType.NONE)
                        {
                            bDoVictoryCheck |= player().changeEffectPlayerCount(eEffectPlayer, iChange, bCheckVictory);
                        }

                        eEffectPlayer = ((BetterAIInfoTrait)(infos().trait(eLoopTrait))).maeTraitEffectPlayer[eTrait];
                        if (eEffectPlayer != EffectPlayerType.NONE)
                        {
                            bDoVictoryCheck |= player().changeEffectPlayerCount(eEffectPlayer, iChange, bCheckVictory);
                        }
                    }
                }
            }

            return bDoVictoryCheck;
        }

        public virtual void resetJobTraitEffectPlayer(JobType eJob, int iChange)
        {
            //UnityEngine.Debug.Log("Character.resetJobTraitEffectPlayer");
            bool bCheckVictory = false;

            foreach (TraitType eLoopTrait in getTraits())
            {
                EffectPlayerType eEffectPlayer = ((BetterAIInfoTrait)infos().trait(eLoopTrait)).maeJobEffectPlayer[eJob];
                if (eEffectPlayer != EffectPlayerType.NONE)
                {
                    bCheckVictory |= player().changeEffectPlayerCount(eEffectPlayer, iChange, bCheckVictory: false);
                }
            }

            if (bCheckVictory)
            {
                game().doVictory();
            }

        }
/*####### Better Old World AI - Base DLL #######
  ### Alternative GV bonuses             END ###
  ##############################################*/


        //lines 7677-7701
        public override void generateRatingsCourtier(CourtierType eCourtier)
        {
            //UnityEngine.Debug.Log("Character.generateRatingsCourtier");
            BetterAIInfoCourtier pCourtierInfo = ((BetterAIInfoCourtier)infos().courtier(eCourtier));
/*####### Better Old World AI - Base DLL #######
  ### Additional fields for Courtiers  START ###
  ##############################################*/
            //forced Traits
            if (pCourtierInfo.maeAdjectives.Count > 0)
            {
                foreach (TraitType eLoopTrait in pCourtierInfo.maeAdjectives)
                {
                    addTrait(eLoopTrait);
                }
            }
            //Regligion: State Religion
            if (pCourtierInfo.mbStateReligion)
            {
                Player pPlayer = player();
                if (pPlayer != null)
                {
                    ReligionType eReligion = pPlayer.getStateReligion();
                    if (eReligion != ReligionType.NONE)
                    {
                        setReligion(eReligion);
                    }
                }
            }
/*####### Better Old World AI - Base DLL #######
  ### Additional fields for Courtiers    END ###
  ##############################################*/
            base.generateRatingsCourtier(eCourtier);
        }

        public override void doUpgradeEvent()
        {
            //UnityEngine.Debug.Log("Character.doUpgradeEvent");
            if (!hasPlayer())
            {
                return;
            }
            if (!(player().doEventTrigger(infos().Globals.UPGRADE_CHARACTER_EVENTTRIGGER, pTriggerSubject: this)))
            {
                using (var ratingsListScoped = CollectionCache.GetListScoped<RatingType>())
                using (var traitListScoped = CollectionCache.GetListScoped<TraitType>())
                {
                    List<RatingType> aeRatings = ratingsListScoped.Value;
                    List<TraitType> aeTraits = traitListScoped.Value;

                    int iBestIndependentTraitValue = -1;
                    TraitType eIndependentTrait = TraitType.NONE;

                    for (TraitType eLoopTrait = 0; eLoopTrait < infos().traitsNum(); eLoopTrait++)
                    {
                        if (isValidUpgradeTrait(eLoopTrait, bGeneral: false, bExplorer: false,bGovernor: false))
                        {
                            if ((isUnitGeneral() || isUnitExplorer() || isCityGovernor()) && isValidUpgradeTrait(eLoopTrait, isUnitGeneral(), isUnitExplorer(), isCityGovernor()))
                            {
                                aeTraits.Add(eLoopTrait);
                            }
                            else if (isLeaderOrHeir())
                            {
                                int iValue = game().randomNext(1000);
                                if (iValue > iBestIndependentTraitValue)
                                {
                                    iBestIndependentTraitValue = iValue;
                                    eIndependentTrait = eLoopTrait;
                                }
                            }
                        }
                    }
                    aeTraits.Shuffle(nextRandomSeed());

/*####### Better Old World AI - Base DLL #######
  ### Min Ratings Options on upgrade   START ###
  ##############################################*/
                    //int iExtraTraits = aeTraits.Count - infos().Globals.UPGRADES_AVAILABLE;
                    int iExtraTraits = aeTraits.Count - infos().Globals.UPGRADES_AVAILABLE + ((BetterAIInfoGlobals)infos().Globals).BAI_MIN_UPGRADE_RATINGS_OPTIONS;
                    if (iExtraTraits > 0)
                    {
                        aeTraits.RemoveRange(0, iExtraTraits);
                    }
                    //else if (iExtraTraits < 0)
                    if (aeTraits.Count < infos().Globals.UPGRADES_AVAILABLE)
/*####### Better Old World AI - Base DLL #######
  ### Min Ratings Options on upgrade     END ###
  ##############################################*/
                    {
                        for (RatingType eRating = 0; eRating < infos().ratingsNum(); ++eRating)
                        {
                            aeRatings.Add(eRating);
                        }
                        aeRatings.Shuffle(nextRandomSeed());

                        int iExtraRatings = aeRatings.Count + aeTraits.Count - infos().Globals.UPGRADES_AVAILABLE;
                        if (iExtraRatings > 0)
                        {
                            aeRatings.RemoveRange(0, iExtraRatings);
                        }
                    }

                    if (eIndependentTrait != TraitType.NONE)
                    {
                        aeTraits.Add(eIndependentTrait);
                    }

                    if (aeTraits.Count + aeRatings.Count > 0)
                    {
                        UpgradeCharacterDecision pDecision = new UpgradeCharacterDecision(player().nextDecisionID(), infos(), getID(), !(player().isProcessingTurn()));
                        for (int i = 0; i < aeTraits.Count; ++i)
                        {
                            pDecision.setTrait(i, aeTraits[i]);
                        }
                        for (int i = 0; i < aeRatings.Count; ++i)
                        {
                            pDecision.setRating(aeTraits.Count + i, aeRatings[i]);
                        }
                        player().pushDecisionDataNext(pDecision);
                    }
                }
            }
        }

        //damn protection levels again
        public virtual bool getTraitValid(TraitType eTrait)
        {
            //UnityEngine.Debug.Log("Character.getTraitValid");
            return base.isTraitValid(eTrait, TraitType.NONE);
        }

    }
}
