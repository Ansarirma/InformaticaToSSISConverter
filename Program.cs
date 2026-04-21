using System;
using System.CommandLine;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace InformaticaToSSISConverter
{
    class Program
    {
        static async Task<int> Main(string[] args)
        {
            var inputFileOption = new Option<FileInfo>(
                name: "--input",
                description: "The Informatica XML file to convert.") { IsRequired = true };

            var outputFileOption = new Option<string>(
                name: "--output",
                description: "The path for the generated SSIS .dtsx file.",
                getDefaultValue: () => "ConvertedPackage.dtsx");

            var rootCommand = new RootCommand("Informatica to SSIS Converter using Google Gemini AI");
            rootCommand.AddOption(inputFileOption);
            rootCommand.AddOption(outputFileOption);

            rootCommand.SetHandler(async (FileInfo inputFile, string outputPath) =>
            {
                await RunConversion(inputFile, outputPath);
            }, inputFileOption, outputFileOption);

            return await rootCommand.InvokeAsync(args);
        }

        static async Task RunConversion(FileInfo inputFile, string outputPath)
        {
            try
            {
                Console.WriteLine($"Starting conversion of {inputFile.Name}...");

                // 1. Load Configuration
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .Build();

                // 2. Parse Informatica XML
                var parser = new InformaticaParser();
                Console.WriteLine(parser.GetWorkflowSummary(inputFile.FullName));
                var mappingXml = parser.GetMappingXml(inputFile.FullName);

                // 3. Call Gemini Service
                var geminiService = new GeminiService(configuration);
                Console.WriteLine("Requesting Google Gemini to generate SSIS package...");
                
                // Define debug output path for Dashboard
                string debugOutputPath = Path.Combine(Directory.GetCurrentDirectory(), "debug_result.json");
                
                var ssisXml = await geminiService.ConvertInformaticaToSSISAsync(mappingXml, debugOutputPath);

                // 4. Save Output
                await File.WriteAllTextAsync(outputPath, ssisXml);
                Console.WriteLine($"Success! SSIS package saved to: {outputPath}");
                Console.WriteLine($"Debug data exported to: {debugOutputPath}");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {ex.Message}");
                Console.ResetColor();
            }
        }
    }
}
