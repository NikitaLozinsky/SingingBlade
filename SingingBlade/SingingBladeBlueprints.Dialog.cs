using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.Alignments;

namespace SingingBlade
{
    // Сюжетный диалог находки «Поющего клинка» в Шахтах Колифира (Карточка 05).
    // Многоабзацные описания разбиты на цепочки BlueprintCue через Continue («Продолжить»),
    // как принято в ванильных диалогах WotR. Все поля явно инициализированы.
    public static partial class SingingBladeBlueprints
    {
        private sealed class ClaimPlantedSwordAction : GameAction
        {
            public override string GetCaption() => "Claim Singing Blade from planted shrine";

            public override void RunAction()
            {
                PlantedSwordShrine.ClaimFromShrine();
            }
        }

        private sealed class MainCharacterIsKitsuneCondition : Condition
        {
            protected override string GetConditionCaption() => "Main character is Kitsune";

            protected override bool CheckCondition()
            {
                var race = Game.Instance?.Player?.MainCharacter.Value?.Progression?.Race;
                return race != null && race.AssetGuid == BlueprintGuid.Parse(Guids.KitsuneRace);
            }
        }

        private static void CreateDialogBlueprints()
        {
            var answerArcana = BuildAnswer(
                Guids.FindAnswerArcanaGuid,
                "SingingBladeFindAnswerArcana",
                L.DialogAnswerArcana,
                nextCueGuid: Guids.FindCheckArcanaGuid,
                showOnce: true);

            var answerScabbard = BuildAnswer(
                Guids.FindAnswerScabbardGuid,
                "SingingBladeFindAnswerScabbard",
                L.DialogAnswerScabbard,
                nextCueGuid: Guids.FindCueScabbardGuid,
                showOnce: true);

            var answerAzata = BuildAnswer(
                Guids.FindAnswerAzataGuid,
                "SingingBladeFindAnswerAzata",
                L.DialogAnswerAzata,
                nextCueGuid: Guids.FindCueAzataGuid,
                showOnce: true,
                mythic: Mythic.PlayerIsAzata);

            var claimAction = new ClaimPlantedSwordAction();
            var answerPull = BuildAnswer(
                Guids.FindAnswerPullGuid,
                "SingingBladeFindAnswerPull",
                L.DialogAnswerPull,
                nextCueGuid: Guids.FindCueClaimGuid,
                showOnce: false,
                onSelectAction: claimAction);

            var answerLeave = BuildAnswer(
                Guids.FindAnswerLeaveGuid,
                "SingingBladeFindAnswerLeave",
                L.DialogAnswerLeave,
                nextCueGuid: null,
                showOnce: false);

            var hubAnswers = new[]
            {
                Guids.FindAnswerArcanaGuid,
                Guids.FindAnswerScabbardGuid,
                Guids.FindAnswerAzataGuid,
                Guids.FindAnswerPullGuid,
                Guids.FindAnswerLeaveGuid
            };

            // Вступление: 2 последовательных блока через «Продолжить».
            var cueIntroPart2 = BuildCue(
                Guids.FindCueIntroPart2Guid,
                "SingingBladeFindCueIntroPart2",
                L.DialogCueIntroPart2,
                answerGuids: hubAnswers);

            var cueIntro = BuildCue(
                Guids.FindCueIntroGuid,
                "SingingBladeFindCueIntro",
                L.DialogCueIntro,
                answerGuids: null,
                continueCueGuids: new[] { Guids.FindCueIntroPart2Guid });

            // Успех проверки Знания: Магия — 2 блока через «Продолжить».
            var cueArcanaSuccessPart2 = BuildCue(
                Guids.FindCueArcanaSuccessPart2Guid,
                "SingingBladeFindCueArcanaSuccessPart2",
                L.DialogCueArcanaSuccessPart2,
                answerGuids: hubAnswers);

            var cueArcanaSuccess = BuildCue(
                Guids.FindCueArcanaSuccessGuid,
                "SingingBladeFindCueArcanaSuccess",
                L.DialogCueArcanaSuccess,
                answerGuids: null,
                continueCueGuids: new[] { Guids.FindCueArcanaSuccessPart2Guid });

            var cueArcanaFail = BuildCue(
                Guids.FindCueArcanaFailGuid,
                "SingingBladeFindCueArcanaFail",
                L.DialogCueArcanaFail,
                answerGuids: hubAnswers);

            var checkArcana = new BlueprintCheck
            {
                Type = StatType.SkillKnowledgeArcana,
                DC = 25,
                Hidden = false,
                ShowOnce = true,
                ShowOnceCurrentDialog = false,
                DCModifiers = new DCModifier[0],
                Experience = DialogExperience.NormalExperience,
                Conditions = EmptyConditions()
            };
            checkArcana.AssetGuid = BlueprintGuid.Parse(Guids.FindCheckArcanaGuid);
            checkArcana.name = "SingingBladeFindCheckArcana";
            Reflect.Set(checkArcana, "m_Success", Reflect.Ref<BlueprintCueBaseReference>(Guids.FindCueArcanaSuccessGuid));
            Reflect.Set(checkArcana, "m_Fail", Reflect.Ref<BlueprintCueBaseReference>(Guids.FindCueArcanaFailGuid));

            // Осмотр ножен: 2 общих блока + 3-й дополнительный блок для ГГ-кицунэ.
            // В DialogController.AddAnswers: если Continue.Select() возвращает cue (условие кицунэ
            // выполнено), движок показывает «Продолжить» и ведёт к 3-му блоку; если нет —
            // сразу показывает Answers (hubAnswers) без лишнего клика.
            var kitsuneCondition = new MainCharacterIsKitsuneCondition();
            var cueScabbardKitsune = BuildCue(
                Guids.FindCueScabbardKitsuneGuid,
                "SingingBladeFindCueScabbardKitsune",
                L.DialogCueScabbardKitsune,
                answerGuids: hubAnswers,
                condition: kitsuneCondition);

            var cueScabbardPart2 = BuildCue(
                Guids.FindCueScabbardPart2Guid,
                "SingingBladeFindCueScabbardPart2",
                L.DialogCueScabbardPart2,
                answerGuids: hubAnswers,
                continueCueGuids: new[] { Guids.FindCueScabbardKitsuneGuid });

            var cueScabbard = BuildCue(
                Guids.FindCueScabbardGuid,
                "SingingBladeFindCueScabbard",
                L.DialogCueScabbard,
                answerGuids: null,
                continueCueGuids: new[] { Guids.FindCueScabbardPart2Guid });

            // Реакция мифика Азаты: 2 блока через «Продолжить».
            var cueAzataPart2 = BuildCue(
                Guids.FindCueAzataPart2Guid,
                "SingingBladeFindCueAzataPart2",
                L.DialogCueAzataPart2,
                answerGuids: hubAnswers);

            var cueAzata = BuildCue(
                Guids.FindCueAzataGuid,
                "SingingBladeFindCueAzata",
                L.DialogCueAzata,
                answerGuids: null,
                continueCueGuids: new[] { Guids.FindCueAzataPart2Guid });

            var cueClaim = BuildCue(
                Guids.FindCueClaimGuid,
                "SingingBladeFindCueClaim",
                L.DialogCueClaim,
                answerGuids: null);

            var dialog = new BlueprintDialog
            {
                FirstCue = new CueSelection
                {
                    Cues = new List<BlueprintCueBaseReference>
                    {
                        Reflect.Ref<BlueprintCueBaseReference>(Guids.FindCueIntroGuid)
                    },
                    Strategy = Strategy.First
                },
                Conditions = EmptyConditions(),
                StartActions = EmptyActions(),
                FinishActions = EmptyActions(),
                ReplaceActions = EmptyActions(),
                TurnPlayer = true,
                TurnFirstSpeaker = false,
                Type = DialogType.Common
            };
            dialog.AssetGuid = BlueprintGuid.Parse(Guids.FindDialogGuid);
            dialog.name = "SingingBladeFindDialog";

            Register(answerArcana);
            Register(answerScabbard);
            Register(answerAzata);
            Register(answerPull);
            Register(answerLeave);
            Register(cueIntro);
            Register(cueIntroPart2);
            Register(cueArcanaSuccess);
            Register(cueArcanaSuccessPart2);
            Register(cueArcanaFail);
            Register(checkArcana);
            Register(cueScabbard);
            Register(cueScabbardPart2);
            Register(cueScabbardKitsune);
            Register(cueAzata);
            Register(cueAzataPart2);
            Register(cueClaim);
            Register(dialog);
        }

        private static BlueprintCue BuildCue(
            string guid,
            string name,
            string textKey,
            string[] answerGuids,
            Condition condition = null,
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
                    NoSpeaker = true,
                    MoveCamera = true
                },
                TurnSpeaker = false,
                Conditions = condition != null
                    ? new ConditionsChecker { Operation = Operation.And, Conditions = new[] { condition } }
                    : EmptyConditions(),
                OnShow = EmptyActions(),
                OnStop = EmptyActions(),
                AlignmentShift = new AlignmentShift { Description = new LocalizedString() },
                Answers = new List<BlueprintAnswerBaseReference>(),
                Continue = new CueSelection { Cues = continueCues, Strategy = Strategy.First }
            };
            cue.AssetGuid = BlueprintGuid.Parse(guid);
            cue.name = name;

            if (condition != null)
            {
                condition.name = "$" + condition.GetType().Name + "$" + name + "$0";
                cue.AddToElementsList(condition);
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

        private static BlueprintAnswer BuildAnswer(
            string guid,
            string name,
            string textKey,
            string nextCueGuid,
            bool showOnce,
            Mythic mythic = Mythic.None,
            GameAction onSelectAction = null)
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
                // ВАЖНО: ShowOnceCurrentDialog = false, чтобы одноразовые проверки и осмотры
                // запоминались ГЛОБАЛЬНО в Dialog.SelectedAnswers (а не сбрасывались при закрытии
                // диалога — иначе проверку Знания: Магии можно было фармить бесконечно на опыт).
                ShowOnce = showOnce,
                ShowOnceCurrentDialog = false,
                ShowCheck = new ShowCheck { Type = StatType.Unknown, DC = 0 },
                Experience = DialogExperience.NoExperience,
                CharacterSelection = new CharacterSelection
                {
                    SelectionType = CharacterSelection.Type.Clear,
                    ComparisonStats = new StatType[0]
                },
                ShowConditions = EmptyConditions(),
                SelectConditions = EmptyConditions(),
                RequireValidCue = false,
                AddToHistory = true,
                OnSelect = onSelectAction != null
                    ? new ActionList { Actions = new[] { onSelectAction } }
                    : EmptyActions(),
                FakeChecks = new CheckData[0],
                AlignmentShift = new AlignmentShift { Description = new LocalizedString() },
                MythicRequirement = mythic
            };
            answer.AssetGuid = BlueprintGuid.Parse(guid);
            answer.name = name;

            if (onSelectAction != null)
            {
                onSelectAction.name = "$" + onSelectAction.GetType().Name + "$" + name + "$0";
                answer.AddToElementsList(onSelectAction);
            }

            return answer;
        }

        private static ConditionsChecker EmptyConditions()
        {
            return new ConditionsChecker
            {
                Operation = Operation.And,
                Conditions = new Condition[0]
            };
        }

        private static ActionList EmptyActions()
        {
            return new ActionList { Actions = new GameAction[0] };
        }
    }
}
