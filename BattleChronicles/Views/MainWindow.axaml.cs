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

        private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
        {
            if (_isClosingConfirmed || ((MainWindowViewModel)DataContext).CharactersList.Count == 0)
            {
                File.Delete(((MainWindowViewModel)DataContext).TempSaveFile);
                return; // второй вызов - пропускаем
            }

            else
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
                    await ((MainWindowViewModel)DataContext).SaveParty();
                    _isClosingConfirmed = true;
                    this.Close(); // теперь реально закрываем
                }
                else if (res == ButtonResult.No)
                {
                    _isClosingConfirmed = true;
                    this.Close();
                }
                else
                {
                    // Cancel - остаёмся в программе
                }
            }
        }

        private void TextBlock_ActualThemeVariantChanged(object? sender, System.EventArgs e)
        {
        }

        private void TextBlock_ActualThemeVariantChanged_1(object? sender, System.EventArgs e)
        {
        }
    }
}