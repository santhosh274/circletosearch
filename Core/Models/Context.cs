namespace Core.Models
{
    public class Context
    {
        public string ExtractedText { get; set; } = "";
        public string Query { get; set; } = "";
        public string Intent { get; set; } = "";
        public string Type { get; set; } = "mixed";
        public string Category { get; set; } = "general";
        public List<string> KeyTerms { get; set; } = new();
    }
}