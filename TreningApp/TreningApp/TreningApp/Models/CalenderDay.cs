using System;
using System.Collections.Generic;
using System.Text;

namespace TreningApp.Models
{
    public class CalendarDay
    {
        public int DayNumber { get; set; }

        public DateTime FullDate { get; set; }

        public bool HasWorkout { get; set; }

        public string WorkoutName { get; set; }

        public bool IsCurrentMonth { get; set; }

        public bool IsToday { get; set; }
    }
}