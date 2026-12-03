using System;
using System.Collections.Generic;
using System.Text;

namespace SmartHospital.Core.Knowledge
{
    public class Disease
    {

        public string DiseaseId { get; }

        public string Name { get; }

        public Disease(string diseaseId, string name)
        {
            if (string.IsNullOrWhiteSpace(diseaseId))
                throw new ArgumentException("Disease ID cannot be empty.", nameof(diseaseId));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Disease name cannot be empty.", nameof(name));

            DiseaseId = diseaseId.Trim();
            Name = name.Trim();
        }

    }
}
