using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using BattleChronicles.Models;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using BattleChronicles.Views;
using System.Runtime.ConstrainedExecution;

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

        private int _roundCount;
        public int RoundCount
        {
            get { return _roundCount; }
            set{ SetProperty(ref _roundCount, value); }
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

            RoundCount = 0;

            NewName = "";
            NewAC = "";
            NewHP = 0;
            NewIsHero = false;
        }
        public void AddCharacter()
        {
            CharacterItem character = new CharacterItem(NewName, (int)NewHP, NewAC, NewIsHero);
            character.InitiativeChangedEvent += sortCharactersToInit;
            character.DeleteCharacterItemEvent += deleteCharacterItem;
            CharactersList.Add(character);

            if (NewIsHero)
            {
                NewName = "";
                NewAC = "";
                NewHP = 0;
                NewIsHero = false;
            }
        }

        public void NewRound()
        {
            RoundCount++;
        }

        public void DeleteAllEnemies()
        {
            List<CharacterItem> enemiesToDelete = CharactersList.Where(x => x.IsHero == false).ToList();
            foreach (var character in enemiesToDelete)
            {
                CharactersList.Remove(character);
            }
        }

        public void HealAll()
        {
            foreach (var character in CharactersList)
            {
                character.HP = character.MaxHP;
                character.TempHP = 0;
            }
            ResetFight();
        }

        public void ResetFight()
        {
            RoundCount = 0;
            foreach (var character in CharactersList.ToList())
            {
                character.Initiative = 0;
                character.LastCalc = String.Empty;
            }
        }

        public async Task SaveParty()
        {
            FilePickerFileType type = new FilePickerFileType("json")
            {
                Patterns = new[] { "*.json" },
            };
            var _mainWindow = ((IClassicDesktopStyleApplicationLifetime)Application.Current.ApplicationLifetime).MainWindow;
            var file = await _mainWindow.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Сохранить партию",
                SuggestedFileName = $"NewParty (BC)",
                DefaultExtension = "json",
                FileTypeChoices = new List<FilePickerFileType> { type }

            });

            if (file is not null)
            {
                string saveContent = JsonSerializer.Serialize(CharactersList);
                await using var stream = await file.OpenWriteAsync();
                using var streamWriter = new StreamWriter(stream);
                await streamWriter.WriteLineAsync(saveContent);

                var success = MessageBoxManager.GetMessageBoxStandard(
                        "Успех!",
                        "Партия была успешно сохранена.",
                        ButtonEnum.Ok,
                        Icon.Success);
                await success.ShowWindowDialogAsync(_mainWindow);
            }
        }

        public async Task OpenParty()
        {
            FilePickerFileType type = new FilePickerFileType("json")
            {
                Patterns = new[] { "*.json" },
            };
            var _mainWindow = ((IClassicDesktopStyleApplicationLifetime)Application.Current.ApplicationLifetime).MainWindow;
            var files = await _mainWindow.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Открыть партию",
                AllowMultiple = false,
                FileTypeFilter = [type]
            });

            foreach (var file in files)
            {
                try
                {
                    using (FileStream fs = new FileStream(file.TryGetLocalPath(), FileMode.OpenOrCreate))
                    {
                        ObservableCollection<CharacterItem> savedList = await JsonSerializer.DeserializeAsync<ObservableCollection<CharacterItem>>(fs);
                        if (savedList != null)
                        {
                            foreach (var character in savedList)
                            {
                                character.InitiativeChangedEvent += sortCharactersToInit;
                                character.DeleteCharacterItemEvent += deleteCharacterItem;
                                CharactersList.Add(character);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    var error = MessageBoxManager.GetMessageBoxStandard(
                    "Ошибка!",
                    "Не удалось открыть файл партии.",
                    ButtonEnum.Ok,
                    Icon.Error);
                    await error.ShowWindowDialogAsync(_mainWindow);
                }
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

        private void deleteCharacterItem(object sender, EventArgs args)
        {
            CharactersList.Remove((CharacterItem)sender);
        }
    }

}
