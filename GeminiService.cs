using System;
using System.Threading.Tasks;
using Mscc.GenerativeAI;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.IO;

namespace InformaticaToSSISConverter
{
    public class GeminiService
    {
        private readonly GenerativeModel _model;
        private readonly string _ssisVersion;

        public GeminiService(IConfiguration configuration)
        {
            var apiKey = configuration["GoogleAI:ApiKey"];
            var modelName = configuration["GoogleAI:Model"] ?? "gemini-1.5-flash";
            _ssisVersion = configuration["SSIS:TargetVersion"] ?? "2019";

            if (string.IsNullOrEmpty(apiKey) || apiKey == "YOUR_GOOGLE_AI_API_KEY_HERE")
            {
                throw new InvalidOperationException("Google AI ApiKey is missing in appsettings.json");
            }

            var googleAI = new GoogleAI(apiKey);
            _model = googleAI.GenerativeModel(modelName);
        }

        public async Task<string> ConvertInformaticaToSSISAsync(string informaticaXml, string debugOutputPath)
        {
            var systemPrompt = $@"You are an expert ETL developer specialized in Informatica PowerCenter and SQL Server Integration Services (SSIS).
Your task is to convert an Informatica XML mapping into a valid SSIS .dtsx package XML for SSIS Version {_ssisVersion}.
Ensure you include:
1. Connection Managers for Source and Target.
2. A Data Flow Task containing Source, Transformations (if any), and Target.
3. Proper DTS namespaces and structure.
Return only the XML content of the .dtsx file.";

            var userPrompt = $@"Convert the following Informatica Mapping XML to a full SSIS .dtsx package:

{informaticaXml}";

            string ssisXml = "";
            string log = "Started conversion...";

            try 
            {
                var fullPrompt = $"{systemPrompt}\n\n{userPrompt}";
                var response = await _model.GenerateContent(fullPrompt);
                ssisXml = response.Text ?? string.Empty;
                log += "\nAPI Call successful.";
            }
            catch (Exception ex)
            {
                log += $"\nAPI Call failed: {ex.Message}. Falling back to mock generation for debug.";
                ssisXml = GetMockSSISXml();
            }

            // Export debug data for Dashboard
            var debugData = new {
                InformaticaXml = informaticaXml,
                SSISXml = ssisXml,
                Log = log,
                Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            
            await File.WriteAllTextAsync(debugOutputPath, JsonSerializer.Serialize(debugData, new JsonSerializerOptions { WriteIndented = true }));

            return ssisXml;
        }

        private string GetMockSSISXml()
        {
            return @"<?xml version=""1.0"" encoding=""utf-8""?>
<DTS:Executable xmlns:DTS=""www.microsoft.com/SqlServer/Dts"" DTS:ExecutableType=""Microsoft.Package"">
  <DTS:Property DTS:Name=""PackageFormatVersion"">8</DTS:Property>
  <DTS:ConnectionManagers>
    <DTS:ConnectionManager DTS:ObjectName=""Source_Connection"">
        <DTS:ObjectData><DTS:ConnectionManager DTS:ConnectionString=""Data Source=HR_DB;Provider=OraOLEDB.Oracle;"" /></DTS:ObjectData>
    </DTS:ConnectionManager>
  </DTS:ConnectionManagers>
  <DTS:Executables>
    <DTS:Executable DTS:ExecutableType=""Microsoft.Pipeline"">
      <DTS:ObjectData>
        <pipeline version=""1"">
          <components>
            <component componentClassID=""Microsoft.OLEDBSource"" name=""OLEDBSource_Employees"">
                <properties><property name=""SqlCommand"">SELECT * FROM Employees</property></properties>
            </component>
            <component componentClassID=""Microsoft.OLEDBDestination"" name=""OLEDBDestination_Dim_Employees"">
                <properties><property name=""OpenRowset"">Dim_Employees</property></properties>
            </component>
          </components>
        </pipeline>
      </DTS:ObjectData>
    </DTS:Executable>
  </DTS:Executables>
</DTS:Executable>";
        }
    }
}
