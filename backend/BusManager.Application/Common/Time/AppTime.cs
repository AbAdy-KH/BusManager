using System;

namespace BusManager.Application.Common.Time
{
    public static class AppTime
    {
        public static TimeZoneInfo OperationalTimeZone { get; } = ResolveOperationalTimeZone();

        private static TimeZoneInfo ResolveOperationalTimeZone()
        {
            var envTz = Environment.GetEnvironmentVariable("APP_TIMEZONE");
            if (!string.IsNullOrWhiteSpace(envTz))
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(envTz);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            foreach (var tzId in new[] { "Asia/Amman", "Jordan Standard Time" })
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(tzId);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            return TimeZoneInfo.Utc;
        }

        public static DateTime TodayLocalDate =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, OperationalTimeZone).Date;

        public static DateTime ToLocalDate(DateTime utcDateTime) =>
            TimeZoneInfo.ConvertTimeFromUtc(ToUtc(utcDateTime), OperationalTimeZone).Date;

        public static (DateTime StartUtc, DateTime EndUtc) GetUtcRangeForLocalDate(DateTime localDate)
        {
            var startLocal = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Unspecified);
            var endLocal = startLocal.AddDays(1);
            return (
                TimeZoneInfo.ConvertTimeToUtc(startLocal, OperationalTimeZone),
                TimeZoneInfo.ConvertTimeToUtc(endLocal, OperationalTimeZone)
            );
        }

        public static DateTime ToUtc(DateTime dt) => dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            _ => TimeZoneInfo.ConvertTimeToUtc(dt, OperationalTimeZone)
        };

        public static DateTime LocalDateAndTimeToUtc(DateTime localDate, TimeSpan timeOfDay)
        {
            var unspecified = DateTime.SpecifyKind(localDate.Date.Add(timeOfDay), DateTimeKind.Unspecified);
            return TimeZoneInfo.ConvertTimeToUtc(unspecified, OperationalTimeZone);
        }
    }
}
