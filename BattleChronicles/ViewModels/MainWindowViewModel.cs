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
        
        // лог
        private ObservableCollection<LogEntry> _battleLog;
        public ObservableCollection<LogEntry> BattleLog
        {
            get { return _battleLog; }
            set { SetProperty(ref _battleLog, value); }
        }
        public string LastLogEntry => BattleLog.LastOrDefault()?.Message ?? "·•••【 Добро пожаловать в Battle Chronicles! 】•••·";
        private BattleLogWindow? _logWindow;

        // список персонажей
        private ObservableCollection<CharacterItem> _charactersList;
        public ObservableCollection<CharacterItem> CharactersList
        {
            get { return _charactersList; }
            set { SetProperty(ref _charactersList, value); }
        }
        private CharacterItem _newCharacterItem;
        public CharacterItem NewCharacterItem
        {
            get { return _newCharacterItem; }
            set { SetProperty(ref _newCharacterItem, value); }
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
        public bool CanUndo => _undoStack.Count > 0; 
        public bool CanRedo => _redoStack.Count > 0;

        public IRelayCommand UndoCommand { get; }
        public IRelayCommand RedoCommand { get; }

        public MainWindowViewModel() 
        {
            BattleLog = new ObservableCollection<LogEntry>();

            CharactersList = new ObservableCollection<CharacterItem>();
            CharactersList.CollectionChanged += charactersList_CollectionChanged;

            NewCharacterItem = new CharacterItem("", 0, "");

            RoundCount = 0;

            TempSaveFile = Path.Combine(Directory.GetCurrentDirectory(), "temp.json");

            UndoCommand = new RelayCommand(Undo, () => _undoStack.Count > 0);
            RedoCommand = new RelayCommand(Redo, () => _redoStack.Count > 0);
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

        private void AddLog(string message, LogEntryType type)
        {
            BattleLog.Add(new LogEntry
            {
                Message = message,
                Type = type
            });
            OnPropertyChanged(nameof(LastLogEntry));
            Debug.WriteLine(message);
        }

        public void ShowLogWindow()
        {
            if (_logWindow == null || !_logWindow.IsVisible)
            {
                _logWindow = new BattleLogWindow
                {
                    DataContext = this
                };
                _logWindow.Closed += (_, _) => _logWindow = null;
                _logWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                _logWindow.Show();
            }
            else
            {
                _logWindow.Activate();
            }
        }

        public void AddCharacter()
        {
            saveSnapshotForUndo();
            string name = NewCharacterItem.Name;
            if (String.IsNullOrEmpty(name))
            {
                name = NewCharacterItem.IsHero ? "Герой" : "NPC";
            }
            CharactersList.Add(new CharacterItem(name, (int)NewCharacterItem.MaxHP, NewCharacterItem.AC, NewCharacterItem.IsHero));

            if (NewCharacterItem.IsHero)
            {
                NewCharacterItem = new CharacterItem("", 0, "");
            }
        }

        public void NewRound()
        {
            saveSnapshotForUndo();
            RoundCount++;

            AddLog($"➣ Раунд {RoundCount}", LogEntryType.Info);
            //writeTempSaveFile();
        }

        public void DeleteAllEnemies()
        {
            saveSnapshotForUndo();
            List<CharacterItem> enemiesToDelete = CharactersList.Where(x => x.IsHero == false).ToList();
            foreach (var character in enemiesToDelete)
            {
                CharactersList.Remove(character);
            }
            AddLog($"Все враги удалены", LogEntryType.Info);
        }

        public void HealAll()
        {
            saveSnapshotForUndo();
            foreach (var character in CharactersList)
            {
                character.HP = character.MaxHP;
                character.TempHP = 0;
            }
            AddLog($"Все вылечены", LogEntryType.Info);
            RoundCount = 0;
            foreach (var character in CharactersList.ToList())
            {
                character.Initiative = 0;
                character.LastCalc = String.Empty;
            }
            AddLog($"Инициатива сброшена", LogEntryType.Info);
            AddLog($"", LogEntryType.Info);
            AddLog($"》》》 Начало боя 《《《", LogEntryType.Info);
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
            AddLog($"Инициатива сброшена", LogEntryType.Info);
            AddLog($"", LogEntryType.Info);
            AddLog($"》》》 Начало боя 《《《", LogEntryType.Info);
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

        /*private void writeTempSaveFile()
        {
            Debug.WriteLine($"Временный файл перезаписан.");
            File.WriteAllText(TempSaveFile, createSnapshot());
        }*/

        private void charactersList_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (CharacterItem item in e.NewItems)
                {
                    item.InitiativeChangedEvent += sortCharactersToInit;
                    item.DeleteCharacterItemEvent += deleteCharacterItem;
                    //item.PropertyChanged += character_PropertyChanged;
                    item.QuickOperationStartEvent += characterHpChangeStarted;
                    item.HpChanged += characterHpChangeFinighed;
                }
            }

            if (e.OldItems != null)
            {
                foreach (CharacterItem item in e.OldItems)
                {
                    item.InitiativeChangedEvent -= sortCharactersToInit;
                    item.DeleteCharacterItemEvent -= deleteCharacterItem;
                    //item.PropertyChanged -= character_PropertyChanged;
                    item.QuickOperationStartEvent -= characterHpChangeStarted;
                    item.HpChanged -= characterHpChangeFinighed;
                }
            }

            //writeTempSaveFile();
        }

        /*private void character_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            //writeTempSaveFile();
        }*/
        private void characterHpChangeStarted(object sender, EventArgs args)
        {
            saveSnapshotForUndo();
        }
        private void characterHpChangeFinighed(object sender, HpChangedEventArgs args)
        {
            string actionString = args.Action switch
            {
                LogEntryType.Heal => "лечение",
                LogEntryType.TempHpSet => "временные ХП",
                LogEntryType.Damage => "урон",
                _ => ""
            };
            string message = $"{((CharacterItem)sender).Name} получает {actionString}: {args.HpValue}";
            AddLog(message, args.Action);
        }

        // Система undo-redo
        private string createSnapshot()
        {
            var state = new AppState
            {
                RoundCount = this.RoundCount,
                CharactersList = this.CharactersList.ToList(),
                BattleLog = this.BattleLog.ToList()
            };

            string json = JsonSerializer.Serialize(state);

            File.WriteAllText(TempSaveFile, json);
            Debug.WriteLine($"Временный файл перезаписан.");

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

                // Восстанавливаем лог
                BattleLog.Clear();
                foreach (var c in restored.BattleLog)
                    BattleLog.Add(c);
            }
        }
        
        private void saveSnapshotForUndo()
        {
            _undoStack.Push(createSnapshot());
            _redoStack.Clear(); // Очищение Redo после нового действия

            // Ограничение по размеру:
            if (_undoStack.Count > _maxUndoStates)
            {
                // Удаляем самый старый
                var temp = _undoStack.Reverse().Skip(1).Reverse().ToList();
                _undoStack.Clear();
                foreach (var j in temp)
                    _undoStack.Push(j);
            }
            Debug.WriteLine($"Состояние записано. В стеке {_undoStack.Count} состояний.");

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
