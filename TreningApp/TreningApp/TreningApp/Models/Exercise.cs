using System;
using System.Collections.Generic;
using System.Text;

namespace TreningApp.Models
{
    public class Exercise
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string MuscleGroup { get; set; }
        public string ImageUrl { get; set; } // Ścieżka lokalna lub URL do zdjęcia podglądowego
        public string VideoUrl { get; set; } // Link do wideo (np. YouTube lub plik)
    }
}
