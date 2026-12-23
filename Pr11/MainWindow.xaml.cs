using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Pr11
{
    public partial class MainWindow : Window
    {
        private readonly DocumentFacade _facade;
        private string _currentFolderPath;
        private DocumentItem _currentDocument;
        private string _originalContent; 

        public MainWindow()
        {
            InitializeComponent();
            _facade = new DocumentFacade();
        }

        private void UpdateRole()
        {
            if (_facade == null) return;

            if (CbRole.SelectedItem is ComboBoxItem item)
            {
                string role = item.Content.ToString() == "Гость" ? "Guest" : "Editor";
                _facade.SetUserRole(role);

                if (!string.IsNullOrEmpty(_currentFolderPath))
                {
                    LoadFileList();
                }
            }
        }

        private void BtnSelectFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog();
            if (dialog.ShowDialog() == true)
            {
                _currentFolderPath = dialog.FolderName;
                LblPath.Text = $"Выбрано: {System.IO.Path.GetFileName(_currentFolderPath)}";
                LblStatus.Text = "Загрузка списка...";
                LbDocuments.ItemsSource = null;
                TbContent.Text = "";
                ResetEditMode();

                LoadFileList();
            }
        }

        private void LoadFileList()
        {
            try
            {
                var docs = _facade.GetAvailableDocuments(_currentFolderPath);
                LbDocuments.ItemsSource = docs;
                LblStatus.Text = $"Найдено документов: {docs.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CbRole_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TbContent == null || LblStatus == null || _facade == null) return;

            if (e.RemovedItems.Count > 0)
            {
                var result = MessageBox.Show(
                    "Смена режима доступа изменит права на файлы.\nПродолжить?",
                    "Подтверждение смены режима",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    CbRole.SelectionChanged -= CbRole_SelectionChanged;
                    CbRole.SelectedItem = e.RemovedItems[0];
                    CbRole.SelectionChanged += CbRole_SelectionChanged;
                    return;
                }
            }

            UpdateRole();
            ResetEditMode();
            TbContent.Text = "";
            LblStatus.Text = "Роль изменена. Выберите файл.";
        }

        private void LbDocuments_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LbDocuments.SelectedItem is DocumentItem doc)
            {
                _currentDocument = doc;
                TbContent.Text = "";
                ResetEditMode();

                try
                {
                    string content = _facade.ReadDocument(doc.FullPath);
                    TbContent.Text = content;
                    LblStatus.Text = $"Открыт: {doc.FileName}";
                   
                    bool canEdit = IsEditorMode() && doc.Extension == ".txt";
                    BtnEdit.IsEnabled = canEdit;
                    BtnDelete.IsEnabled = true;
                }
                catch (UnauthorizedAccessException ex)
                {
                    LblStatus.Text = "ОШИБКА ДОСТУПА";
                    MessageBox.Show(ex.Message, "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch (Exception ex)
                {
                    LblStatus.Text = "Ошибка чтения";
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDocument == null) return;

            var result = MessageBox.Show(
                $"Вы собираетесь редактировать файл \"{_currentDocument.FileName}\".\n" +
                "При сохранении текущее содержимое будет перезаписано.\n\nПродолжить?",
                "Подтверждение редактирования",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            TbContent.IsReadOnly = false;
            _originalContent = TbContent.Text;

            BtnEdit.Visibility = Visibility.Collapsed;
            BtnSave.Visibility = Visibility.Visible;
            BtnSave.IsEnabled = true;  // ← ДОБАВЛЕНО
            BtnCancel.Visibility = Visibility.Visible;
            BtnCancel.IsEnabled = true;  // ← ДОБАВЛЕНО
            BtnDelete.IsEnabled = false;

            LblStatus.Text = "Режим редактирования. Внесите изменения и нажмите 'Сохранить'.";
            TbContent.Focus();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDocument == null) return;

            var result = MessageBox.Show(
                $"Файл \"{_currentDocument.FileName}\" будет перезаписан новыми данными.\n" +
                "Это действие нельзя отменить.\n\nСохранить изменения?",
                "Подтверждение перезаписи",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                _facade.SaveDocument(_currentDocument.FullPath, TbContent.Text);
                LblStatus.Text = $"Файл \"{_currentDocument.FileName}\" успешно сохранён.";
                MessageBox.Show("Файл успешно сохранён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LblStatus.Text = "Ошибка сохранения";
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ResetEditMode();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            TbContent.Text = _originalContent;
            ResetEditMode();
            LblStatus.Text = "Редактирование отменено.";
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDocument == null) return;

            var result = MessageBox.Show(
                $"Файл \"{_currentDocument.FileName}\" будет УДАЛЁН с диска безвозвратно.\n\n" +
                "Вы уверены, что хотите удалить этот файл?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                _facade.DeleteDocument(_currentDocument.FullPath);
                LblStatus.Text = $"Файл \"{_currentDocument.FileName}\" удалён.";
                MessageBox.Show("Файл успешно удалён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                TbContent.Text = "";
                _currentDocument = null;
                BtnEdit.IsEnabled = false;
                BtnDelete.IsEnabled = false;

                LoadFileList();
            }
            catch (Exception ex)
            {
                LblStatus.Text = "Ошибка удаления";
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool IsEditorMode()
        {
            return CbRole.SelectedItem is ComboBoxItem item && item.Content.ToString() == "Редактор";
        }

        private void ResetEditMode()
        {
            TbContent.IsReadOnly = true;
            BtnEdit.Visibility = Visibility.Visible;
            BtnEdit.IsEnabled = false;
            BtnSave.Visibility = Visibility.Collapsed;
            BtnSave.IsEnabled = false;  
            BtnCancel.Visibility = Visibility.Collapsed;
            BtnCancel.IsEnabled = false;  
            BtnDelete.IsEnabled = false;
        }
    }
}