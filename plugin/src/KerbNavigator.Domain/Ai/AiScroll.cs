using System;

namespace KerbNavigator.Domain.Ai
{
    /// <summary>
    /// Куда прокрутить панель ИИ, когда пришёл ответ (2026-12-10, автор: ответ вставал ниже настроек ключа, и до него
    /// приходилось листать).
    /// </summary>
    public static class AiScroll
    {
        /// <summary>
        /// Короткий ответ - до его низа, длинный - только пока заголовок вопроса не окажется вверху видимой области.
        /// Все числа в точках содержимого прокрутки.
        /// </summary>
        public static float ToAnswer(float questionTop, float answerBottom, float viewHeight)
        {
            return Math.Max(0f, Math.Min(questionTop, answerBottom - viewHeight));
        }
    }
}
