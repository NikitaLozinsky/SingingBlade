using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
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
    // Интерактивная ветка Сказителя (StoryTeller_MainDialogue): показать ему «Поющий клинок»
    // и прожить видение от лица пиратского капитана Ирвен (Карточка 16).
    //
    // Построена по каноничной схеме реликвий Сказителя в WotR:
    //  - 3 акта в коротких блоках через Continue («Продолжить»), от первого лица в трансе;
    //  - 2 интерактивные точки выбора по ходу рассказа (уточняющие вопросы скрываются на
    //    время текущего диалога через ShowOnce + ShowOnceCurrentDialog, при повторном
    //    переслушивании снова доступны);
    //  - финальный хаб с вопросом «Что ты видишь в будущем клинка?», особой репликой
    //    мифического пути [Азата] и возвратом в подменю реликвий AnswersList_0038.
    public static partial class SingingBladeBlueprints
    {
        private static void CreateStorytellerDialogue()
        {
            var relicsReturn = new[] { Guids.StorytellerRelicsAnswersList };

            var hub1Answers = new[]
            {
                Guids.StorytellerAns1DealGuid,
                Guids.StorytellerAns1MeetGuid,
                Guids.StorytellerAns1NextGuid
            };

            var hub2Answers = new[]
            {
                Guids.StorytellerAns2WhyGuid,
                Guids.StorytellerAns2DoorGuid,
                Guids.StorytellerAns2NextGuid
            };

            var finalHubAnswers = new[]
            {
                Guids.StorytellerAnsFinalFutureGuid,
                Guids.StorytellerAnsFinalAzataGuid,
                Guids.StorytellerAnsFinalThanksGuid
            };

            // --- Финальные реплики после выхода из транса ---
            var cueFinalThanks = BuildInnkeeperCue(
                Guids.StorytellerCueFinalThanksGuid,
                "SingingBladeStorytellerCueFinalThanks",
                L.StorytellerCueFinalThanks,
                answerGuids: relicsReturn);

            var cueFinalAzata = BuildInnkeeperCue(
                Guids.StorytellerCueFinalAzataGuid,
                "SingingBladeStorytellerCueFinalAzata",
                L.StorytellerCueFinalAzata,
                answerGuids: finalHubAnswers);

            var cueFinalFuture2 = BuildInnkeeperCue(
                Guids.StorytellerCueFinalFuture2Guid,
                "SingingBladeStorytellerCueFinalFuture2",
                L.StorytellerCueFinalFuture2,
                answerGuids: finalHubAnswers);

            var cueFinalFuture1 = BuildInnkeeperCue(
                Guids.StorytellerCueFinalFuture1Guid,
                "SingingBladeStorytellerCueFinalFuture1",
                L.StorytellerCueFinalFuture1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueFinalFuture2Guid });

            var ansFinalFuture = BuildStorytellerAnswer(
                Guids.StorytellerAnsFinalFutureGuid,
                "SingingBladeStorytellerAnsFinalFuture",
                L.StorytellerAnsFinalFuture,
                Guids.StorytellerCueFinalFuture1Guid,
                showOnceThisDialog: true);

            var ansFinalAzata = BuildStorytellerAnswer(
                Guids.StorytellerAnsFinalAzataGuid,
                "SingingBladeStorytellerAnsFinalAzata",
                L.StorytellerAnsFinalAzata,
                Guids.StorytellerCueFinalAzataGuid,
                showOnceThisDialog: true,
                mythic: Mythic.PlayerIsAzata);

            var ansFinalThanks = BuildStorytellerAnswer(
                Guids.StorytellerAnsFinalThanksGuid,
                "SingingBladeStorytellerAnsFinalThanks",
                L.StorytellerAnsFinalThanks,
                Guids.StorytellerCueFinalThanksGuid,
                showOnceThisDialog: false);

            // --- Акт III: Чёрный берег Ишиара, последняя песня и выход из транса ---
            var cueAct3Exit = BuildInnkeeperCue(
                Guids.StorytellerCueAct3ExitGuid,
                "SingingBladeStorytellerCueAct3Exit",
                L.StorytellerCueAct3Exit,
                answerGuids: finalHubAnswers);

            var cueAct3_4 = BuildInnkeeperCue(
                Guids.StorytellerCueAct3_4Guid,
                "SingingBladeStorytellerCueAct3_4",
                L.StorytellerCueAct3_4,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueAct3ExitGuid });

            var cueAct3_3 = BuildInnkeeperCue(
                Guids.StorytellerCueAct3_3Guid,
                "SingingBladeStorytellerCueAct3_3",
                L.StorytellerCueAct3_3,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueAct3_4Guid });

            var cueAct3_2 = BuildInnkeeperCue(
                Guids.StorytellerCueAct3_2Guid,
                "SingingBladeStorytellerCueAct3_2",
                L.StorytellerCueAct3_2,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueAct3_3Guid });

            var cueAct3_1 = BuildInnkeeperCue(
                Guids.StorytellerCueAct3_1Guid,
                "SingingBladeStorytellerCueAct3_1",
                L.StorytellerCueAct3_1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueAct3_2Guid });

            // --- Акт II: Седьмая ночь, обожжённые ладони и Точка выбора 2 ---
            var cue2Door2 = BuildInnkeeperCue(
                Guids.StorytellerCue2Door2Guid,
                "SingingBladeStorytellerCue2Door2",
                L.StorytellerCue2Door2,
                answerGuids: hub2Answers);

            var cue2Door1 = BuildInnkeeperCue(
                Guids.StorytellerCue2Door1Guid,
                "SingingBladeStorytellerCue2Door1",
                L.StorytellerCue2Door1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCue2Door2Guid });

            var cue2Why2 = BuildInnkeeperCue(
                Guids.StorytellerCue2Why2Guid,
                "SingingBladeStorytellerCue2Why2",
                L.StorytellerCue2Why2,
                answerGuids: hub2Answers);

            var cue2Why1 = BuildInnkeeperCue(
                Guids.StorytellerCue2Why1Guid,
                "SingingBladeStorytellerCue2Why1",
                L.StorytellerCue2Why1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCue2Why2Guid });

            var ans2Why = BuildStorytellerAnswer(
                Guids.StorytellerAns2WhyGuid,
                "SingingBladeStorytellerAns2Why",
                L.StorytellerAns2Why,
                Guids.StorytellerCue2Why1Guid,
                showOnceThisDialog: true);

            var ans2Door = BuildStorytellerAnswer(
                Guids.StorytellerAns2DoorGuid,
                "SingingBladeStorytellerAns2Door",
                L.StorytellerAns2Door,
                Guids.StorytellerCue2Door1Guid,
                showOnceThisDialog: true);

            var ans2Next = BuildStorytellerAnswer(
                Guids.StorytellerAns2NextGuid,
                "SingingBladeStorytellerAns2Next",
                L.StorytellerAns2Next,
                Guids.StorytellerCueAct3_1Guid,
                showOnceThisDialog: false);

            var cueAct2_2 = BuildInnkeeperCue(
                Guids.StorytellerCueAct2_2Guid,
                "SingingBladeStorytellerCueAct2_2",
                L.StorytellerCueAct2_2,
                answerGuids: hub2Answers);

            var cueAct2_1 = BuildInnkeeperCue(
                Guids.StorytellerCueAct2_1Guid,
                "SingingBladeStorytellerCueAct2_1",
                L.StorytellerCueAct2_1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueAct2_2Guid });

            // --- Акт I: Ночной торг, «Белый Ястреб» и Точка выбора 1 ---
            var cue1Meet2 = BuildInnkeeperCue(
                Guids.StorytellerCue1Meet2Guid,
                "SingingBladeStorytellerCue1Meet2",
                L.StorytellerCue1Meet2,
                answerGuids: hub1Answers);

            var cue1Meet1 = BuildInnkeeperCue(
                Guids.StorytellerCue1Meet1Guid,
                "SingingBladeStorytellerCue1Meet1",
                L.StorytellerCue1Meet1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCue1Meet2Guid });

            var cue1Deal = BuildInnkeeperCue(
                Guids.StorytellerCue1DealGuid,
                "SingingBladeStorytellerCue1Deal",
                L.StorytellerCue1Deal,
                answerGuids: hub1Answers);

            var ans1Deal = BuildStorytellerAnswer(
                Guids.StorytellerAns1DealGuid,
                "SingingBladeStorytellerAns1Deal",
                L.StorytellerAns1Deal,
                Guids.StorytellerCue1DealGuid,
                showOnceThisDialog: true);

            var ans1Meet = BuildStorytellerAnswer(
                Guids.StorytellerAns1MeetGuid,
                "SingingBladeStorytellerAns1Meet",
                L.StorytellerAns1Meet,
                Guids.StorytellerCue1Meet1Guid,
                showOnceThisDialog: true);

            var ans1Next = BuildStorytellerAnswer(
                Guids.StorytellerAns1NextGuid,
                "SingingBladeStorytellerAns1Next",
                L.StorytellerAns1Next,
                Guids.StorytellerCueAct2_1Guid,
                showOnceThisDialog: false);

            var cueAct1_2 = BuildInnkeeperCue(
                Guids.StorytellerCueAct1_2Guid,
                "SingingBladeStorytellerCueAct1_2",
                L.StorytellerCueAct1_2,
                answerGuids: hub1Answers);

            var cueAct1_1 = BuildInnkeeperCue(
                Guids.StorytellerCueAct1_1Guid,
                "SingingBladeStorytellerCueAct1_1",
                L.StorytellerCueAct1_1,
                answerGuids: null,
                continueCueGuids: new[] { Guids.StorytellerCueAct1_2Guid });

            // --- Входная реплика в подменю реликвий Сказителя (AnswersList_0038) ---
            var hasBlade = new ItemsEnough
            {
                Money = false,
                Quantity = 1,
                Not = false
            };
            Reflect.Set(hasBlade, "m_ItemToCheck", Reflect.Ref<BlueprintItemReference>(Guids.ItemGuid));

            var answerShowBlade = BuildStorytellerAnswer(
                Guids.StorytellerAnswerShowBladeGuid,
                "SingingBladeStorytellerAnswerShowBlade",
                L.StorytellerAnswerShowBlade,
                Guids.StorytellerCueAct1_1Guid,
                showOnceThisDialog: false,
                showCondition: hasBlade);

            // Регистрация всех блюпринтов ветки
            Register(cueFinalThanks);
            Register(cueFinalAzata);
            Register(cueFinalFuture2);
            Register(cueFinalFuture1);
            Register(ansFinalFuture);
            Register(ansFinalAzata);
            Register(ansFinalThanks);
            Register(cueAct3Exit);
            Register(cueAct3_4);
            Register(cueAct3_3);
            Register(cueAct3_2);
            Register(cueAct3_1);
            Register(cue2Door2);
            Register(cue2Door1);
            Register(cue2Why2);
            Register(cue2Why1);
            Register(ans2Why);
            Register(ans2Door);
            Register(ans2Next);
            Register(cueAct2_2);
            Register(cueAct2_1);
            Register(cue1Meet2);
            Register(cue1Meet1);
            Register(cue1Deal);
            Register(ans1Deal);
            Register(ans1Meet);
            Register(ans1Next);
            Register(cueAct1_2);
            Register(cueAct1_1);
            Register(answerShowBlade);

            InjectIntoStorytellerRelicsList();
        }

        private static BlueprintAnswer BuildStorytellerAnswer(
            string guid,
            string name,
            string textKey,
            string nextCueGuid,
            bool showOnceThisDialog,
            Mythic mythic = Mythic.None,
            Condition showCondition = null)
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
                ShowOnce = showOnceThisDialog,
                ShowOnceCurrentDialog = showOnceThisDialog,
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
                SelectConditions = EmptyConditions(),
                RequireValidCue = false,
                AddToHistory = true,
                OnSelect = EmptyActions(),
                FakeChecks = new CheckData[0],
                AlignmentShift = new AlignmentShift { Description = new LocalizedString() },
                MythicRequirement = mythic
            };
            answer.AssetGuid = BlueprintGuid.Parse(guid);
            answer.name = name;

            if (showCondition != null)
            {
                showCondition.name = "$" + showCondition.GetType().Name + "$" + name + "$show0";
                answer.AddToElementsList(showCondition);
            }

            return answer;
        }

        private static void InjectIntoStorytellerRelicsList()
        {
            var relicsList = ResourcesLibrary.TryGetBlueprint<BlueprintAnswersList>(Guids.StorytellerRelicsAnswersList);
            if (relicsList == null)
            {
                Main.Log("[Storyteller] Relics AnswersList not found: " + Guids.StorytellerRelicsAnswersList);
                return;
            }

            if (relicsList.Answers == null)
            {
                relicsList.Answers = new List<BlueprintAnswerBaseReference>();
            }

            var showGuid = BlueprintGuid.Parse(Guids.StorytellerAnswerShowBladeGuid);
            for (var i = 0; i < relicsList.Answers.Count; i++)
            {
                var existing = relicsList.Answers[i];
                if (existing != null && existing.Guid == showGuid)
                {
                    SingingBladeTelemetry.StorytellerHookOk = true;
                    return;
                }
            }

            // Вставляем прямо перед выходным ответом «У нас есть более важные дела» (Answer_0041).
            var exitGuid = BlueprintGuid.Parse(Guids.StorytellerRelicsExitAnswer);
            var insertIndex = Math.Max(0, relicsList.Answers.Count - 1);
            for (var i = 0; i < relicsList.Answers.Count; i++)
            {
                var existing = relicsList.Answers[i];
                if (existing != null && existing.Guid == exitGuid)
                {
                    insertIndex = i;
                    break;
                }
            }

            relicsList.Answers.Insert(insertIndex, Reflect.Ref<BlueprintAnswerBaseReference>(Guids.StorytellerAnswerShowBladeGuid));
            SingingBladeTelemetry.StorytellerHookOk = true;
            Main.Log("[Storyteller] Injected Singing Blade relic answer into Storyteller AnswersList_0038 at index " + insertIndex);
        }
    }
}
