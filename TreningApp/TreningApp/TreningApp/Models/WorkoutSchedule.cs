using System;
using System.Collections.Generic;
using System.Text;

namespace TreningApp.Models
{
    public class WorkoutSchedule
    {
        public int Id { get; set; }
        public string PlannedDate { get; set; } // Format YYYY-MM-DD
        public string PlannedTime { get; set; } // Format HH:MM
        public int PlanId { get; set; }
        public string PlanName { get; set; }    // Dla bindowania do interfejsu
    }
}
