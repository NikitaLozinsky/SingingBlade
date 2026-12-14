using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Kingmaker.Localization;
using Kingmaker.Localization.Shared;

namespace SingingBlade
{
    // Ключи строк, которые лежат в Localization.json рядом со сборкой.
    internal static class L
    {
        public const string ItemName = "SingingBlade.Item.Name";
        public const string ItemDescription = "SingingBlade.Item.Description";
        public const string AbilityName = "SingingBlade.Ability.Name";
        public const string AbilityDescription = "SingingBlade.Ability.Description";
        public const string SongBuffName = "SingingBlade.SongBuff.Name";
        public const string SongBuffDescription = "SingingBlade.SongBuff.Description";
        public const string SongBuffEmpoweredName = "SingingBlade.SongBuffEmpowered.Name";
        public const string SongBuffEmpoweredDescription = "SingingBlade.SongBuffEmpowered.Description";
        public const string EnchantmentName = "SingingBlade.Enchantment.Name";
        public const string EnchantmentDescription = "SingingBlade.Enchantment.Description";
        public const string ItemFlavorText = "SingingBlade.Item.FlavorText";
        public const string SungThisRoundFlagName = "SingingBlade.SungThisRoundFlag.Name";
        public const string SungThisRoundFlagDescription = "SingingBlade.SungThisRoundFlag.Description";
        public const string ReachForStarsName = "SingingBlade.ReachForStars.Name";
        public const string ReachForStarsDescription = "SingingBlade.ReachForStars.Description";
        public const string StormName = "SingingBlade.Storm.Name";
        public const string StormDescription = "SingingBlade.Storm.Description";
        public const string StormSuppressedLog = "SingingBlade.Storm.SuppressedLog";

        // Диалог находки клинка в камне (Шахты Колифира, Карточка 05)
        public const string DialogCueIntro = "SingingBlade.FindDialog.CueIntro";
        public const string DialogCueIntroPart2 = "SingingBlade.FindDialog.CueIntroPart2";
        public const string DialogCueArcanaSuccess = "SingingBlade.FindDialog.CueArcanaSuccess";
        public const string DialogCueArcanaSuccessPart2 = "SingingBlade.FindDialog.CueArcanaSuccessPart2";
        public const string DialogCueArcanaFail = "SingingBlade.FindDialog.CueArcanaFail";
        public const string DialogCueScabbard = "SingingBlade.FindDialog.CueScabbard";
        public const string DialogCueScabbardPart2 = "SingingBlade.FindDialog.CueScabbardPart2";
        public const string DialogCueScabbardKitsune = "SingingBlade.FindDialog.CueScabbardKitsune";
        public const string DialogCueAzata = "SingingBlade.FindDialog.CueAzata";
        public const string DialogCueAzataPart2 = "SingingBlade.FindDialog.CueAzataPart2";
        public const string DialogCueClaim = "SingingBlade.FindDialog.CueClaim";
        public const string DialogAnswerArcana = "SingingBlade.FindDialog.AnswerArcana";
        public const string DialogAnswerScabbard = "SingingBlade.FindDialog.AnswerScabbard";
        public const string DialogAnswerAzata = "SingingBlade.FindDialog.AnswerAzata";
        public const string DialogAnswerPull = "SingingBlade.FindDialog.AnswerPull";
        public const string DialogAnswerLeave = "SingingBlade.FindDialog.AnswerLeave";

        // Ветка слуха у трактирщика Бургаза в «Не повезло» (Нижний город, Карточка 15)
        public const string InnkeeperAnswerAskRumor = "SingingBlade.Innkeeper.AnswerAskRumor";
        public const string InnkeeperCueOffer = "SingingBlade.Innkeeper.CueOffer";
        public const string InnkeeperCueOfferPart2 = "SingingBlade.Innkeeper.CueOfferPart2";
        public const string InnkeeperAnswerPay = "SingingBlade.Innkeeper.AnswerPay";
        public const string InnkeeperAnswerDecline = "SingingBlade.Innkeeper.AnswerDecline";
        public const string InnkeeperCueDecline = "SingingBlade.Innkeeper.CueDecline";
        public const string InnkeeperCueRumor = "SingingBlade.Innkeeper.CueRumor";
        public const string InnkeeperCueRumorPart2 = "SingingBlade.Innkeeper.CueRumorPart2";
        public const string InnkeeperAnswerReplyThanks = "SingingBlade.Innkeeper.AnswerReplyThanks";
        public const string InnkeeperAnswerReplyThatsIt = "SingingBlade.Innkeeper.AnswerReplyThatsIt";
        public const string InnkeeperAnswerReplyShitty = "SingingBlade.Innkeeper.AnswerReplyShitty";
        public const string InnkeeperAnswerReplyRefund = "SingingBlade.Innkeeper.AnswerReplyRefund";
        public const string InnkeeperCueReplyThanks = "SingingBlade.Innkeeper.CueReplyThanks";
        public const string InnkeeperCueReplyThatsIt = "SingingBlade.Innkeeper.CueReplyThatsIt";
        public const string InnkeeperCueReplyShitty = "SingingBlade.Innkeeper.CueReplyShitty";
        public const string InnkeeperCueReplyRefund = "SingingBlade.Innkeeper.CueReplyRefund";

        // Ветка Сказителя: интерактивная история клинка от лица капитана Ирвен (Карточка 16)
        public const string StorytellerAnswerShowBlade = "SingingBlade.Storyteller.AnswerShowBlade";
        public const string StorytellerCueAct1_1 = "SingingBlade.Storyteller.CueAct1_1";
        public const string StorytellerCueAct1_2 = "SingingBlade.Storyteller.CueAct1_2";
        public const string StorytellerAns1Deal = "SingingBlade.Storyteller.Ans1Deal";
        public const string StorytellerCue1Deal = "SingingBlade.Storyteller.Cue1Deal";
        public const string StorytellerAns1Meet = "SingingBlade.Storyteller.Ans1Meet";
        public const string StorytellerCue1Meet1 = "SingingBlade.Storyteller.Cue1Meet1";
        public const string StorytellerCue1Meet2 = "SingingBlade.Storyteller.Cue1Meet2";
        public const string StorytellerAns1Next = "SingingBlade.Storyteller.Ans1Next";
        public const string StorytellerCueAct2_1 = "SingingBlade.Storyteller.CueAct2_1";
        public const string StorytellerCueAct2_2 = "SingingBlade.Storyteller.CueAct2_2";
        public const string StorytellerAns2Why = "SingingBlade.Storyteller.Ans2Why";
        public const string StorytellerCue2Why1 = "SingingBlade.Storyteller.Cue2Why1";
        public const string StorytellerCue2Why2 = "SingingBlade.Storyteller.Cue2Why2";
        public const string StorytellerAns2Door = "SingingBlade.Storyteller.Ans2Door";
        public const string StorytellerCue2Door1 = "SingingBlade.Storyteller.Cue2Door1";
        public const string StorytellerCue2Door2 = "SingingBlade.Storyteller.Cue2Door2";
        public const string StorytellerAns2Next = "SingingBlade.Storyteller.Ans2Next";
        public const string StorytellerCueAct3_1 = "SingingBlade.Storyteller.CueAct3_1";
        public const string StorytellerCueAct3_2 = "SingingBlade.Storyteller.CueAct3_2";
        public const string StorytellerCueAct3_3 = "SingingBlade.Storyteller.CueAct3_3";
        public const string StorytellerCueAct3_4 = "SingingBlade.Storyteller.CueAct3_4";
        public const string StorytellerCueAct3Exit = "SingingBlade.Storyteller.CueAct3Exit";
        public const string StorytellerAnsFinalFuture = "SingingBlade.Storyteller.AnsFinalFuture";
        public const string StorytellerCueFinalFuture1 = "SingingBlade.Storyteller.CueFinalFuture1";
        public const string StorytellerCueFinalFuture2 = "SingingBlade.Storyteller.CueFinalFuture2";
        public const string StorytellerAnsFinalAzata = "SingingBlade.Storyteller.AnsFinalAzata";
        public const string StorytellerCueFinalAzata = "SingingBlade.Storyteller.CueFinalAzata";
        public const string StorytellerAnsFinalThanks = "SingingBlade.Storyteller.AnsFinalThanks";
        public const string StorytellerCueFinalThanks = "SingingBlade.Storyteller.CueFinalThanks";
    }

    internal static class SingingBladeLocalization
    {
        private const string FallbackLocale = "ruRU";

        private static Dictionary<string, Dictionary<string, string>> _stringsByLocale;

        // Подмешиваем свои строки в любой языковой пак, который грузит игра —
        // и при старте, и при переключении языка в настройках.
        public static void Apply(LocalizationPack pack, Locale locale)
        {
            var strings = GetStrings();
            if (strings == null) return;

            if (!strings.TryGetValue(locale.ToString(), out var localeStrings))
            {
                strings.TryGetValue(FallbackLocale, out localeStrings);
            }

            if (localeStrings == null) return;

            foreach (var pair in localeStrings)
            {
                pack.PutString(pair.Key, pair.Value);
            }
        }

        // Создаёт LocalizedString, указывающую на наш ключ (без Shared-строки —
        // так же, как это сделано у ванильных уникальных предметов вроде Faith Bearer).
        public static LocalizedString CreateString(string key)
        {
            return new LocalizedString { Key = key };
        }

        // Активная локаль игры для интерфейса UMM (OnGUI может вызываться в главном
        // меню ещё до полной инициализации LocalizationManager/SettingsRoot — любая
        // ошибка безопасно откатывается на enGB).
        public static Locale GetCurrentLocale()
        {
            try
            {
                if (LocalizationManager.CurrentPack != null)
                {
                    return LocalizationManager.CurrentPack.Locale;
                }

                return LocalizationManager.CurrentLocale;
            }
            catch
            {
                return Locale.enGB;
            }
        }

        public static bool IsRussian()
        {
            return GetCurrentLocale() == Locale.ruRU;
        }

        // Компактный двуязычный выбор строки для окна настроек UMM, статусов выдачи
        // и диагностики. Для всех нерусских локалей (enGB, deDE, frFR, ...) возвращает en.
        public static string Ui(string ru, string en)
        {
            return IsRussian() ? ru : en;
        }

        // Поля записи, которые не являются кодом локали (остальные ключи каждого
        // объекта в "LocalizedStrings" — это коды локалей: ruRU, enGB, ...).
        private static readonly HashSet<string> NonLocaleFields = new HashSet<string> { "Key", "SimpleName", "ProcessTemplates" };

        // Разбирает формат { "LocalizedStrings": [ { "Key": "...", "ruRU": "...", "enGB": "...", ... }, ... ] }
        // (тот же, что использует мод AbilityPanelResize) и сворачивает его в
        // {локаль: {ключ: текст}} — дальше используется как и раньше.
        private static Dictionary<string, Dictionary<string, string>> GetStrings()
        {
            if (_stringsByLocale != null) return _stringsByLocale;

            _stringsByLocale = new Dictionary<string, Dictionary<string, string>>();

            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
            var path = Path.Combine(dir, "Localization.json");
            if (!File.Exists(path)) return _stringsByLocale;

            var json = File.ReadAllText(path, Encoding.UTF8);
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root)) return _stringsByLocale;
            if (!root.TryGetValue("LocalizedStrings", out var entriesObj)) return _stringsByLocale;
            if (!(entriesObj is List<object> entries)) return _stringsByLocale;

            foreach (var entryObj in entries)
            {
                if (!(entryObj is Dictionary<string, object> entry)) continue;
                if (!entry.TryGetValue("Key", out var keyObj) || !(keyObj is string key)) continue;

                foreach (var field in entry)
                {
                    if (NonLocaleFields.Contains(field.Key)) continue;
                    if (!(field.Value is string text)) continue;

                    if (!_stringsByLocale.TryGetValue(field.Key, out var localeMap))
                    {
                        localeMap = new Dictionary<string, string>();
                        _stringsByLocale[field.Key] = localeMap;
                    }
                    localeMap[key] = text;
                }
            }

            return _stringsByLocale;
        }
    }
}
