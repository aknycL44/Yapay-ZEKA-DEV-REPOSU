using System;
using System.Collections.Generic;
using System.Text;
using SmartHospital.Core.Search;

namespace SmartHospital.Core.Contracts;
//Rol3 ve Rol4 siniflari ayni sablona baglar.
public interface ISearchAlgorithm
{
    SearchAlgorithm Algorithm { get; }
    SearchResult Search(SearchRequest request);
}
