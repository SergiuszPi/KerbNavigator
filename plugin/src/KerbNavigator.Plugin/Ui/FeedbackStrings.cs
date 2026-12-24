using System.Collections.Generic;

namespace KerbNavigator.Ui
{
    /// <summary>Строки страницы «Сообщить о проблеме» и отзыва (<see cref="FeedbackPage"/>) на десяти языках окна.</summary>
    internal static class FeedbackStrings
    {
        /// <summary>Порядок языков - как в <see cref="Lang"/>.</summary>
        public static string T(string key)
        {
            string[] line;
            if (!Table.TryGetValue(key, out line))
            {
                return "?" + key;
            }
            int lang = (int)ModLanguage.Current;
            return lang >= 0 && lang < line.Length ? line[lang] : line[0];
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "reportButton", new[] { "Report a problem", "Сообщить о проблеме", "Zgłoś problem", "Problem melden", "Signaler un problème", "Informar de un problema", "Segnala un problema", "Relatar um problema", "不具合を報告", "报告问题" } },
            { "reportTitle", new[] { "Report a problem", "Сообщить о проблеме", "Zgłoś problem", "Problem melden", "Signaler un problème", "Informar de un problema", "Segnala un problema", "Relatar um problema", "不具合を報告", "报告问题" } },
            { "reviewTitle", new[] { "Rate the plugin", "Оценить плагин", "Oceń wtyczkę", "Plugin bewerten", "Noter le plugin", "Valorar el plugin", "Valuta il plugin", "Avaliar o plugin", "プラグインを評価", "评价插件" } },
            { "mod", new[] { "Mod", "Мод", "Mod", "Mod", "Mod", "Mod", "Mod", "Mod", "MOD", "模组" } },
            { "version", new[] { "Version", "Версия", "Wersja", "Version", "Version", "Versión", "Versione", "Versão", "バージョン", "版本" } },
            { "what", new[] { "What happened?", "Что случилось?", "Co się stało?", "Was ist passiert?", "Que s'est-il passé ?", "¿Qué ha pasado?", "Cosa è successo?", "O que aconteceu?", "何が起きましたか", "发生了什么？" } },
            { "contact", new[] { "How to reach you (optional)", "Как с вами связаться (необязательно)", "Jak się z tobą skontaktować (opcjonalnie)", "Wie erreichen wir Sie? (optional)", "Comment vous joindre (facultatif)", "Cómo contactar con usted (opcional)", "Come contattarti (facoltativo)", "Como falar com você (opcional)", "連絡先（任意）", "联系方式（可选）" } },
            { "attachLog", new[] { "Attach mod and error lines from the log", "Приложить строки мода и ошибки из лога", "Dołącz z logu wiersze moda i błędy", "Mod- und Fehlerzeilen aus dem Log anhängen", "Joindre les lignes du mod et les erreurs du journal", "Adjuntar las líneas del mod y los errores del registro", "Allega dal log le righe del mod e gli errori", "Anexar do log as linhas do mod e os erros", "ログの MOD の行とエラーを添付", "附上日志中的模组行和错误" } },
            { "logNote", new[] {
                "The end of KSP.log: this mod's lines and exceptions. The Windows user name is removed from paths.",
                "Конец KSP.log: строки этого мода и исключения. Имя пользователя Windows из путей вырезается.",
                "Koniec KSP.log: wiersze tego moda i wyjątki. Nazwa użytkownika Windows jest usuwana ze ścieżek.",
                "Das Ende von KSP.log: Zeilen dieses Mods und Ausnahmen. Der Windows-Benutzername wird aus Pfaden entfernt.",
                "La fin de KSP.log : les lignes de ce mod et les exceptions. Le nom d'utilisateur Windows est retiré des chemins.",
                "El final de KSP.log: líneas de este mod y excepciones. El nombre de usuario de Windows se elimina de las rutas.",
                "La fine di KSP.log: le righe di questo mod e le eccezioni. Il nome utente di Windows viene tolto dai percorsi.",
                "O fim do KSP.log: linhas deste mod e exceções. O nome de usuário do Windows é removido dos caminhos.",
                "KSP.log の末尾：この MOD の行と例外。パス内の Windows ユーザー名は削除されます。",
                "KSP.log 的末尾：本模组的行和异常。路径中的 Windows 用户名会被删除。" } },
            { "score", new[] { "Rating", "Оценка", "Ocena", "Bewertung", "Note", "Puntuación", "Voto", "Nota", "評価", "评分" } },
            { "review", new[] { "Review (optional)", "Отзыв (необязательно)", "Opinia (opcjonalnie)", "Rezension (optional)", "Avis (facultatif)", "Reseña (opcional)", "Recensione (facoltativa)", "Comentário (opcional)", "レビュー（任意）", "评论（可选）" } },
            { "where", new[] {
                "Goes to the author's Google Form. Nothing is sent until you press Send.",
                "Уходит в Google Форму автора. Пока вы не нажмёте «Отправить», ничего не отправляется.",
                "Trafia do formularza Google autora. Nic nie zostanie wysłane, dopóki nie klikniesz „Wyślij”.",
                "Geht an das Google-Formular des Autors. Gesendet wird erst, wenn Sie auf „Senden“ klicken.",
                "Envoyé au formulaire Google de l'auteur. Rien n'est envoyé tant que vous n'avez pas cliqué sur « Envoyer ».",
                "Se envía al formulario de Google del autor. No se envía nada hasta que pulse «Enviar».",
                "Arriva al modulo Google dell'autore. Non viene inviato nulla finché non premi «Invia».",
                "Vai para o formulário Google do autor. Nada é enviado até você clicar em “Enviar”.",
                "作者の Google フォームに送られます。「送信」を押すまで何も送られません。",
                "发送到作者的 Google 表单。点击“发送”之前不会发送任何内容。" } },
            { "send", new[] { "Send", "Отправить", "Wyślij", "Senden", "Envoyer", "Enviar", "Invia", "Enviar", "送信", "发送" } },
            { "sending", new[] { "Sending...", "Отправляю...", "Wysyłanie...", "Wird gesendet...", "Envoi...", "Enviando...", "Invio...", "Enviando...", "送信中...", "正在发送..." } },
            { "sent", new[] { "Sent, thank you!", "Отправлено, спасибо!", "Wysłano, dziękujemy!", "Gesendet, danke!", "Envoyé, merci !", "Enviado, ¡gracias!", "Inviato, grazie!", "Enviado, obrigado!", "送信しました。ありがとうございます！", "已发送，谢谢！" } },
            { "failed", new[] {
                "Could not send. Your text is still here: check the internet and try again.",
                "Не удалось отправить. Текст сохранён: проверьте интернет и нажмите ещё раз.",
                "Nie udało się wysłać. Tekst został: sprawdź internet i spróbuj ponownie.",
                "Senden fehlgeschlagen. Ihr Text bleibt erhalten: Internet prüfen und erneut versuchen.",
                "Envoi impossible. Votre texte est conservé : vérifiez Internet et réessayez.",
                "No se pudo enviar. Su texto se conserva: compruebe Internet y vuelva a intentarlo.",
                "Invio non riuscito. Il testo è ancora qui: controlla Internet e riprova.",
                "Não foi possível enviar. Seu texto continua aqui: verifique a internet e tente de novo.",
                "送信できませんでした。入力は残っています。インターネットを確認してもう一度お試しください。",
                "发送失败。文字仍保留：请检查网络后重试。" } },
        };
    }
}
