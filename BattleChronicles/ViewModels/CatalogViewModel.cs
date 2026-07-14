using BattleChronicles.Models;
using BattleChronicles.Views;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Tmds.DBus.Protocol;

namespace BattleChronicles.ViewModels
{
    public class CatalogViewModel : ViewModelBase
    {
        private string _dictionaryPath;
        private ObservableCollection<CharacterItem> _catalog;
        public ObservableCollection<CharacterItem> Catalog
        {
            get { return _catalog; }
            set { SetProperty(ref _catalog, value); }
        }
        private CharacterItem _selectedCharacterItem;
        public CharacterItem SelectedCharacterItem
        {
            get { return _selectedCharacterItem; }
            set { SetProperty(ref _selectedCharacterItem, value); }
        }
        private ObservableCollection<CharacterItem> _filteredCatalog;
        public ObservableCollection<CharacterItem> FilteredCatalog
        {
            get { return _filteredCatalog; }
            set { SetProperty(ref _filteredCatalog, value); }
        }
        private string _searchedText;
        public string SearchText
        {
            get { return _searchedText; }
            set { SetProperty(ref _searchedText, value); ApplyFilter(); }
        }

        public event EventHandler AddSelectedToBattleEvent;


        public CatalogViewModel()
        {
            //_dictionaryPath = Path.Combine(Directory.GetCurrentDirectory(), "dictionary.json");
            _dictionaryPath = "dictionary.json";
            FilteredCatalog = new ObservableCollection<CharacterItem>();
            Catalog = new ObservableCollection<CharacterItem>();
            Catalog.CollectionChanged += charactersList_CollectionChanged;
            
            openCatalogFromFile(_dictionaryPath);
        }


        public void AddToCatalog(CharacterItem item)
        {
            Catalog.Add(new CharacterItem(item));
            saveToFile();
        }

        public void AddToBattle()
        {
            AddSelectedToBattleEvent?.Invoke(SelectedCharacterItem, EventArgs.Empty);
        }
        private void openCatalogFromFile(string path)
        {
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    var newList = JsonSerializer.Deserialize<ObservableCollection<CharacterItem>>(json);
                    if (newList != null) foreach (var character in newList) Catalog.Add(character);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }
        }

        private void saveToFile()
        {
            try
            {
                string json = JsonSerializer.Serialize(Catalog);
                File.WriteAllText(_dictionaryPath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
        }

        private void deleteCharacterItem(object sender, EventArgs args)
        {
            Catalog.Remove((CharacterItem)sender);
            saveToFile();
        }

        private void characterCopy(object sender, EventArgs args)
        {
            Catalog.Add(new CharacterItem(sender as CharacterItem));
            saveToFile();
        }
        private void character_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            saveToFile();
            ApplyFilter();
        }

        private void charactersList_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (CharacterItem item in e.NewItems)
                {
                    item.PropertyChanged += character_PropertyChanged;
                    item.DeleteCharacterItemEvent += deleteCharacterItem;
                    item.CopyCharacterItemEvent += characterCopy;
                }
            }

            if (e.OldItems != null)
            {
                foreach (CharacterItem item in e.OldItems)
                {
                    item.PropertyChanged -= character_PropertyChanged;
                    item.DeleteCharacterItemEvent -= deleteCharacterItem;
                    item.CopyCharacterItemEvent -= characterCopy;
                }
            }

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            FilteredCatalog.Clear();
            var filtered = string.IsNullOrEmpty(SearchText)
                ? _catalog.OrderBy(p => p.Name)
                : _catalog.Where(p => p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).OrderBy(p => p.Name);

            foreach (var character in filtered)
                FilteredCatalog.Add(character);
        }
    }
}
