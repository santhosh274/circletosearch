using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Core.Models;
using Modules.Vision;
using Processing.Gateway;
using Actions;
using Capture;
using UI;
using DotNetEnv;

namespace CircleSearchAgent
{
    internal class Program
    {
        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CircleSearchAgent", "app.log");

        [STAThread]
        static void Main(string[] args)
        {
            Console.Title = "CircleSearchAgent";
            
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                Log("=== Circle to Search Starting ===");

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Log("Creating overlay...");
                var overlay = new OverlayForm();
                overlay.Show();
                
                Application.Run(overlay);

                var region = overlay.SelectedRegion;
                Log($"Selected region: {region}");

                if (region.Width == 0 || region.Height == 0)
                {
                    Log("No selection made. Exiting.");
                    return;
                }

                Log("Capturing region...");
                var imageBytes = ScreenCapture.CaptureRegion(region);
                Log($"Captured {imageBytes.Length} bytes");

                if (imageBytes.Length == 0)
                {
                    MessageBox.Show("Failed to capture screen region.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var input = new InputData { ImageBytes = imageBytes };

                Env.TraversePath().Load();
                string apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? throw new InvalidOperationException("Missing GEMINI_API_KEY in .env file");
                
                var modules = new List<Core.Interfaces.IModule>
                {
                    new GeminiVisionModule(apiKey)
                };

                var gateway = new ProcessingGateway(modules);

                Log("Processing with Gemini...");
                var context = gateway.ProcessAsync(input).GetAwaiter().GetResult();

                Log($"Query: {context.Query}");

                if (string.IsNullOrWhiteSpace(context.Query) || 
                    context.Intent == "error" ||
                    context.Query.StartsWith("Error:") ||
                    context.Query.StartsWith("Image analysis"))
                {
                    MessageBox.Show("Failed to analyze image. " + context.Query, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Log("Opening browser...");
                var action = new WebSearchAction();
                action.ExecuteAsync(context).GetAwaiter().GetResult();

                Log("Done!");
            }
            catch (Exception ex)
            {
                Log($"ERROR: {ex}");
                MessageBox.Show($"Error: {ex.Message}\n\nCheck log: {LogPath}", "Circle Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void Log(string message)
        {
            try
            {
                var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                Console.WriteLine(logMessage);
                File.AppendAllText(LogPath, logMessage + Environment.NewLine);
            }
            catch { }
        }
    }
}