using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace InformaticaToSSISConverter
{
    public class InformaticaParser
    {
        public string GetMappingXml(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Informatica XML file not found.", filePath);

            var doc = XDocument.Load(filePath);
            
            // Extract the first MAPPING element for simplification
            var mapping = doc.Descendants("MAPPING").FirstOrDefault();
            if (mapping == null)
            {
                // Fallback to the whole document if MAPPING tag isn't explicitly found
                return doc.ToString();
            }

            return mapping.ToString();
        }

        public string GetWorkflowSummary(string filePath)
        {
            var doc = XDocument.Load(filePath);
            var sources = doc.Descendants("SOURCE").Count();
            var targets = doc.Descendants("TARGET").Count();
            var transformations = doc.Descendants("TRANSFORMATION").Count();
            var name = doc.Descendants("WORKFLOW").Attributes("NAME").FirstOrDefault()?.Value ?? "Unknown Workflow";

            return $"Workflow: {name}\nSources: {sources}\nTargets: {targets}\nTransformations: {transformations}";
        }
    }
}
