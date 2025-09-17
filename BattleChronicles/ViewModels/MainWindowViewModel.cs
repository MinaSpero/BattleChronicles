using BattleChronicles.Models;
using System;
using System.Collections.ObjectModel;

namespace BattleChronicles.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private ObservableCollection<CharacterItem> _charactersList;
        public ObservableCollection<CharacterItem> CharactersList
        {
            get { return _charactersList; }
            set { SetProperty(ref _charactersList, value); }
        }

        private string _newName;
        public string NewName
        {
            get { return _newName; }
            set { SetProperty(ref _newName, value); }
        }
        private int? _newHP;
        public int? NewHP
        {
            get { return _newHP; }
            set 
            {
                if (!(value is null))
                    SetProperty(ref _newHP, value); 
            }
        }
        private string _newAC;
        public string NewAC
        {
            get { return _newAC; }
            set { SetProperty(ref _newAC, value); }
        }
        private bool _newIsHero;
        public bool NewIsHero
        {
            get { return _newIsHero; }
            set { SetProperty(ref _newIsHero, value); }
        }

        public MainWindowViewModel() 
        { 
            CharactersList = new ObservableCollection<CharacterItem>();
            NewName = "";
            NewAC = "";
            NewHP = 0;
            NewIsHero = false;
        }
        public void AddCharacter()
        {
            CharacterItem character = new CharacterItem(NewName, (int)NewHP, NewAC, NewIsHero);
            character.InitiativeChanged += sortCharactersToInit;
            CharactersList.Insert(0, character);

            if (NewIsHero)
            {
                NewName = "";
                NewAC = "";
                NewHP = 0;
                NewIsHero = false;
            }
        }

        private void sortCharactersToInit(object sender, EventArgs args)
        {
            int oldIndex = CharactersList.IndexOf((CharacterItem)sender);
            if (oldIndex < 0) return;

            // ищем новое место
            int newIndex = 0;
            while (newIndex < CharactersList.Count)
            {
                if (CharactersList[newIndex] == (CharacterItem)sender)
                {
                    newIndex++;
                    continue;
                }

                if (CharactersList[newIndex].Initiative < ((CharacterItem)sender).Initiative)
                    break;

                newIndex++;
            }

            // если индекс изменился — перемещаем
            if (newIndex != oldIndex)
            {
                CharactersList.Move(oldIndex, newIndex > oldIndex ? newIndex - 1 : newIndex);
            }
        }
    }

}
