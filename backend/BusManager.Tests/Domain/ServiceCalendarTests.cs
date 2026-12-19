using System;
using BusManager.Domain.Entities;

namespace BusManager.Tests.Domain
{
    public class ServiceCalendarTests
    {
        private static ServiceCalendar CreateSampleCalendar(bool isActive = true)
        {
            // Default weekdays on ServiceCalendar: Sun-Thu = true, Fri-Sat = false.
            return new ServiceCalendar
            {
                Name = "Fall Semester",
                StartDate = new DateTime(2026, 12, 1),
                EndDate = new DateTime(2026, 12, 31),
                IsActive = isActive
            };
        }

        [Fact(DisplayName = "TC-C01: Enabled weekday inside date range returns true")]
        public void RunsOnDate_EnabledWeekdayInRange_ReturnsTrue()
        {
            // Arrange
            var calendar = CreateSampleCalendar();
            var monday = new DateTime(2026, 12, 14);

            // Act
            bool runs = calendar.RunsOnDate(monday);

            // Assert
            Assert.True(runs);
        }

        [Fact(DisplayName = "TC-C02: Disabled weekday (Friday) returns false")]
        public void RunsOnDate_DisabledWeekday_ReturnsFalse()
        {
            // Arrange
            var calendar = CreateSampleCalendar();
            var friday = new DateTime(2026, 12, 18);

            // Act
            bool runs = calendar.RunsOnDate(friday);

            // Assert
            Assert.False(runs);
        }

        // [Theory] runs the same test method once for each [InlineData(...)] row.
        [Theory(DisplayName = "TC-C03: Dates outside StartDate..EndDate return false")]
        [InlineData(2026, 11, 30)] // one day before StartDate
        [InlineData(2027, 1, 1)]   // one day after EndDate
        public void RunsOnDate_OutsideRange_ReturnsFalse(int year, int month, int day)
        {
            // Arrange
            var calendar = CreateSampleCalendar();
            var dateOutsideRange = new DateTime(year, month, day);

            // Act
            bool runs = calendar.RunsOnDate(dateOutsideRange);

            // Assert
            Assert.False(runs);
        }

        [Theory(DisplayName = "TC-C04: StartDate and EndDate boundaries are both inclusive")]
        [InlineData(2026, 12, 1)]  // Tuesday (StartDate)
        [InlineData(2026, 12, 31)] // Thursday (EndDate)
        public void RunsOnDate_ExactStartOrEndDate_ReturnsTrue(int year, int month, int day)
        {
            // Arrange
            var calendar = CreateSampleCalendar();
            var boundaryDate = new DateTime(year, month, day);

            // Act
            bool runs = calendar.RunsOnDate(boundaryDate);

            // Assert
            Assert.True(runs);
        }

        [Fact(DisplayName = "TC-C05: Inactive calendar returns false even on a valid weekday")]
        public void RunsOnDate_InactiveCalendar_ReturnsFalse()
        {
            // Arrange
            var calendar = CreateSampleCalendar(isActive: false);
            var validMonday = new DateTime(2026, 12, 14);

            // Act
            bool runs = calendar.RunsOnDate(validMonday);

            // Assert
            Assert.False(runs);
        }
    }
}
