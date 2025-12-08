using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace BattleChronicles.Models
{
    public static class StatHelper
    {
        private static Random rng = new Random();

        public static int Parse(string expr) => Parse(expr, out _);
        public static int Parse(string expr, out string log)
        {
            log = "";
            if (string.IsNullOrWhiteSpace(expr))
                return 0;
            var logBuilder = new StringBuilder();

            var tokens = Tokenize(expr);
            if (tokens.Count == 0) return 0;

            // 1. сначала броски кубов (XdY или XкY)
            for (int i = 0; i < tokens.Count; i++)
            {
                if (Regex.IsMatch(tokens[i], @"^\d?[dкDК]\d+$", RegexOptions.IgnoreCase))
                {
                    int rolled = RollDice(tokens[i], out string diceLog);
                    logBuilder.AppendLine($"{tokens[i]} = {diceLog}");
                    tokens[i] = rolled.ToString();
                }
            }

            // 2. затем * и /
            for (int i = 1; i < tokens.Count - 1; i++)
            {
                if (tokens[i] == "*" || tokens[i] == "/")
                {
                    if ( !int.TryParse(tokens[i - 1], out int left)) left = 0;
                    if ( !int.TryParse(tokens[i + 1], out int right)) right = 0;
                    if (tokens[i] == "/" && right == 0) right = 1;
                    int result = tokens[i] == "*"
                        ? left * right
                        : left / right;

                    tokens[i - 1] = result.ToString();
                    tokens.RemoveAt(i);     // оператор
                    tokens.RemoveAt(i);     // правый операнд
                    i--; // шаг назад
                }
            }

            // 3. потом + и -
            if (!int.TryParse(tokens[0], out int value)) value = 0;
            for (int i = 1; i < tokens.Count - 1; i += 2)
            {
                string op = tokens[i];
                if ( !int.TryParse(tokens[i + 1], out int num)) num = 0 ;
                value = op switch
                {
                    "+" => value + num,
                    "-" => value - num,
                    _ => value
                };
            }

            if (expr == value.ToString()) logBuilder.AppendLine($"{expr}");
            else logBuilder.AppendLine($"{expr} = {value.ToString()}");

            log = logBuilder.ToString().Trim();
            return value;
        }

        private static int RollDice(string token, out string log)
        {
            log = "[]";
            // поддержка XdY и XкY
            var parts = Regex.Split(token, "[dкDК]", RegexOptions.IgnoreCase);
            if (!int.TryParse(parts[0], out int count)) 
            {
                if (parts[0] == "") count = 1;
                else return 0;
            }
            if ( !int.TryParse(parts[1], out int sides)) return 0;

            var rolls = new List<int>();
            
            int sum = 0;
            for (int i = 0; i < count; i++)
            {
                int r = rng.Next(1, sides + 1);
                rolls.Add(r);
                sum += r;
            }

            log = $"[{string.Join(", ", rolls)}] = {sum}";
            return sum;
        }

        private static List<string> Tokenize(string expr)
        {
            var result = new List<string>();
            var number = "";

            foreach (char c in expr.Replace(" ", ""))
            {
                if (char.IsDigit(c))
                {
                    number += c;
                }
                else if ("+-*/".Contains(c) || c == 'd' || c == 'к' || c == 'D' || c == 'К')
                {
                    if (c == 'd' || c == 'к' || c == 'D' || c == 'К')
                    {
                        number += c; // кубики парсим вместе с числом
                    }
                    else
                    {
                        if (number.Length > 0)
                        {
                            result.Add(number);
                            number = "";
                        }
                        result.Add(c.ToString());
                    }
                }
                else
                {
                    //throw new ArgumentException($"Недопустимый символ: {c}");
                }
            }

            if (number.Length > 0)
                result.Add(number);

            return result;
        }

        public static string FormatStats(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return "";

            // Заменяем длинное тире на обычное, чистим лишние пробелы
            input = input.Replace("−", "-");
            input = Regex.Replace(input, @"\s+", " ").Trim();

            // Находим пары вида: "СИЛ 15 (+2)" или "Сил 7 (-2)"
            var regex = new Regex(@"(СИЛ|Сил|ЛОВ|Лов|ТЕЛ|Тел|ИНТ|Инт|МДР|Мдр|ХАР|Хар)\s*(\d+)\s*\(([+-]?\d+)\)");
            var matches = regex.Matches(input);
            if (matches.Count == 0)
                return input;

            // Фиксированный порядок
            var order = new[] { "СИЛ", "ЛОВ", "ТЕЛ", "ИНТ", "МДР", "ХАР" };
            var values = new Dictionary<string, (string val, string mod)>();

            foreach (Match m in matches)
            {
                string key = m.Groups[1].Value.ToUpper();
                string val = m.Groups[2].Value;
                string mod = m.Groups[3].Value.StartsWith("+") || m.Groups[3].Value.StartsWith("-")
                    ? m.Groups[3].Value
                    : $"+{m.Groups[3].Value}";
                values[key] = (val, mod);
            }

            // Формируем таблицу
            const int columnWidth = 5;

            string header = string.Join("", order.Select(k => k.PadLeft(columnWidth)));
            string numbers = string.Join("", order.Select(k =>
                values.ContainsKey(k)
                    ? values[k].val.PadLeft(columnWidth)
                    : "".PadLeft(columnWidth)
            ));
            string mods = string.Join("", order.Select(k =>
                values.ContainsKey(k)
                    ? $"({values[k].mod})".PadLeft(columnWidth)
                    : "".PadLeft(columnWidth)
            ));

            return $"{header[1..]}\n{numbers[2..]}\n{mods[1..]}";
        }
    
    }

}
