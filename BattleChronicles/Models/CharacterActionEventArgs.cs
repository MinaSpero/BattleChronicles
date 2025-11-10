using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleChronicles.Models
{
    

    public class CharacterActionEventArgs : EventArgs
    {
        public LogEntryType Action { get; }
        public string Message { get; }
        public CharacterActionEventArgs(LogEntryType action, string message)
        {
            Action = action;
            Message = message;
        }
    }
}
