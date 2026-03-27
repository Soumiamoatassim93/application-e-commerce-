// Models/Document.cs
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    /// <summary>
    /// Document pour le système RAG (Retrieval-Augmented Generation)
    /// </summary>
    public class Document
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        [MaxLength(1000)]
        public string FilePath { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;


        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Tags { get; set; } = string.Empty; // Séparés par virgules

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Métadonnées pour la recherche
        public int ViewCount { get; set; } = 0;

        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Résultat de recherche avec score de pertinence
    /// </summary>
    public class DocumentSearchResult
    {
        public Document Document { get; set; } = null!;
        public double RelevanceScore { get; set; }
        public List<string> MatchedKeywords { get; set; } = new();
    }
}