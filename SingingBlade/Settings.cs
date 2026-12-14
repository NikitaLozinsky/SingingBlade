using UnityModManagerNet;

namespace SingingBlade
{
    public class Settings : UnityModManager.ModSettings
    {
        public const int DefaultSongMobilityDC = 40;
        public const int MinSongMobilityDC = 10;
        public const int MaxSongMobilityDC = 60;

        // Подробный лог. ВЫКЛЮЧЕН по умолчанию: трассировка команд пишет по две строки на
        // каждое действие носителя клинка, и в обычной игре это десятки строк за бой —
        // Player.log пухнет, а полезное в нём тонет. Ошибки и причины отказа перехвата
        // пишутся всегда, независимо от этой галки.
        public bool Verbose = false;

        // Разрешать доставку клинком ЛЮБОГО лучевого заклинания/способности (spell.IsRay == true),
        // а не только из списка Магуса + «Орудия свободы». Проверки IsOwnAbility, IsRay и
        // IsEnemy(target) остаются обязательными всегда.
        public bool AllowAnyRaySpell = false;

        // Сложность проверки Подвижности для запуска «Песни клинка» на критическом ударе.
        public int SongMobilityDC = DefaultSongMobilityDC;

        // Выбор 3D-модели скимитара (Вариант A, Вариант B или ванильный Faith Bearer).
        public WeaponModelVariant ModelVariant = WeaponModelVariant.CustomA;

        public int GetClampedSongMobilityDC()
        {
            if (SongMobilityDC < MinSongMobilityDC) return MinSongMobilityDC;
            if (SongMobilityDC > MaxSongMobilityDC) return MaxSongMobilityDC;
            return SongMobilityDC;
        }

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            SongMobilityDC = GetClampedSongMobilityDC();
            Save(this, modEntry);
        }
    }
}
