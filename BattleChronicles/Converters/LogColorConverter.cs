using Avalonia.Data.Converters;
using Avalonia.Media;
using BattleChronicles.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleChronicles.Converters
{
    public class LogColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                LogEntryType.Damage => "#FFFF5555",
                LogEntryType.Heal => "#FF55FF55",
                LogEntryType.TempHpSet => "#FF9090FF",
                _ => Brushes.White
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
