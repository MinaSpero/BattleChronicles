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
using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;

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

        private readonly Stack<string> _undoStack = new();
        private readonly Stack<string> _redoStack = new();
        private const int _maxUndoStates = 30;
        public bool CanUndo
        {
            get { return _undoStack.Count > 0; }
        }
        public bool CanRedo
        {
            get { return _redoStack.Count > 0; }
        }

        public IRelayCommand UndoCommand { get; }
        public IRelayCommand RedoCommand { get; }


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
            CharactersList.CollectionChanged += charactersList_CollectionChanged;

            RoundCount = 0;

            NewName = "";
            NewAC = "";
            NewHP = 0;
            NewIsHero = false;

            TempSaveFile = Path.Combine(Directory.GetCurrentDirectory(), "temp.json");

            UndoCommand = new RelayCommand(Undo, () => CanUndo);
            RedoCommand = new RelayCommand(Redo, () => CanRedo);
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
                    restoreSnapshot(json);
                }

            }
        }

        public void AddCharacter()
        {
            saveSnapshotForUndo();
            CharacterItem character = new CharacterItem(NewName, (int)NewHP, NewAC, NewIsHero);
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
            saveSnapshotForUndo();
            RoundCount++;
            writeTempSaveFile();
        }

        public void DeleteAllEnemies()
        {
            saveSnapshotForUndo();
            List<CharacterItem> enemiesToDelete = CharactersList.Where(x => x.IsHero == false).ToList();
            foreach (var character in enemiesToDelete)
            {
                CharactersList.Remove(character);
            }
        }

        public void HealAll()
        {
            ResetFight();
            foreach (var character in CharactersList)
            {
                character.HP = character.MaxHP;
                character.TempHP = 0;
            }
        }

        public void ResetFight()
        {
            saveSnapshotForUndo();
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
                            saveSnapshotForUndo();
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
            saveSnapshotForUndo();
            CharactersList.Remove((CharacterItem)sender);
        }
        private void writeTempSaveFile()
        {
            Debug.WriteLine($"Временный файл перезаписан.");
            File.WriteAllText(TempSaveFile, createSnapshot());
        }

        private void charactersList_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (CharacterItem item in e.NewItems)
                {
                    item.InitiativeChangedEvent += sortCharactersToInit;
                    item.DeleteCharacterItemEvent += deleteCharacterItem;
                    item.PropertyChanged += character_PropertyChanged;
                    item.QuickHpOperationStartEvent += backupCharacterState;
                }
            }

            if (e.OldItems != null)
            {
                foreach (CharacterItem item in e.OldItems)
                {
                    item.InitiativeChangedEvent -= sortCharactersToInit;
                    item.DeleteCharacterItemEvent -= deleteCharacterItem;
                    item.PropertyChanged -= character_PropertyChanged;
                    item.QuickHpOperationStartEvent -= backupCharacterState;

                }
            }

            writeTempSaveFile();
        }

        private void character_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            writeTempSaveFile();
        }
        private void backupCharacterState(object sender, EventArgs args)
        {
            saveSnapshotForUndo();
        }

        // Система undo-redo
        private string createSnapshot()
        {
            var state = new AppState
            {
                RoundCount = this.RoundCount,
                CharactersList = this.CharactersList.ToList() 
            };

            string json = JsonSerializer.Serialize(state);

            return json;
        }

        private void restoreSnapshot(string json)
        {
            var restored = JsonSerializer.Deserialize<AppState>(json);

            if (restored != null)
            {
                // Восстанавливаем раунд
                this.RoundCount = restored.RoundCount;

                // Восстанавливаем список
                CharactersList.Clear();
                foreach (var c in restored.CharactersList)
                    CharactersList.Add(c);
            }
        }
        
        private void saveSnapshotForUndo()
        {
            _undoStack.Push(createSnapshot());

            _redoStack.Clear(); // если хочешь "чистый" Redo после нового действия
            Debug.WriteLine($"Состояние записано. В стеке {_undoStack.Count} состояний.");

            // Ограничение по размеру:
            if (_undoStack.Count > _maxUndoStates)
            {
                // Удаляем самый старый
                var temp = _undoStack.Reverse().Skip(1).Reverse().ToList();
                _undoStack.Clear();
                foreach (var j in temp)
                    _undoStack.Push(j);
            }

            UndoCommand.NotifyCanExecuteChanged();
            RedoCommand.NotifyCanExecuteChanged();
        }

        public void Undo()
        {
            if (_undoStack.Count == 0) return;
            Debug.WriteLine($"Отмена");

            // Сохраняем текущее состояние в Redo
            _redoStack.Push(createSnapshot());

            // Достаём последний снимок
            restoreSnapshot(_undoStack.Pop());

            UndoCommand.NotifyCanExecuteChanged();
            RedoCommand.NotifyCanExecuteChanged();
        }

        public void Redo()
        {
            if (_redoStack.Count == 0) return;
            Debug.WriteLine($"Повторить");

            // Перед Redo сохраним текущее состояние
            _undoStack.Push(createSnapshot());

            restoreSnapshot(_redoStack.Pop());

            UndoCommand.NotifyCanExecuteChanged();
            RedoCommand.NotifyCanExecuteChanged();
        }
    }

}
