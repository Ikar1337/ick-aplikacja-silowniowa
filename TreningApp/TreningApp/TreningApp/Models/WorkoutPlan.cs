using System.Collections.Generic;

namespace TreningApp.Models
{
    public class WorkoutPlan
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string PlanName { get; set; }
    }

    // Nowy model reprezentujący ćwiczenie wewnątrz planu
    public class PlanExerciseDetail
    {
        public int Id { get; set; }
        public int PlanId { get; set; }
        public int ExerciseId { get; set; }
        public string ExerciseName { get; set; } // Dla łatwiejszego wyświetlania w tabelach
        public int OrderIndex { get; set; }      // Kolejność wykonywania ćwiczenia
        public int Sets { get; set; }
        public int Reps { get; set; }
        public double Weight { get; set; }
        public int RestTime { get; set; }        // Przerwa w sekundach
    }
}