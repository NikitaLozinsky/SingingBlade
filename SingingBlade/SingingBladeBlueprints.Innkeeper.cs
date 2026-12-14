using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.EventConditionActionSystem.Conditions;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.Alignments;

namespace SingingBlade
{
    // Ветка слуха о безымянном поющем артефакте у трактирщика Бургаза
    // в таверне «Не повезло» (Нижний город Алушиньярры, Карточка 15).
    // Длинные реплики разбиты на короткие блоки через Continue («Продолжить»).
    public static partial class SingingBladeBlueprints
    {
        private const int InnkeeperRumorPriceGold = 500;

        private static void CreateInnkeeperDialogue()
        {
            var hubReturn = new[] { Guids.BadLuckInnkeeperMainAnswersList };

            // 1. Четыре ответные реплики Бургаза на реакцию игрока (каждая возвращает в главный хаб).
            var cueReplyThanks = BuildInnkeeperCue(
                Guids.InnkeeperCueReplyThanksGuid,
                "SingingBladeInnkeeperCueReplyThanks",
                L.InnkeeperCueReplyThanks,
                hubReturn);

            var cueReplyThatsIt = BuildInnkeeperCue(
                Guids.InnkeeperCueReplyThatsItGuid,
                "SingingBladeInnkeeperCueReplyThatsIt",
                L.InnkeeperCueReplyThatsIt,
                hubReturn);

            var cueReplyShitty = BuildInnkeeperCue(
                Guids.InnkeeperCueReplyShittyGuid,
                "SingingBladeInnkeeperCueReplyShitty",
                L.InnkeeperCueReplyShitty,
                hubReturn);

            var cueReplyRefund = BuildInnkeeperCue(
                Guids.InnkeeperCueReplyRefundGuid,
                "SingingBladeInnkeeperCueReplyRefund",
                L.InnkeeperCueReplyRefund,
                hubReturn);

            // 2. Четыре варианта реакции игрока после прослушивания «сведений».
            var answerReplyThanks = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerReplyThanksGuid,
                "SingingBladeInnkeeperAnswerReplyThanks",
                L.InnkeeperAnswerReplyThanks,
                Guids.InnkeeperCueReplyThanksGuid);

            var answerReplyThatsIt = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerReplyThatsItGuid,
                "SingingBladeInnkeeperAnswerReplyThatsIt",
                L.InnkeeperAnswerReplyThatsIt,
                Guids.InnkeeperCueReplyThatsItGuid);

            var answerReplyShitty = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerReplyShittyGuid,
                "SingingBladeInnkeeperAnswerReplyShitty",
                L.InnkeeperAnswerReplyShitty,
                Guids.InnkeeperCueReplyShittyGuid);

            var answerReplyRefund = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerReplyRefundGuid,
                "SingingBladeInnkeeperAnswerReplyRefund",
                L.InnkeeperAnswerReplyRefund,
                Guids.InnkeeperCueReplyRefundGuid);

            // 3. Основная реплика слуха (2 блока через «Продолжить»):
            // 1-й блок списывает 500 золотых при показе (штатный паттерн InnKeeper_mainDialogue).
            var takeGoldAction = new RemoveItemFromPlayer
            {
                Money = true,
                RemoveAll = false,
                Quantity = InnkeeperRumorPriceGold,
                Percentage = 0f
            };
            Reflect.Set(takeGoldAction, "m_Silent", false);

            var cueRumorPart2 = BuildInnkeeperCue(
                Guids.InnkeeperCueRumorPart2Guid,
                "SingingBladeInnkeeperCueRumorPart2",
                L.InnkeeperCueRumorPart2,
                new[]
                {
                    Guids.InnkeeperAnswerReplyThanksGuid,
                    Guids.InnkeeperAnswerReplyThatsItGuid,
                    Guids.InnkeeperAnswerReplyShittyGuid,
                    Guids.InnkeeperAnswerReplyRefundGuid
                });

            var cueRumor = BuildInnkeeperCue(
                Guids.InnkeeperCueRumorGuid,
                "SingingBladeInnkeeperCueRumor",
                L.InnkeeperCueRumor,
                answerGuids: null,
                onShowAction: takeGoldAction,
                continueCueGuids: new[] { Guids.InnkeeperCueRumorPart2Guid });

            // 4. Реплика при отказе платить — возвращает в главный хаб; игрок сможет вернуться позже.
            var cueDecline = BuildInnkeeperCue(
                Guids.InnkeeperCueDeclineGuid,
                "SingingBladeInnkeeperCueDecline",
                L.InnkeeperCueDecline,
                hubReturn);

            // 5. Варианты оплаты / отказа.
            // Условие по золоту кладём в SelectConditions, чтобы пункт был виден всегда,
            // но при нехватке золота штатно отображался недоступным (а не пропадал молча).
            var hasEnoughGold = new ItemsEnough
            {
                Money = true,
                Quantity = InnkeeperRumorPriceGold,
                Not = false
            };

            var answerPay = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerPayGuid,
                "SingingBladeInnkeeperAnswerPay",
                L.InnkeeperAnswerPay,
                Guids.InnkeeperCueRumorGuid,
                selectCondition: hasEnoughGold);

            var answerDecline = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerDeclineGuid,
                "SingingBladeInnkeeperAnswerDecline",
                L.InnkeeperAnswerDecline,
                Guids.InnkeeperCueDeclineGuid);

            // 6. Вступительная реплика Бургаза (2 блока через «Продолжить»):
            // завуалированная сделка — игрок «покупает 5 кружек выпивки по оверпрайсу»,
            // а слух якобы идёт бесплатной болтовнёй за стойкой.
            var cueOfferPart2 = BuildInnkeeperCue(
                Guids.InnkeeperCueOfferPart2Guid,
                "SingingBladeInnkeeperCueOfferPart2",
                L.InnkeeperCueOfferPart2,
                new[]
                {
                    Guids.InnkeeperAnswerPayGuid,
                    Guids.InnkeeperAnswerDeclineGuid
                });

            var cueOffer = BuildInnkeeperCue(
                Guids.InnkeeperCueOfferGuid,
                "SingingBladeInnkeeperCueOffer",
                L.InnkeeperCueOffer,
                answerGuids: null,
                continueCueGuids: new[] { Guids.InnkeeperCueOfferPart2Guid });

            // 7. Входной пункт в главном меню Бургаза.
            // Показывается, пока игрок НЕ выслушал слух (CueSeen с Not = true, глобально в сейве).
            var rumorNotBoughtYet = new CueSeen
            {
                Not = true,
                CurrentDialog = false
            };
            Reflect.Set(rumorNotBoughtYet, "m_Cue", Reflect.Ref<BlueprintCueBaseReference>(Guids.InnkeeperCueRumorGuid));

            var answerAskRumor = BuildInnkeeperAnswer(
                Guids.InnkeeperAnswerAskRumorGuid,
                "SingingBladeInnkeeperAnswerAskRumor",
                L.InnkeeperAnswerAskRumor,
                Guids.InnkeeperCueOfferGuid,
                showCondition: rumorNotBoughtYet);

            Register(cueReplyThanks);
            Register(cueReplyThatsIt);
            Register(cueReplyShitty);
            Register(cueReplyRefund);
            Register(answerReplyThanks);
            Register(answerReplyThatsIt);
            Register(answerReplyShitty);
            Register(answerReplyRefund);
            Register(cueRumor);
            Register(cueRumorPart2);
            Register(cueDecline);
            Register(answerPay);
            Register(answerDecline);
            Register(cueOffer);
            Register(cueOfferPart2);
            Register(answerAskRumor);

            InjectIntoBadLuckInnkeeperHub();
        }

        private static void InjectIntoBadLuckInnkeeperHub()
        {
            var hubList = ResourcesLibrary.TryGetBlueprint<BlueprintAnswersList>(Guids.BadLuckInnkeeperMainAnswersList);
            if (hubList == null)
            {
                Main.Log("[Innkeeper] Bad Luck Tavern main AnswersList not found: " + Guids.BadLuckInnkeeperMainAnswersList);
                return;
            }

            if (hubList.Answers == null)
            {
                hubList.Answers = new List<BlueprintAnswerBaseReference>();
            }

            var askGuid = BlueprintGuid.Parse(Guids.InnkeeperAnswerAskRumorGuid);
            for (var i = 0; i < hubList.Answers.Count; i++)
            {
                var existing = hubList.Answers[i];
                if (existing != null && existing.Guid == askGuid)
                {
                    return;
                }
            }

            // Вставляем наш вопрос перед «Покажи свой товар» / «Мне нужна комната» / «Я ухожу».
            var tradeGuid = BlueprintGuid.Parse(Guids.BadLuckInnkeeperTradeAnswer);
            var insertIndex = Math.Max(0, hubList.Answers.Count - 1);
            for (var i = 0; i < hubList.Answers.Count; i++)
            {
                var existing = hubList.Answers[i];
                if (existing != null && existing.Guid == tradeGuid)
                {
                    insertIndex = i;
                    break;
                }
            }

            hubList.Answers.Insert(insertIndex, Reflect.Ref<BlueprintAnswerBaseReference>(Guids.InnkeeperAnswerAskRumorGuid));
            SingingBladeTelemetry.InnkeeperHookOk = true;
            Main.Log("[Innkeeper] Injected artifact rumor answer into Bad Luck Tavern hub at index " + insertIndex);
        }

        private static BlueprintCue BuildInnkeeperCue(
            string guid,
            string name,
            string textKey,
            string[] answerGuids,
            GameAction onShowAction = null,
            string[] continueCueGuids = null)
        {
            var continueCues = new List<BlueprintCueBaseReference>();
            if (continueCueGuids != null)
            {
                foreach (var cGuid in continueCueGuids)
                {
                    continueCues.Add(Reflect.Ref<BlueprintCueBaseReference>(cGuid));
                }
            }

            var cue = new BlueprintCue
            {
                Text = SingingBladeLocalization.CreateString(textKey),
                Experience = DialogExperience.NoExperience,
                Speaker = new DialogSpeaker
                {
                    NoSpeaker = false,
                    MoveCamera = true
                },
                TurnSpeaker = true,
                Conditions = EmptyConditions(),
                OnShow = onShowAction != null
                    ? new ActionList { Actions = new[] { onShowAction } }
                    : EmptyActions(),
                OnStop = EmptyActions(),
                AlignmentShift = new AlignmentShift { Description = new LocalizedString() },
                Answers = new List<BlueprintAnswerBaseReference>(),
                Continue = new CueSelection { Cues = continueCues, Strategy = Strategy.First }
            };
            cue.AssetGuid = BlueprintGuid.Parse(guid);
            cue.name = name;

            if (onShowAction != null)
            {
                onShowAction.name = "$" + onShowAction.GetType().Name + "$" + name + "$0";
                cue.AddToElementsList(onShowAction);
            }

            if (answerGuids != null)
            {
                foreach (var aGuid in answerGuids)
                {
                    cue.Answers.Add(Reflect.Ref<BlueprintAnswerBaseReference>(aGuid));
                }
            }

            return cue;
        }

        private static BlueprintAnswer BuildInnkeeperAnswer(
            string guid,
            string name,
            string textKey,
            string nextCueGuid,
            Condition showCondition = null,
            Condition selectCondition = null)
        {
            var nextCues = new List<BlueprintCueBaseReference>();
            if (!string.IsNullOrEmpty(nextCueGuid))
            {
                nextCues.Add(Reflect.Ref<BlueprintCueBaseReference>(nextCueGuid));
            }

            var answer = new BlueprintAnswer
            {
                Text = SingingBladeLocalization.CreateString(textKey),
                NextCue = new CueSelection { Cues = nextCues, Strategy = Strategy.First },
                ShowOnce = false,
                ShowOnceCurrentDialog = false,
                ShowCheck = new ShowCheck { Type = StatType.Unknown, DC = 0 },
                Experience = DialogExperience.NoExperience,
                CharacterSelection = new CharacterSelection
                {
                    SelectionType = CharacterSelection.Type.Clear,
                    ComparisonStats = new StatType[0]
                },
                ShowConditions = showCondition != null
                    ? new ConditionsChecker { Operation = Operation.And, Conditions = new[] { showCondition } }
                    : EmptyConditions(),
                SelectConditions = selectCondition != null
                    ? new ConditionsChecker { Operation = Operation.And, Conditions = new[] { selectCondition } }
                    : EmptyConditions(),
                RequireValidCue = false,
                AddToHistory = true,
                OnSelect = EmptyActions(),
                FakeChecks = new CheckData[0],
                AlignmentShift = new AlignmentShift { Description = new LocalizedString() },
                MythicRequirement = Mythic.None
            };
            answer.AssetGuid = BlueprintGuid.Parse(guid);
            answer.name = name;

            if (showCondition != null)
            {
                showCondition.name = "$" + showCondition.GetType().Name + "$" + name + "$show0";
                answer.AddToElementsList(showCondition);
            }

            if (selectCondition != null)
            {
                selectCondition.name = "$" + selectCondition.GetType().Name + "$" + name + "$select0";
                answer.AddToElementsList(selectCondition);
            }

            return answer;
        }
    }
}
