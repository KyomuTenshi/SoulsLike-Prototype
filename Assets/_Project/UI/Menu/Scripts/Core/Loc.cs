using System;
using System.Collections.Generic;
using System.Text;

namespace AshenMenu
{
    public enum Language { Russian, English }

    /// <summary>
    /// Перевод интерфейса. Тексты в коде и сценах — русские; русская строка служит ключом, по ней ищется английская.
    /// LocalizedText переводит готовые надписи при смене языка, скрипты оборачивают свои строки в Loc.T.
    /// Чтобы добавить язык — колонка в таблице и значение в Language.
    /// </summary>
    public static class Loc
    {
        public static event Action Changed;

        static Dictionary<string, string> ruToEn;
        static Dictionary<string, string> enToRu;

        public static Language Current => (Language)GameSettings.Current.language;

        public static string LanguageName(int index) => index == (int)Language.English ? "English" : "Русский";

        /// <summary>Строка на текущем языке. Ключ — русский текст; неизвестная строка возвращается как есть.</summary>
        public static string T(string russian)
        {
            if (string.IsNullOrEmpty(russian) || Current == Language.Russian) return russian;
            Build();
            return Lookup(ruToEn, russian) ?? russian;
        }

        /// <summary>Перевод уже показанного текста (на любом из языков) на текущий язык.</summary>
        public static string Translate(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            Build();
            return Current == Language.Russian ? Lookup(enToRu, text) ?? text : Lookup(ruToEn, text) ?? text;
        }

        public static void NotifyChanged() => Changed?.Invoke();

        static string Lookup(Dictionary<string, string> map, string text)
        {
            if (map.TryGetValue(text, out string v)) return v;
            // Надписи с разрядкой («К О Н Е Ц») и заглавные варианты
            if (IsSpaced(text))
            {
                string plain = Unspace(text);
                if (map.TryGetValue(plain, out v)) return Space(v);
            }
            return null;
        }

        static bool IsSpaced(string s)
        {
            if (s.Length < 3) return false;
            for (int i = 1; i < s.Length; i += 2) if (s[i] != ' ') return false;
            return true;
        }

        static string Unspace(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i += 2)
            {
                sb.Append(s[i]);
                // двойной пробел между словами («A   B») — это пробел-буква
            }
            return sb.ToString();
        }

        static string Space(string s) => string.Join(" ", s.ToCharArray());

        static void Build()
        {
            if (ruToEn != null) return;
            ruToEn = new Dictionary<string, string>();
            enToRu = new Dictionary<string, string>();
            foreach (var (ru, en) in Table)
            {
                Add(ru, en);
                Add(ru.ToUpperInvariant(), en.ToUpperInvariant());
            }
        }

        static void Add(string ru, string en)
        {
            if (!ruToEn.ContainsKey(ru)) ruToEn[ru] = en;
            if (!enToRu.ContainsKey(en)) enToRu[en] = ru;
        }

        static readonly (string ru, string en)[] Table =
        {
            ("Продолжить", "Resume"),
            ("Снаряжение", "Equipment"),
            ("Инвентарь", "Inventory"),
            ("Настройки", "Settings"),
            ("Главное меню", "Main Menu"),
            ("Выйти из игры", "Quit Game"),
            ("Золото", "Gold"),
            ("0 З", "0 G"),
            (" З", " G"),
            ("Выбор", "Select"),
            ("Принять", "Confirm"),
            ("Назад", "Back"),
            ("Правая рука  I", "Right Hand  I"),
            ("Правая рука  II", "Right Hand  II"),
            ("Левая рука  I", "Left Hand  I"),
            ("Левая рука  II", "Left Hand  II"),
            ("Общая громкость", "Master Volume"),
            ("Громкость музыки", "Music Volume"),
            ("Громкость эффектов", "Effects Volume"),
            ("Чувствительность мыши", "Mouse Sensitivity"),
            ("Инверсия оси Y", "Invert Y Axis"),
            ("Нечего экипировать.", "Nothing to equip."),
            ("Выберите предмет, чтобы прочитать о нём.", "Choose an item to read about it."),
            ("Физ.", "Physical"),
            ("Огонь", "Fire"),
            ("Блок", "Guard"),
            ("Атака", "Attack"),
            ("Поглощение урона при блоке", "Damage absorbed when guarding"),
            ("Ур. 1", "Lv. 1"),
            ("Ур. ", "Lv. "),
            ("НОВЫЙ УРОВЕНЬ", "LEVEL UP"),
            ("ИДЕАЛЬНОЕ УКЛОНЕНИЕ", "PERFECT DODGE"),
            ("КОНЕЦ ИГРЫ", "GAME OVER"),
            ("ПРОДОЛЖИТЬ", "CONTINUE"),
            ("ВЫЙТИ", "EXIT"),
            ("Получен предмет", "Item obtained"),
            ("<color=#7C1C1F>E</color>   Закрыть", "<color=#7C1C1F>E</color>   Close"),
            ("Закрыть", "Close"),
            ("Выберите раздел.", "Choose what to look into."),
            ("Выберите руку, чтобы сменить оружие.", "Choose a hand to change its weapon."),
            ("Выберите оружие для этой руки.", "Choose a weapon for this hand."),
            ("Ваше оружие. Экипировать его можно на странице «Снаряжение».", "Weapons you carry. Equip them from the Equipment page."),
            ("← и → меняют значение.", "Use left and right to change a value."),
            ("Выйти в главное меню?", "Return to the main menu?"),
            ("Выйти из игры?", "Quit the game?"),
            (" Нажмите Enter ещё раз.", " Press Enter again."),
            ("Язык", "Language"),
            ("Изменить", "Adjust"),
            ("Русский", "Русский"),
            ("English", "English"),
            ("Активировать точку доступа", "Activate Access Point"),
            ("Точка доступа: сохранить", "Access Point: Save"),
            ("ТОЧКА ДОСТУПА АКТИВИРОВАНА", "ACCESS POINT ACTIVATED"),
            ("ИГРА СОХРАНЕНА", "DATA SAVED"),
            ("Открыть сундук", "Open Chest"),
            ("Подобрать", "Pick Up"),
            ("Подобрать меч", "Pick Up Sword"),
            ("Пройти сквозь туман", "Pass Through the Fog"),
            ("Кулаки", "Bare Hands"),
            ("Страж Пепельных Врат", "Warden of the Ashen Gate"),
            ("Меч", "Sword"),
            ("Щит", "Shield"),
            ("Лечение", "Heal"),
            ("Огненная бомба", "Fire Bomb"),
            ("Огненный шар", "Fireball"),
            ("Целебная фляга", "Healing Flask"),
            ("Меч мясника", "Butcher Sword"),
            ("Кольцо силы", "Ring of Strength"),
            ("Новая игра", "New Game"),
            ("Загрузить игру", "Load Game"),
            ("Выход", "Exit"),
            ("Нажмите любую кнопку", "Press Any Button"),
            ("Графика", "Graphics"),
            ("Звук", "Sound"),
            ("Игра", "Gameplay"),
            ("Вернуться", "Return"),
            ("Управление", "Controls"),
            ("Яркость экрана", "Screen Brightness"),
            ("Разрешение", "Resolution"),
            ("Режим экрана", "Screen Mode"),
            ("Качество графики", "Graphics Quality"),
            ("Вертикальная синхронизация", "Vertical Sync"),
            ("Чувствительность управления", "Controller Sensitivity"),
            ("Вертикальная ориентация", "Vertical Orientation"),
            ("↑ и ↓ — выбор пункта, ← и → — изменение значения.", "Use ↑ and ↓ to select an option and ← and → to adjust it."),
            ("Применить изменения", "Apply Changes"),
            ("Сбросить настройки", "Restore Default Settings"),
            ("Настройки · Игра", "Settings · Gameplay"),
            ("Движение", "General Movement"),
            ("Взаимодействие", "Interact · Pick Up"),
            ("Журнал", "Journal"),
            ("Бег · Прыжок", "Sprint · Jump"),
            ("Фонарь", "Lantern"),
            ("F — зажечь / погасить", "F — light / extinguish"),
            ("Молитва пепла", "Prayer of Ash"),
            ("Q — принести реликвию", "Q — offer a relic"),
            ("Пауза", "Pause"),
            ("Прицел · Фокус", "Aim · Focus"),
            ("Правая кнопка мыши", "Right Mouse"),
            ("Удар", "Strike"),
            ("Левая кнопка мыши", "Left Mouse"),
            ("Настройте яркость так, чтобы была видна только правая картинка.", "Adjust until only the right image is visible."),
            ("Enter / Esc  —  назад", "Enter / Esc  —  return"),
            ("Загрузка", "Now Loading"),
            ("Да", "Yes"),
            ("Нет", "No"),
            ("Вкл", "On"),
            ("Выкл", "Off"),
            ("Применить", "Apply"),
            ("Отменить", "Discard"),
            ("Лёгкая", "Easy"),
            ("Обычная", "Normal"),
            ("Сложная", "Hard"),
            ("Текущая сложность:", "Current Difficulty Level:"),
            ("Уровень 1", "Level 1"),
            ("Уровень ", "Level "),
            ("Дата", "Date"),
            ("Время в игре", "Total Play Time"),
            ("Локация", "Location"),
            ("Нет данных", "No Data"),
            ("Начать новое путешествие с первой страницы.", "Begin a new journey from the first page."),
            ("Продолжить путешествие из одного из сохранений.", "Continue a journey recorded in one of the save files."),
            ("Настройки графики, звука и игры.", "Adjust graphics, sound and gameplay settings."),
            ("Закрыть книгу и покинуть этот мир.", "Close the book and leave this world."),
            ("Яркость, разрешение и качество изображения.", "Adjust brightness, resolution and image quality."),
            ("Громкость музыки и звуковых эффектов.", "Adjust the volume of music and sound effects."),
            ("Чувствительность камеры и схема управления.", "Adjust camera sensitivity, language and review the controls."),
            ("Вернуться на титульный экран.", "Return to the title menu."),
            ("В журнале не найдено сохранений.", "No game data could be found in the journal."),
            ("Применить внесённые изменения?", "Apply the changes you have made?"),
            ("Применить и записать изменения на этой странице.", "Apply and record the changes made on this page."),
            ("Сбросить настройки этой страницы.", "Restore the default settings for this page."),
            ("Сбросить настройки этой страницы?", "Restore the default settings for this page?"),
            ("Вернуться в меню настроек.", "Return to the options menu."),
            ("Яркость экрана. Нажмите, чтобы открыть калибровочную таблицу.", "Adjust screen brightness. Confirm to open the calibration chart."),
            ("Разрешение экрана. Применяется после записи изменений.", "Select the screen resolution. Applied when changes are recorded."),
            ("Полноэкранный режим или окно.", "Play in full screen or in a window."),
            ("Общее качество теней, текстур и эффектов.", "Select the overall quality preset."),
            ("Синхронизация кадров с экраном против разрывов.", "Synchronise frames with the display to prevent tearing."),
            ("Общая громкость.", "Adjust the overall volume."),
            ("Громкость фоновой музыки.", "Adjust the volume of background music."),
            ("Громкость звуковых эффектов.", "Adjust the volume of sound effects."),
            ("Скорость реакции камеры на мышь и геймпад.", "Adjust how quickly the camera responds to the controller and mouse."),
            ("Инвертировать вертикальное движение камеры.", "Invert vertical camera movement."),
            ("Схема управления клавиатурой и мышью.", "Review the keyboard and mouse controls."),
            ("Полный экран", "Full Screen"),
            ("В окне", "Windowed"),
            ("Инвертирована", "Inverted"),
            ("Яркость", "Brightness"),
            ("Настройки графики", "Graphics settings"),
            ("Настройки звука", "Sound settings"),
            ("Настройки игры", "Gameplay settings"),
            ("Выберите уровень сложности.", "Select the game's difficulty level."),
            ("Выберите сохранение для загрузки.", "Select the game data you'd like to load."),
            ("Выберите файл для сохранения новой игры.", "Select a save file to store your new game data."),
            ("Выберите файл для сохранения игры.", "Select a save file to store your game data."),
            ("В этом файле нет данных.", "This file contains no data."),
            ("Сохраните игру в этот пустой файл.", "Store your game data in this empty file."),
            ("Игра записана в журнал.", "Your game data has been recorded in the journal."),
            ("Перезаписать это сохранение?\nЗапись в файле будет потеряна.", "Overwrite this game data?\nThe record in this file will be lost."),
            ("Враги слабее, а вы получаете меньше урона.", "Enemies are weaker and you take less damage."),
            ("Враги крепче, а каждая рана глубже.", "Enemies are tougher and every wound runs deeper."),
            ("Обычная сложность по умолчанию.", "The standard (default) difficulty setting."),
            ("Пролог", "Prologue"),
            ("Руины Сен-Вэля", "Ruins of Saint Vael"),
            ("Тени", "Shadows"),
            ("Сглаживание", "Anti-Aliasing"),
            ("Масштаб рендера", "Render Scale"),
            ("Качество текстур", "Texture Quality"),
            ("Ограничение кадров", "Frame Rate Limit"),
            ("Дальность травы", "Grass Distance"),
            ("Низкие", "Low"),
            ("Средние", "Medium"),
            ("Высокие", "High"),
            ("Низкая", "Low"),
            ("Средняя", "Medium"),
            ("Высокая", "High"),
            ("Полное", "Full"),
            ("Половина", "Half"),
            ("Четверть", "Quarter"),
            ("Без ограничений", "Unlimited"),
            ("Качество и дальность теней.", "Shadow quality and distance."),
            ("Сглаживание краёв: FXAA быстрее, SMAA чище.", "Edge smoothing: FXAA is faster, SMAA is cleaner."),
            ("Ниже 100% — больше кадров, картинка мягче.", "Below 100% gives more frames and a softer image."),
            ("Разрешение текстур. Меньше — экономит видеопамять.", "Texture resolution. Lower saves video memory."),
            ("Предел частоты кадров, когда вертикальная синхронизация выключена.", "Frame rate cap when vertical sync is off."),
            ("Как далеко видна трава и цветы.", "How far grass and flowers are drawn."),
            ("Язык интерфейса и текста.", "Interface and text language."),
            ("Колокола Сен-Вэля не звонили сто зим,\nно каждую ночь я слышу их во сне.", "The bells of Saint Vael have not rung in a hundred winters,\nyet every night I hear them in my sleep."),
            ("Здесь пепел падает, как снег, и никогда не тает,\nа что горело — уже никто не помнит.", "Ash falls like snow here. It never melts,\nand no one remembers what burned."),
            ("Я вписал твоё имя на последнюю страницу,\nчтобы у книги появилась причина закончиться.", "I wrote your name on the last page\nso that the book would have a reason to end."),
            ("Мост сломали задолго до войны.\nМы просто перестали делать вид, что его починят.", "The bridge was broken long before the war.\nWe simply stopped pretending it would be mended."),
            ("Enter — далее     Esc — пропустить", "Enter — next     Esc — skip"),
            ("Я служил королю, который не проиграл ни одной войны.", "I served a king who never lost a war."),
            ("Он брал города без осад: открывал им ворота словом, а если слово не помогало — мечом. Его любила половина королевства. Другая половина боялась. Он считал, что это одно и то же.", "He took cities without sieges: he opened their gates with a word, and when the word failed, with the sword. Half the kingdom loved him. The other half feared him. He believed it was the same thing."),
            ("Говорили, ему помогает само небо.", "They said the sky itself was on his side."),
            ("Небо молчало.", "The sky was silent."),
            ("Он умер, не допив. Лекари сказали — сердце. Священники сказали — воля Небес. Я не сказал ничего.", "He died before he finished his cup. The physicians said it was his heart. The priests said it was the will of Heaven. I said nothing."),
            ("В тот день остановился флюгер на западной башне. Я думал, это ничего не значит.", "That day the weathervane on the western tower stopped. I thought it meant nothing."),
            ("Прошло три года. Вассалы ушли. Острова подняли цены. Зима больше не уходит.", "Three years have passed. The vassals have left. The islands have raised their prices. Winter no longer leaves."),
            ("С тех пор снег не таял.", "Since then, the snow has not melted."),
        };
    }
}
