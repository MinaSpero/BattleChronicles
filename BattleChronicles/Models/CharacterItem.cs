using Avalonia.Controls;
using BattleChronicles.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleChronicles.Models
{
    public class CharacterItem : ObservableObject
    {
        private string _name;
        public string Name 
        {
            get { return _name; }
            set { SetProperty(ref _name, value); }
        }

        private int? _initiative;
        public int? Initiative
        {
            get { return _initiative; }
            set
            {
                if (!(value is null))
                {
                    SetProperty(ref _initiative, value);
                    InitiativeChangedEvent?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private string _ac;
        public string AC
        {
            get { return _ac; }
            set { SetProperty(ref _ac, value); }
        }

        private int? _hp;
        public int? HP
        {
            get { return _hp; }   
            set { if (!(value is null)) SetProperty(ref _hp, value); }
        }

        private int? _maxHP;
        public int? MaxHP
        {
            get { return _maxHP; }
            set { if (!(value is null)) SetProperty(ref _maxHP, value); }
        }

        public int? _tempHP;
        public int? TempHP
        {
            get { return _tempHP; }
            set { if (!(value is null)) SetProperty(ref _tempHP, value); }
        }

        private string _note;
        public string Note
        {
            get { return _note; }
            set { SetProperty(ref _note, value); }
        }

        private string _description;
        public string Description
        {
            get { return _description; }
            set { SetProperty(ref _description, value); }
        }

        private bool _isHero;
        public bool IsHero
        {
            get { return _isHero; }
            set { SetProperty(ref _isHero, value); }
        }

        private string _editString;
        public string EditString
        {
            get { return _editString; }
            set { SetProperty(ref _editString, value); }
        }
        private string _lastCalc;
        public string LastCalc
        {
            get { return _lastCalc; }
            set { SetProperty(ref _lastCalc, value); }
        }

        public event EventHandler InitiativeChangedEvent;
        public event EventHandler DeleteCharacterItemEvent;
        public event EventHandler CopyCharacterItemEvent;
        public event EventHandler SaveToCatalogCharacterItemEvent;
        public event EventHandler QuickOperationStartEvent;
        public event EventHandler<CharacterActionEventArgs>? QuickOperationFinishEvent;

        public CharacterItem(string name, int hp, string ac, bool isHero = false)
        {
            Name = name;
            Initiative = 0;
            AC = ac;
            HP = hp;
            MaxHP = hp;
            TempHP = 0;
            IsHero = isHero;
            Note = string.Empty;
            Description = string.Empty;
            EditString = string.Empty;
            LastCalc = string.Empty;
        }

        public CharacterItem(CharacterItem item)
        {
            Name = item.Name;
            Initiative = 0;
            AC = item.AC;
            HP = item.MaxHP;
            MaxHP = item.MaxHP;
            TempHP = 0;
            IsHero = item.IsHero;
            Note = string.Empty;
            Description = item.Description;
            EditString = string.Empty;
            LastCalc = string.Empty;

        }

        public CharacterItem()
        {

        }

        public void Damage()
        {
            if (String.IsNullOrEmpty(EditString)) return;

            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);

            int val = getIntFromEditAndClear();

            if (TempHP > 0)
            {
                int tempVal = val;
                if (tempVal < TempHP) TempHP -= tempVal;
                else
                {
                    tempVal -= (int)TempHP;
                    TempHP = 0;
                    HP -= tempVal;
                }
            }
            else HP -= val;

            string addNote = "";
            if (HP <= 0 && MaxHP + HP > 0)
            {
                HP = 0;
                addNote = " и УМИРАЕТ";
            }
            if (HP < 0)
            {
                addNote = " и УМИРАЕТ НАСОВСЕМ";
            }
            finishQuickOperation(LogEntryType.Damage, val.ToString()+addNote);
        }

        public void Heal()
        {
            if (String.IsNullOrEmpty(EditString)) return;

            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            int val = getIntFromEditAndClear();
            HP = HP + val > MaxHP ? MaxHP : HP + val;
            finishQuickOperation(LogEntryType.Heal, val.ToString());
        }

        public void HealFull()
        {
            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            HP = MaxHP;
            TempHP = 0;
            finishQuickOperation(LogEntryType.Heal, "здоровье восстановлено");
        }

        public void SetTempHP()
        {
            if (String.IsNullOrEmpty(EditString)) return;

            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            int val = getIntFromEditAndClear();
            TempHP = val;
            finishQuickOperation(LogEntryType.TempHpSet, val.ToString());
        }

        public void SetNote()
        {
            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            Note = EditString;
            EditString = string.Empty;
            finishQuickOperation(LogEntryType.Info, Note);
        }

        public void Edit()
        {
            Window editCharacter = new EditCharacterWindow()
            {
                DataContext = this,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            editCharacter.Show();
        }
        public void EditSimple()
        {
            Window editCharacterSimple = new EditCharacterSimpleWindow()
            {
                DataContext = this,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            editCharacterSimple.Show();
        }

        public void Delete()
        {
            DeleteCharacterItemEvent?.Invoke(this, EventArgs.Empty);
        }

        public void Copy()
        {
            CopyCharacterItemEvent?.Invoke(this, EventArgs.Empty);
        }

        private int getIntFromEditAndClear()
        {
            int val = StatHelper.Parse(EditString, out string log);
            _lastCalc = log;
            EditString = string.Empty;
            return val;
        }

        private void finishQuickOperation(LogEntryType action, string val)
        {
            string actionString = action switch
            {
                LogEntryType.Heal => "Лечение",
                LogEntryType.TempHpSet => "Временные ХП",
                LogEntryType.Damage => "Урон",
                _ => ""
            };
            if ( action == LogEntryType.Info ) LastCalc = val;
            else LastCalc = $"{actionString}:\n{LastCalc}";

            string actionForLogString = action switch
            {
                LogEntryType.Heal => " получает лечение",
                LogEntryType.TempHpSet => " получает временные ХП",
                LogEntryType.Damage => " получает урон",
                _ => ""
            };

            if (val != "")
            {
                string message = $"{Name}{actionForLogString}: {val}";
                QuickOperationFinishEvent?.Invoke(this, new CharacterActionEventArgs(action, message));
            }
        }

        public void FormatSelectedStats(object? parameter)
        {
            if (parameter is not Avalonia.Controls.TextBox textBox)
                return;

            string selected = string.IsNullOrWhiteSpace(textBox.SelectedText)
                ? textBox.Text ?? ""
                : textBox.SelectedText;

            string formatted = StatHelper.FormatStats(selected);

            if (!string.IsNullOrWhiteSpace(textBox.SelectedText))
            {
                int start = textBox.SelectionStart;
                int end = textBox.SelectionEnd;
                if (end < start) (end, start) = (start, end);
                textBox.Text = textBox.Text.Remove(start, end - start).Insert(start, formatted);
                textBox.SelectionStart = start;
                textBox.SelectionEnd = start + formatted.Length;
            }
            else
            {
                textBox.Text = formatted;
            }
        }

        public void FormatSelectedToUpper(object? parameter)
        {
            if (parameter is not Avalonia.Controls.TextBox textBox)
                return;

            string selected = string.IsNullOrWhiteSpace(textBox.SelectedText)
                ? textBox.Text ?? ""
                : textBox.SelectedText;

            string formatted = selected.ToUpper();

            if (!string.IsNullOrWhiteSpace(textBox.SelectedText))
            {
                int start = textBox.SelectionStart;
                int end = textBox.SelectionEnd;
                if (end < start) (end, start) = (start, end);
                textBox.Text = textBox.Text.Remove(start, end - start).Insert(start, formatted);
                textBox.SelectionStart = start;
                textBox.SelectionEnd = start + formatted.Length;
            }
            else
            {
                textBox.Text = formatted;
            }
        }

        public void FormatSelectedToLower(object? parameter)
        {
            if (parameter is not Avalonia.Controls.TextBox textBox)
                return;

            string selected = string.IsNullOrWhiteSpace(textBox.SelectedText)
                ? textBox.Text ?? ""
                : textBox.SelectedText;

            string formatted = selected.ToLower();

            if (!string.IsNullOrWhiteSpace(textBox.SelectedText))
            {
                int start = textBox.SelectionStart;
                int end = textBox.SelectionEnd;
                if (end < start) (end, start) = (start, end);
                textBox.Text = textBox.Text.Remove(start, end - start).Insert(start, formatted);
                textBox.SelectionStart = start;
                textBox.SelectionEnd = start + formatted.Length;
            }
            else
            {
                textBox.Text = formatted;
            }
        }
    
        public void SaveToCatalog()
        {
            SaveToCatalogCharacterItemEvent?.Invoke(this, EventArgs.Empty);
        }
    }
}
