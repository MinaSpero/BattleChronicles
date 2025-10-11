using Avalonia.Controls;
using BattleChronicles.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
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
        public event EventHandler QuickOperationStartEvent;
        public event EventHandler<HpChangedEventArgs>? HpChanged;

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

        public CharacterItem()
        {

        }

        public void Damage()
        {
            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);

            int val = getIntFromEditAndClear();
            finishHpOperation(LogEntryType.Damage, val);

            if (TempHP > 0)
            {
                if (val < TempHP) TempHP -= val;
                else
                {
                    val -= (int)TempHP;
                    TempHP = 0;
                    HP -= val;
                }
            }
            else HP -= val;
            if (HP < 0 && MaxHP + HP > 0) HP = 0;
        }

        public void Heal()
        {
            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            int val = getIntFromEditAndClear();
            finishHpOperation(LogEntryType.Heal, val);
            HP = HP + val > MaxHP ? MaxHP : HP + val;
        }

        public void SetTempHP()
        {
            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            int val = getIntFromEditAndClear();
            finishHpOperation(LogEntryType.TempHpSet, val);
            TempHP = val;
        }

        public void SetNote()
        {
            QuickOperationStartEvent?.Invoke(this, EventArgs.Empty);
            Note = EditString;
            EditString = string.Empty;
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
        
        public void Delete()
        {
            DeleteCharacterItemEvent?.Invoke(this, EventArgs.Empty);
        }

        private int getIntFromEditAndClear()
        {
            int val = DamageParser.Parse(EditString, out string log);
            _lastCalc = log;
            EditString = string.Empty;
            return val;
        }

        private void finishHpOperation(LogEntryType hpAction, int val)
        {
            string actionString = hpAction switch
            {
                LogEntryType.Heal => "Лечение",
                LogEntryType.TempHpSet => "Временные ХП",
                LogEntryType.Damage => "Урон",
                _ => ""
            };
            LastCalc = $"{actionString}:\n{LastCalc}";

            HpChanged?.Invoke(this, new HpChangedEventArgs(hpAction, val));
        }
    }
}
