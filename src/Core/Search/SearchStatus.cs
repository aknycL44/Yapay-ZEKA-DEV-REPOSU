using System;
using System.Collections.Generic;
using System.Text;

namespace SmartHospital.Core.Search;
//Erisilemeyen hedef mi? baslangic=hedef mi?
public enum SearchStatus
{
    PathFound = 0,
    AlreadyAtGoal = 1,
    TargetUnreachable = 2
}
