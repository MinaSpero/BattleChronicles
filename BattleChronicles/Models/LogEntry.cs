using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleChronicles.Models
{
    public class LogEntry
    {
        public string Message { get; set; } = "";
        public LogEntryType Type { get; set; }
    }
}
