// Services/IRAGService.cs
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IRAGService
    {
        /// <summary>
        /// Recherche les documents pertinents pour une question
        /// </summary>
        Task<List<DocumentSearchResult>> SearchRelevantDocumentsAsync(string query, int maxResults = 3);

        /// <summary>
        /// Génère une réponse enrichie avec le contexte des documents trouvés
        /// </summary>
        Task<string> GenerateEnrichedResponseAsync(string userMessage, List<DocumentSearchResult> relevantDocs);

        /// <summary>
        /// Ajoute un nouveau document à la base de connaissances
        /// </summary>
        Task<Document> AddDocumentAsync(string title, string content, string category, string tags);

        /// <summary>
        /// Met à jour un document existant
        /// </summary>
        Task<bool> UpdateDocumentAsync(int id, string title, string content, string category, string tags);

        /// <summary>
        /// Supprime un document
        /// </summary>
        Task<bool> DeleteDocumentAsync(int id);

        /// <summary>
        /// Récupère tous les documents par catégorie
        /// </summary>
        Task<List<Document>> GetDocumentsByCategoryAsync(string category);

        /// <summary>
        /// Initialise la base de connaissances avec les fichiers d'un dossier
        /// </summary>
        Task InitializeKnowledgeBaseAsync(string folderPath);
    }
}
