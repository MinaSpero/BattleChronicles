using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleChronicles.Models
{
    

    public class HpChangedEventArgs : EventArgs
    {
        public LogEntryType Action { get; }
        public int HpValue { get; }
        public HpChangedEventArgs(LogEntryType action, int hpValue)
        {
            Action = action;
            HpValue = hpValue;
        }
    }
}
