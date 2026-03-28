using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Core.Interfaces;
using Core.Models;

namespace Actions
{
    public class WebSearchAction : IActionHandler
    {
        public string Name => "WebSearch";
        public Task ExecuteAsync(Context context)
        {
            var query = BuildSearchQuery(context);
            var url = "https://www.google.com/search?q=" + System.Uri.EscapeDataString(query);
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            return Task.CompletedTask;
        }

        private string BuildSearchQuery(Context context)
        {
            var parts = new List<string>();

            if (context.KeyTerms?.Any() == true)
            {
                parts.AddRange(context.KeyTerms.Take(3));
            }

            if (!string.IsNullOrWhiteSpace(context.Query))
            {
                parts.Add(context.Query);
            }

            if (!string.IsNullOrWhiteSpace(context.Type) && context.Type != "mixed")
            {
                parts.Add(context.Type);
            }

            return parts.Any() ? string.Join(" ", parts) : context.ExtractedText;
        }
    }
}
