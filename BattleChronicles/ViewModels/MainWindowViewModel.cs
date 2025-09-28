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
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Controls;

namespace BattleChronicles.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private Window _mainWindow;
        public string TempSaveFile;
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
            CharactersList.CollectionChanged += CharactersList_CollectionChanged;

            RoundCount = 0;

            NewName = "";
            NewAC = "";
            NewHP = 0;
            NewIsHero = false;

            TempSaveFile = Path.Combine(Directory.GetCurrentDirectory(), "temp.json");

        }
        public void AddCharacter()
        {
            CharacterItem character = new CharacterItem(NewName, (int)NewHP, NewAC, NewIsHero);
            CharactersList.Add(character);

            if (NewIsHero)
            {
                NewName = "";
                NewAC = "";
                NewHP = 0;
                NewIsHero = false;
            }
            //writeTempSaveFile();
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
            var file = await _mainWindow.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Сохранить партию",
                SuggestedFileName = $"NewParty (BC)",
                DefaultExtension = "json",
                FileTypeChoices = new List<FilePickerFileType> { type }

            });

            if (file is not null)
            {
                string saveContent = JsonSerializer.Serialize(_charactersList);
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
            int oldIndex = _charactersList.IndexOf((CharacterItem)sender);
            if (oldIndex < 0) return;

            // ищем новое место
            int newIndex = 0;
            while (newIndex < _charactersList.Count)
            {
                if (_charactersList[newIndex] == (CharacterItem)sender)
                {
                    newIndex++;
                    continue;
                }

                if (_charactersList[newIndex].Initiative < ((CharacterItem)sender).Initiative)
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
        private void writeTempSaveFile()
        {
            string saveContent = JsonSerializer.Serialize(_charactersList);
            File.WriteAllText(TempSaveFile, saveContent);
        }
        public async Task CheckCorrectLastExitAsync(Window owner)
        {
            _mainWindow = owner;
            if (File.Exists(TempSaveFile))
            {
                var msg = MessageBoxManager.GetMessageBoxStandard(
                        "Восстановление сессии",
                        "Предыдущий выход был совершен некорректно.\nВосстановить предыдущую сессию?",
                        ButtonEnum.YesNo,
                        Icon.Question);
                var res = await msg.ShowWindowDialogAsync(_mainWindow);
                if (res is ButtonResult.Yes)
                {
                    string json = File.ReadAllText(TempSaveFile);
                    var savedList = JsonSerializer.Deserialize<ObservableCollection<CharacterItem>>(json);

                    if (savedList != null)
                    {
                        foreach (var character in savedList)
                        {
                            CharactersList.Add(character);
                        }
                    }
                }

            }
        }

        private void CharactersList_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (CharacterItem item in e.NewItems)
                {
                    item.InitiativeChangedEvent += sortCharactersToInit;
                    item.DeleteCharacterItemEvent += deleteCharacterItem;
                    item.PropertyChanged += Character_PropertyChanged;
                }
            }

            if (e.OldItems != null)
            {
                foreach (CharacterItem item in e.OldItems)
                {
                    item.InitiativeChangedEvent -= sortCharactersToInit;
                    item.DeleteCharacterItemEvent -= deleteCharacterItem;
                    item.PropertyChanged -= Character_PropertyChanged;
                }
            }

            writeTempSaveFile();
        }

        private void Character_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            writeTempSaveFile();
        }


    }

}
