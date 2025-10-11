using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BattleChronicles.Models
{
    public class AppState
    {
        public int RoundCount { get; set; }
        public List<CharacterItem> CharactersList { get; set; } = new();
        public List<LogEntry> BattleLog { get; set; } = new();
    }

}
