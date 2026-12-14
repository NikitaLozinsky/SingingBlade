using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SingingBlade
{
    // Загрузка собственных иконок мода из папки Assets рядом со сборкой.
    //
    // Раньше все иконки одалживались у ванильных блюпринтов через .Icon (см. хелперы
    // ItemIcon/FactIcon) — это было надёжно, но из-за этого предмет, способность и
    // баффы мода выглядели как чужие вещи. Свои PNG грузим руками: m_Icon у
    // BlueprintItem/BlueprintUnitFact — это прямая ссылка на UnityEngine.Sprite,
    // так что достаточно собрать Sprite в рантайме, никакой возни с ассет-бандлами.
    //
    // Если файла нет или он битый — возвращаем null, и вызывающий код откатывается
    // на одолженную ванильную иконку. Отсутствие картинки не должно ронять мод.
    internal static class ModIcons
    {
        // Иконки самого скимитара «Поющий клинок» в инвентаре (квадратный PNG с
        // прозрачным фоном RGBA32, Карточка 04): классическая и струнная (под Вариант B).
        // При отсутствии файла — откат на Faith Bearer.
        public const string Item = "SingingBladeItem.png";
        public const string ItemHarp = "SingingBladeItemHarp.png";

        // Иконки способностей и баффов мода.
        public const string Song = "BladeSong.png";
        public const string SongEmpowered = "BladeSongEmpowered.png";

        // Способность «Дотянуться до звёзд» и её бафф. Крылатый клинок в молниях — по
        // образу из истории клинка: заклинание, пойманное на лету и вогнанное остриём.
        // Запасные, сейчас не используются: SustainedNote.png и SustainedNoteAlt.png
        // (иконки прежнего названия "Долгая нота"), BladeSongChoir.png, SpellOnEdge.png,
        // BladeReticle.png. Имена файлов НЕ переименовывались вместе с кодом — это
        // просто картинки в Assets.
        public const string ReachForStars = "FlySword.png";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Load(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            // Проверяем Unity fake-null (cached != null): без HideAndDontSave
            // Resources.UnloadUnusedAssets мог выгрузить рантайм-спрайт под кэшем.
            if (Cache.TryGetValue(fileName, out var cached) && cached != null && cached.texture != null)
            {
                return cached;
            }

            Sprite sprite = null;
            try
            {
                var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
                var path = Path.Combine(Path.Combine(dir, "Assets"), fileName);
                if (File.Exists(path))
                {
                    var bytes = File.ReadAllBytes(path);
                    // Размер (2,2) — заглушка: LoadImage сам пересоздаёт текстуру под
                    // реальные размеры PNG.
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (texture.LoadImage(bytes))
                    {
                        texture.name = "SingingBlade_" + fileName;
                        texture.hideFlags = HideFlags.HideAndDontSave;
                        sprite = Sprite.Create(
                            texture,
                            new Rect(0f, 0f, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f));
                        sprite.name = texture.name;
                        sprite.hideFlags = HideFlags.HideAndDontSave;
                    }
                    else
                    {
                        Object.Destroy(texture);
                    }
                }
            }
            catch (System.Exception e)
            {
                Main.LogError("ModIcons.Load(" + fileName + ")", e);
                sprite = null;
            }

            Cache[fileName] = sprite;
            return sprite;
        }
    }
}
