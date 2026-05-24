using System;
using System.Collections.Generic;
using System.Text;

namespace TreningApp.Models
{
    public class WorkoutHistory
    {
        public int Id { get; set; }
        public string WorkoutDate { get; set; }
        public string PlanName { get; set; }
    }

    public class WorkoutHistoryDetail
    {
        public string ExerciseName { get; set; }
        public int Sets { get; set; }
        public int Reps { get; set; }
        public double Weight { get; set; }
    }
}
