using Avalonia.Controls;
using BattleChronicles.ViewModels;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia;
using System.IO;
using System.Text.Json;

namespace BattleChronicles.Views
{
    public partial class MainWindow : Window
    {
        private bool _isClosingConfirmed = false;

        public MainWindow()
        {
            InitializeComponent();
            this.Opened += async (_, __) =>
            {
                await ((MainWindowViewModel)DataContext).CheckCorrectLastExitAsync(this);
            };
            this.Closing += MainWindow_Closing;
        }

        private async  void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
        {
            if (_isClosingConfirmed)
                return; // второй вызов - пропускаем

            if (((MainWindowViewModel)DataContext).CharactersList.Count > 0)
            {
                // Останавливаем закрытие, пока пользователь не ответит
                e.Cancel = true;

                var msg = MessageBoxManager.GetMessageBoxStandard(
                    "Выход",
                    "Сохранить текущую сессию перед выходом?",
                    ButtonEnum.YesNoCancel,
                    MsBox.Avalonia.Enums.Icon.Question);

                var res = await msg.ShowWindowDialogAsync(this);

                if (res == ButtonResult.Yes)
                {
                    await((MainWindowViewModel)DataContext).SaveParty();
                    File.Delete(((MainWindowViewModel)DataContext).TempSaveFile);
                    _isClosingConfirmed = true;
                    this.Close(); // теперь реально закрываем
                }
                else if (res == ButtonResult.No)
                {
                    File.Delete(((MainWindowViewModel)DataContext).TempSaveFile);
                    _isClosingConfirmed = true;
                    this.Close();
                }
                else
                {
                    // Cancel - остаёмся в программе
                }
            }
        }
    }
}