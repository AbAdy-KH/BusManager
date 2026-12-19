using System;
using BusManager.Application.Common.Time;

namespace BusManager.Tests.Common
{
    public class AppTimeTests
    {
        // [Fact] marks a simple test with one fixed input and one expected result.
        [Fact(DisplayName = "TC-A01: Operational timezone resolves to Jordan (+03:00)")]
        public void OperationalTimeZone_ShouldResolveToJordan()
        {
            // Arrange
            var winterDateUtc = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

            // Act
            var tz = AppTime.OperationalTimeZone;
            var offset = tz.GetUtcOffset(winterDateUtc);

            // Assert
            Assert.Contains(tz.Id, new[] { "Asia/Amman", "Jordan Standard Time" });
            Assert.Equal(TimeSpan.FromHours(3), offset);
        }

        [Fact(DisplayName = "TC-A02: GetUtcRangeForLocalDate returns [21:00Z prev day, 21:00Z day)")]
        public void GetUtcRangeForLocalDate_ShouldShiftByThreeHours()
        {
            // Arrange
            var localDate = new DateTime(2026, 12, 14);

            // Act
            var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(localDate);

            // Assert
            Assert.Equal(DateTimeKind.Utc, startUtc.Kind);
            Assert.Equal(DateTimeKind.Utc, endUtc.Kind);
            Assert.Equal(new DateTime(2026, 12, 13, 21, 0, 0, DateTimeKind.Utc), startUtc);
            Assert.Equal(new DateTime(2026, 12, 14, 21, 0, 0, DateTimeKind.Utc), endUtc);
        }

        [Fact(DisplayName = "TC-A03: ToUtc keeps an already-UTC DateTime unchanged")]
        public void ToUtc_WithUtcKind_ShouldKeepValueUnchanged()
        {
            // Arrange
            var utcTime = new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc);

            // Act
            var result = AppTime.ToUtc(utcTime);

            // Assert
            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(utcTime, result);
        }

        [Fact(DisplayName = "TC-A04: ToUtc converts Unspecified Jordan 08:00 to 05:00Z")]
        public void ToUtc_WithUnspecifiedKind_ShouldTreatAsJordanTime()
        {
            // Arrange
            var jordanMorning = new DateTime(2026, 12, 14, 8, 0, 0, DateTimeKind.Unspecified);

            // Act
            var result = AppTime.ToUtc(jordanMorning);

            // Assert
            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc), result);
        }

        [Fact(DisplayName = "TC-A05: LocalDateAndTimeToUtc converts 2026-12-14 08:00 to 05:00Z")]
        public void LocalDateAndTimeToUtc_ShouldConvertJordanWallClockToUtc()
        {
            // Arrange
            var localDate = new DateTime(2026, 12, 14);
            var departure = new TimeSpan(8, 0, 0);

            // Act
            var result = AppTime.LocalDateAndTimeToUtc(localDate, departure);

            // Assert
            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc), result);
        }

        [Fact(DisplayName = "TC-A06: Midnight case - 2026-12-13 22:30Z maps to Jordan date 2026-12-14")]
        public void ToLocalDate_AfterMidnightInJordan_ShouldReturnNextDay()
        {
            // Arrange (22:30 UTC is 01:30 AM on Dec 14 in Jordan)
            var utcTime = new DateTime(2026, 12, 13, 22, 30, 0, DateTimeKind.Utc);

            // Act
            var jordanDate = AppTime.ToLocalDate(utcTime);

            // Assert
            Assert.Equal(new DateTime(2026, 12, 14), jordanDate);
        }

        [Fact(DisplayName = "TC-A07: Day range includes 00:00 and 23:59 local and excludes next 00:00")]
        public void GetUtcRangeForLocalDate_ShouldIncludeBoundariesAndExcludeNextDayMidnight()
        {
            // Arrange
            var targetDate = new DateTime(2026, 12, 14);
            var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(targetDate);

            var localMidnight = AppTime.LocalDateAndTimeToUtc(targetDate, new TimeSpan(0, 0, 0));
            var localEndOfDay = AppTime.LocalDateAndTimeToUtc(targetDate, new TimeSpan(23, 59, 0));
            var nextDayMidnight = AppTime.LocalDateAndTimeToUtc(targetDate.AddDays(1), new TimeSpan(0, 0, 0));

            // Act
            bool includesStart = localMidnight >= startUtc && localMidnight < endUtc;
            bool includesEndOfDay = localEndOfDay >= startUtc && localEndOfDay < endUtc;
            bool excludesNextMidnight = nextDayMidnight >= startUtc && nextDayMidnight < endUtc;

            // Assert
            Assert.True(includesStart);
            Assert.True(includesEndOfDay);
            Assert.False(excludesNextMidnight);
        }
    }
}
