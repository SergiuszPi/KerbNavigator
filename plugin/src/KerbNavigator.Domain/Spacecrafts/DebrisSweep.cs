using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Объект мусора, как его видит уборка. Мост заполняет из судов типа «мусор».</summary>
    public sealed class DebrisRecord
    {
        /// <summary>Guid судна строкой.</summary>
        public string Id;

        /// <summary>Загружен - в полёте это значит «рядом с текущим аппаратом, в физике».</summary>
        public bool Loaded;

        /// <summary>Сколько кербалов на борту.</summary>
        public int Crew;
    }

    /// <summary>Что сделает уборка: какие объекты уничтожит и сколько оставит и почему.</summary>
    public sealed class DebrisPlan
    {
        /// <summary>Будут уничтожены.</summary>
        public readonly List<string> Destroy = new List<string>();

        /// <summary>Остаются: рядом с текущим аппаратом в полёте.</summary>
        public int Nearby;

        /// <summary>Остаются: на борту экипаж.</summary>
        public int Crewed;
    }

    /// <summary>
    /// Уборка мусора: кнопка подвала уничтожает весь мусор сохранения разом,
    /// после подтверждения с числом объектов (решено 2026-10-25).
    /// <para>
    /// Не трогаются два случая, и окно подтверждения их называет:
    /// </para>
    /// <list type="bullet">
    /// <item>мусор с экипажем - отстыкованный пассажирский отсек без кабины
    /// управления игра записывает в мусор, хотя кербалы в нём живы. Уборка
    /// одной кнопкой не должна их убивать: кому нужно, уничтожит такой отсек
    /// корзиной, с диалогом на этот один объект;</item>
    /// <item>в полёте - мусор рядом, загруженный в физику: по той же причине,
    /// по которой корзина не уничтожает загруженные суда, - удалить объект
    /// посреди кадра значит оборвать столкновения и стыковку. Вне полёта
    /// загруженных судов нет.</item>
    /// </list>
    /// <para>
    /// Экипаж проверяется первым: мусор с кербалами рядом с аппаратом
    /// считается «с экипажем» - это главная причина его не трогать.
    /// </para>
    /// </summary>
    public static class DebrisSweep
    {
        public static DebrisPlan Plan(IEnumerable<DebrisRecord> debris, bool inFlight)
        {
            var plan = new DebrisPlan();
            if (debris == null)
            {
                return plan;
            }

            foreach (DebrisRecord d in debris)
            {
                if (d == null)
                {
                    continue;
                }

                if (d.Crew > 0)
                {
                    plan.Crewed++;
                }
                else if (inFlight && d.Loaded)
                {
                    plan.Nearby++;
                }
                else
                {
                    plan.Destroy.Add(d.Id);
                }
            }
            return plan;
        }
    }
}
