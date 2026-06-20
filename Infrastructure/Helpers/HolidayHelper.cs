using System;
using System.Collections.Generic;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public static class HolidayHelper
    {
        // Fixed Tunisian Public Holidays (Month, Day)
        private static readonly HashSet<(int Month, int Day)> FixedHolidays = new()
        {
            (1, 1),   // Jour de l'An
            (3, 20),  // Fête de l'Indépendance
            (4, 9),   // Journée des Martyrs
            (5, 1),   // Fête du Travail
            (7, 25),  // Fête de la République
            (8, 13),  // Fête de la Femme
            (10, 15), // Journée de l'Évacuation
            (12, 17)  // Fête de la Révolution
        };

        // Mobile Tunisian Public Holidays (Specific dates for specific years)
        private static readonly HashSet<DateOnly> MobileHolidays = new()
        {
            // --- Year 2025 ---
            new DateOnly(2025, 6, 1),  // Aïd El Fitr (approx)
            new DateOnly(2025, 6, 2),  // Aïd El Fitr
            new DateOnly(2025, 6, 9),  // Mobile holiday from user's original list
            new DateOnly(2025, 7, 7),  // Aïd El Idha (approx)
            new DateOnly(2025, 7, 8),  // Aïd El Idha
            new DateOnly(2025, 10, 23), // Mobile holiday from user's original list
            new DateOnly(2025, 11, 7),  // Mobile holiday from user's original list

            // --- Year 2026 ---
            new DateOnly(2026, 3, 20),  // Fête de l'Indépendance (also fixed, but safe)
            new DateOnly(2026, 3, 21),  // Aïd El Fitr (approx)
            new DateOnly(2026, 3, 22),  // Aïd El Fitr
            new DateOnly(2026, 5, 27),  // Aïd El Idha (approx)
            new DateOnly(2026, 5, 28),  // Aïd El Idha
            new DateOnly(2026, 6, 16),  // Ras El Am El Hejri (approx)
            new DateOnly(2026, 8, 25)   // Mouled (approx)
        };

        public static bool IsPublicHoliday(DateOnly date)
        {
            // Check if it's a fixed holiday
            if (FixedHolidays.Contains((date.Month, date.Day)))
                return true;

            // Check if it's a mobile holiday
            return MobileHolidays.Contains(date);
        }

        public static decimal CalculateWorkingDays(DateOnly start, DateOnly end)
        {
            if (end < start) return 0;
            decimal count = 0;
            var current = start;
            while (current <= end)
            {
                if (current.DayOfWeek != DayOfWeek.Saturday &&
                    current.DayOfWeek != DayOfWeek.Sunday &&
                    !IsPublicHoliday(current))
                {
                    count++;
                }
                current = current.AddDays(1);
            }
            return count;
        }

        public static int GetWorkingDaysInMonth(int year, int month)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            int count = 0;
            for (int d = 1; d <= daysInMonth; d++)
            {
                var date = new DateOnly(year, month, d);
                if (date.DayOfWeek != DayOfWeek.Saturday &&
                    date.DayOfWeek != DayOfWeek.Sunday &&
                    !IsPublicHoliday(date))
                {
                    count++;
                }
            }
            return count;
        }
    }
}
