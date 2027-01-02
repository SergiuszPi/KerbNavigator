using System;
using System.Collections.Generic;
using System.Text;
using KerbNavigator.Domain;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Окно «Что нового» (2026-12-15). Показывается в игре, при первом нажатии кнопки плагина после смены версии,
    /// а не при запуске: игрок к тому времени загрузил сохранение и сам пришёл к плагину.
    /// Кнопка «Закрыть», после неё открывается окно плагина. Пока не показан абзац о Kerb.Igni
    /// (<see cref="IgniOffer"/>), окно открывается и без новостей, а рядом вторая кнопка - страница мода.
    /// <para>
    /// Какая версия уже показана, лежит в <see cref="LocalSettings"/> (ключ <see cref="SeenKey"/>, файл
    /// <c>settings.cfg</c>) и общая для всех сохранений. С 2026-12-17 окно показывает новости <b>всех</b> версий
    /// после показанной и до загруженной включительно: кто поставил плагин на версии 1, увидел окно, а потом
    /// обновился сразу на 3, получает в одном окне новости версий 2 и 3, новейшая сверху. Раньше был текст одной
    /// версии, и пропустивший версию терял её новости.
    /// </para>
    /// <para>
    /// Текст каждой версии - ключ <c>news&lt;номер&gt;</c> (<c>news801</c>) в <see cref="SettingsStrings"/> на всех 10
    /// языках. <b>При каждом релизе с новостями</b> добавить ключ и номер в <see cref="Versions"/>; старые ключи не
    /// удалять: они нужны тем, кто обновляется через версию. Релиз без новостей ничего не добавляет: его номер
    /// всё равно запишется как показанный.
    /// </para>
    /// <para>
    /// Игрок без записи (новая установка или обновление с версии до 0.8.1, когда ключа не было) получает только
    /// новости самой новой версии: историю с нуля ему показывать незачем.
    /// </para>
    /// </summary>
    internal static class StartNotices
    {
        private const string SeenKey = "newsSeen";

        /// <summary>
        /// Версии, у которых есть текст новостей, по возрастанию, в виде 10000*мажорная + 100*минорная + патч
        /// (0.7.1 - 701). Новая версия дописывается в конец.
        /// </summary>
        private static readonly int[] Versions = { 801, 900, 903 };

        /// <summary>
        /// Версии, которые окно само не вызывает (решение автора 2026-12-17): их новости лежат на странице плагина, а
        /// игроку, обновившемуся на сборку с такой версией в списке пропусков, окно не показывается. Текст остаётся в <see cref="Versions"/>:
        /// когда выйдет версия с окном, игрок, пропустивший эту, увидит и её новости в том же окне. Сейчас так
        /// помечена 0.8.1 (она уже вышла, у следующей сборки текста окна нет): окна на ней не будет. У версий после неё механизм
        /// работает как раньше: дописать номер в <see cref="Versions"/> и ключ news<номер>.
        /// </summary>
        private static readonly int[] Silent = { 801 };

        /// <summary>Номер версии загруженной сборки в том же виде.</summary>
        public static int CurrentVersion
        {
            get
            {
                Version v = typeof(StartNotices).Assembly.GetName().Version;
                return v.Major * 10000 + v.Minor * 100 + Math.Max(v.Build, 0);
            }
        }

        /// <summary>Ждёт ли игрока окно новостей перед окном плагина.</summary>
        public static bool Pending
        {
            get
            {
                if (IgniOffer.NewsPending)
                {
                    return true;
                }
                // Окно открывает только версия не из Silent: одна 0.8.1 в списке игрока окна не вызывает.
                foreach (int v in PendingVersions(LocalSettings.GetInt(SeenKey), CurrentVersion))
                {
                    if (Array.IndexOf(Silent, v) < 0)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Версии с новостями, которые игрок не видел, новейшая первой (выбор - <see cref="NewsPicker"/>).</summary>
        private static List<int> PendingVersions(int seen, int current)
        {
            return NewsPicker.Pending(Versions, seen, current);
        }

        /// <summary>Показать окно новостей и вызвать <paramref name="done"/> после его кнопки.</summary>
        public static void Run(Action done)
        {
            List<int> pending = PendingVersions(LocalSettings.GetInt(SeenKey), CurrentVersion);

            // Отмечается при показе, а не при закрытии: окно «один раз» и тогда, когда игра закрыта, не дойдя до кнопки.
            LocalSettings.SetInt(SeenKey, CurrentVersion);

            var text = new StringBuilder();
            // Абзац о Kerb.Igni - первым: ниже он читался бы как новость самой старой из версий.
            bool offer = IgniOffer.NewsPending;
            if (offer)
            {
                IgniOffer.MarkShown();
                text.Append(SettingsStrings.T("igniOffer"));
            }
            foreach (int v in pending)
            {
                if (pending.Count > 1)
                {
                    // Номер в заголовке раздела одинаков на всех языках, перевода не требует.
                    if (text.Length > 0)
                    {
                        text.Append("\n\n");
                    }
                    text.Append("== ").Append(Format(v)).Append(" ==\n");
                }
                else if (offer)
                {
                    text.Append("\n\n");
                }
                text.Append(SettingsStrings.T("news" + v));
            }

            var buttons = new List<DialogGUIBase>();
            if (offer)
            {
                buttons.Add(new DialogGUIButton(SettingsStrings.T("igniPage"), delegate
                {
                    IgniOffer.Open();
                    done();
                }));
            }
            buttons.Add(new DialogGUIButton(SettingsStrings.T("newsClose"), delegate { done(); }));

            var dialog = new MultiOptionDialog(
                "KerbNavigatorNews",
                text.ToString(),
                string.Format(SettingsStrings.T("newsTitle"), Format(pending.Count > 0 ? pending[0] : CurrentVersion)),
                UISkinManager.defaultSkin,
                buttons.ToArray());

            PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }

        private static string Format(int v)
        {
            return (v / 10000) + "." + (v / 100 % 100) + "." + (v % 100);
        }
    }
}
