// Services/RAGService.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text;
using WebApplication1.Models;
using Xceed.Words.NET;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;

namespace WebApplication1.Services
{
    public class RAGService : IRAGService
    {
        private readonly AppDbContext _context;
        private readonly IGoogleAIService _googleAI;
        private readonly IMemoryCache _cache;
        private readonly ILogger<RAGService> _logger;

        private const string CACHE_KEY_ALL_DOCS = "all_documents";
        private static readonly TimeSpan CACHE_DURATION = TimeSpan.FromMinutes(15);

        public RAGService(
            AppDbContext context,
            IGoogleAIService googleAI,
            IMemoryCache cache,
            ILogger<RAGService> logger)
        {
            _context = context;
            _googleAI = googleAI;
            _cache = cache;
            _logger = logger;
        }

        // ==================== RECHERCHE DE DOCUMENTS ====================
        public async Task<List<DocumentSearchResult>> SearchRelevantDocumentsAsync(string query, int maxResults = 3)
        {
            try
            {
                _logger.LogInformation("🔍 Recherche RAG pour: '{Query}'", query);

                var documents = await GetAllDocumentsAsync();

                if (!documents.Any())
                {
                    _logger.LogWarning("⚠️ Aucun document dans la base de connaissances");
                    return new List<DocumentSearchResult>();
                }

                var queryLower = query.ToLower();
                var queryWords = queryLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                var results = documents
                    .Where(d => d.IsActive)
                    .Select(doc => new DocumentSearchResult
                    {
                        Document = doc,
                        RelevanceScore = CalculateRelevanceScore(doc, queryLower, queryWords),
                        MatchedKeywords = GetMatchedKeywords(doc, queryWords)
                    })
                    .Where(r => r.RelevanceScore > 0)
                    .OrderByDescending(r => r.RelevanceScore)
                    .Take(maxResults)
                    .ToList();

                _logger.LogInformation("✅ {Count} documents pertinents trouvés", results.Count);

                foreach (var result in results)
                {
                    _logger.LogInformation("  - {Title} (Score: {Score:F2})",
                        result.Document.Title, result.RelevanceScore);
                }

                return results;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la recherche RAG");
                return new List<DocumentSearchResult>();
            }
        }

        // ==================== CALCUL DU SCORE DE PERTINENCE ====================
        private double CalculateRelevanceScore(Document doc, string queryLower, string[] queryWords)
        {
            double score = 0;

            var titleLower = doc.Title.ToLower();
            var contentLower = doc.Content.ToLower();
            var tagsLower = doc.Tags.ToLower();

            if (titleLower.Contains(queryLower)) score += 10;
            if (contentLower.Contains(queryLower)) score += 5;
            if (tagsLower.Contains(queryLower)) score += 8;

            foreach (var word in queryWords)
            {
                if (titleLower.Contains(word)) score += 3;
                if (contentLower.Contains(word)) score += 1;
                if (tagsLower.Contains(word)) score += 2;
            }

            score += Math.Log(doc.ViewCount + 1) * 0.5;

            return score;
        }

        private List<string> GetMatchedKeywords(Document doc, string[] queryWords)
        {
            var matched = new List<string>();
            var allText = $"{doc.Title} {doc.Content} {doc.Tags}".ToLower();

            foreach (var word in queryWords)
            {
                if (allText.Contains(word))
                    matched.Add(word);
            }

            return matched.Distinct().ToList();
        }

        // ==================== GÉNÉRATION DE RÉPONSE ENRICHIE ====================
        public async Task<string> GenerateEnrichedResponseAsync(
            string userMessage,
            List<DocumentSearchResult> relevantDocs)
        {
            try
            {
                if (!relevantDocs.Any())
                    return "Je n'ai pas trouvé d'information spécifique sur ce sujet.";

                var contextBuilder = new StringBuilder();
                contextBuilder.AppendLine("=== INFORMATIONS PERTINENTES ===\n");

                foreach (var result in relevantDocs)
                {
                    contextBuilder.AppendLine($"📄 {result.Document.Title}");
                    contextBuilder.AppendLine($"Catégorie: {result.Document.Category}");
                    contextBuilder.AppendLine($"Contenu: {result.Document.Content}");
                    contextBuilder.AppendLine($"Pertinence: {result.RelevanceScore:F2}\n");
                }

                var context = contextBuilder.ToString();

                var response = await _googleAI.GenerateResponseAsync(userMessage, context);

                foreach (var result in relevantDocs)
                {
                    result.Document.ViewCount++;
                }
                await _context.SaveChangesAsync();

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la génération de réponse enrichie");
                return "Erreur lors de la génération de la réponse.";
            }
        }

        // ==================== AJOUT / MISE À JOUR / SUPPRESSION ====================
        public async Task<Document> AddDocumentAsync(string title, string content, string category, string tags, string filePath = "")
        {
            var doc = new Document
            {
                Title = title,
                Content = content,
                Category = category,
                Tags = tags,
                FilePath = filePath,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                IsActive = true
            };

            _context.Documents.Add(doc);
            await _context.SaveChangesAsync();
            _cache.Remove(CACHE_KEY_ALL_DOCS);
            _logger.LogInformation("✅ Document ajouté: {Title}", title);
            return doc;
        }

        public async Task<bool> UpdateDocumentAsync(int id, string title, string content, string category, string tags)
        {
            var doc = await _context.Documents.FindAsync(id);
            if (doc == null) return false;

            doc.Title = title;
            doc.Content = content;
            doc.Category = category;
            doc.Tags = tags;
            doc.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            _cache.Remove(CACHE_KEY_ALL_DOCS);
            return true;
        }

        public async Task<bool> DeleteDocumentAsync(int id)
        {
            var doc = await _context.Documents.FindAsync(id);
            if (doc == null) return false;

            doc.IsActive = false;
            await _context.SaveChangesAsync();
            _cache.Remove(CACHE_KEY_ALL_DOCS);
            return true;
        }

        public async Task<List<Document>> GetDocumentsByCategoryAsync(string category)
        {
            return await _context.Documents
                .Where(d => d.IsActive && d.Category == category)
                .OrderByDescending(d => d.ViewCount)
                .ToListAsync();
        }

        private async Task<List<Document>> GetAllDocumentsAsync()
        {
            return await _cache.GetOrCreateAsync(CACHE_KEY_ALL_DOCS, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CACHE_DURATION;
                return await _context.Documents.Where(d => d.IsActive).ToListAsync();
            }) ?? new List<Document>();
        }

        // ==================== SCAN DES FICHIERS DANS UN DOSSIER ====================
        public async Task ScanAndAddDocumentsFromFolderAsync(string folderPath)
        {
            if (!Directory.Exists(folderPath))
            {
                _logger.LogWarning("⚠️ Le dossier {Folder} n'existe pas", folderPath);
                return;
            }

            var files = Directory.GetFiles(folderPath)
                .Where(f => f.EndsWith(".txt") || f.EndsWith(".pdf") || f.EndsWith(".docx"));

            foreach (var filePath in files)
            {
                var fileName = Path.GetFileName(filePath);
                var doc = await _context.Documents.FirstOrDefaultAsync(d => d.FilePath == filePath);
                string content = "";

                try
                {
                    if (filePath.EndsWith(".txt"))
                        content = await File.ReadAllTextAsync(filePath);
                    else if (filePath.EndsWith(".pdf"))
                    {
                        using var pdfReader = new PdfReader(filePath);
                        using var pdfDoc = new PdfDocument(pdfReader);
                        for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
                            content += PdfTextExtractor.GetTextFromPage(pdfDoc.GetPage(i)) + "\n";
                    }
                    else if (filePath.EndsWith(".docx"))
                    {
                        using var docx = DocX.Load(filePath);
                        content = docx.Text;
                    }

                    if (doc != null)
                    {
                        if (doc.Content != content)
                        {
                            doc.Content = content;
                            doc.UpdatedAt = DateTime.Now;
                            await _context.SaveChangesAsync();
                            _logger.LogInformation("🔄 Document mis à jour: {File}", fileName);
                        }
                        continue;
                    }

                    await AddDocumentAsync(
                        Path.GetFileNameWithoutExtension(filePath),
                        content,
                        "Général",
                        "",
                        filePath
                    );

                    _logger.LogInformation("✅ Nouveau document ajouté: {File}", fileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erreur lors de l'ajout du fichier {File}", fileName);
                }
            }
        }

        // ==================== INITIALISATION AU DEMARRAGE ====================
        public async Task InitializeKnowledgeBaseAsync(string folderPath)
        {
            await ScanAndAddDocumentsFromFolderAsync(folderPath);
        }

        public Task<Document> AddDocumentAsync(string title, string content, string category, string tags)
        {
            throw new NotImplementedException();
        }

        public Task SeedKnowledgeBaseAsync()
        {
            throw new NotImplementedException();
        }
    }
}
