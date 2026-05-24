using System;
using System.Collections.Generic;
using System.Text;

namespace TreningApp.Models
{
    // Wykorzystywana do planowania treningów na Dashboardzie (Krok 4)
    public class ScheduledWorkout
    {
        public int Id { get; set; }
        public string PlanName { get; set; }
        public string WorkoutDate { get; set; }
    }
}