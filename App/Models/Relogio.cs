using System.Globalization;

namespace App.Models
{
    /// <summary>O relógio do diário é sempre o de Brasília, onde quer que o servidor esteja.</summary>
    public static class Relogio
    {
        private static readonly TimeZoneInfo Brasilia = Fuso();

        public static DateTime Agora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Brasilia);

        public static DateTime Hoje => Agora.Date;

        public static string Texto(DateTime data) => data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Um instante em UTC escrito no horário de Brasília, sem indicação de fuso.</summary>
        public static string HoraDeBrasilia(DateTime utc) => TimeZoneInfo
            .ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Brasilia)
            .ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

        public static bool Ler(string texto, out DateTime data) => DateTime.TryParseExact(
            texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out data);

        private static TimeZoneInfo Fuso()
        {
            // O nome do fuso muda entre Linux e Windows.
            try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
            }
        }
    }
}
