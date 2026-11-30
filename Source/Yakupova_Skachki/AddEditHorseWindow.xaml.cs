using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Yakupova_Skachki
{
    /// <summary>
    /// Логика взаимодействия для AddEditHorseWindow.xaml
    /// </summary>
    public partial class AddEditHorseWindow : Window
    {
        private Horses _currentHorse;

        // Передаем null, если добавление, или объект, если редактирование
        public AddEditHorseWindow(Horses horse)
        {
            InitializeComponent();

            // Загружаем список владельцев для ComboBox
            CbOwner.ItemsSource = Yakupova_Skachki3Entities.GetContext().Owners.ToList();

            if (horse != null)
            {
                _currentHorse = horse;
                Title = "Редактирование лошади";
                TbName.Text = _currentHorse.Name;
                DpBirthDate.SelectedDate = _currentHorse.BirthDate;
               

                // Устанавливаем пол
                foreach (ComboBoxItem item in CbGender.Items)
                {
                    if (item.Content.ToString() == _currentHorse.Gender)
                    {
                        CbGender.SelectedItem = item;
                        break;
                    }
                }
                CbOwner.SelectedValue = _currentHorse.OwnerID;
            }
            else
            {
                Title = "Добавление лошади";
                DpBirthDate.SelectedDate = DateTime.Now;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!Login.IsAdmin) return;
            // 1. Проверка на заполнение
            if (string.IsNullOrWhiteSpace(TbName.Text) || DpBirthDate.SelectedDate == null || CbGender.SelectedItem == null || CbOwner.SelectedItem == null)
            {
                MessageBox.Show("Заполните все обязательные поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Horses values;
            try
            {
                values = HorsesAddLogic.CreateHorse(TbName.Text.Trim(),
                    ((ComboBoxItem)CbGender.SelectedItem).Content.ToString(), DpBirthDate.SelectedDate.Value);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message);
                return;
            }

            values.OwnerID = (int)CbOwner.SelectedValue;
            string error;
            try { error = SaveHorse(_currentHorse?.HorseID, values); }
            catch (System.Data.Entity.Infrastructure.DbUpdateException) { error = "Не удалось сохранить лошадь. Проверьте данные и повторите попытку."; }
            catch (System.Data.Entity.Core.EntityException) { error = "Не удалось сохранить лошадь. Проверьте подключение к базе."; }
            catch (System.Data.Common.DbException) { error = "Не удалось сохранить лошадь. Проверьте подключение к базе."; }
            if (error != null)
            {
                MessageBox.Show(this, error);
                return;
            }
            DialogResult = true;
        }

        internal static string SaveHorse(int? horseId, Horses values)
        {
            using (var db = new Yakupova_Skachki3Entities())
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                if (!db.Owners.Any(owner => owner.OwnerID == values.OwnerID))
                    return "Выбранный владелец больше недоступен.";
                if (db.Horses.Any(horse => horse.Name == values.Name && (horseId == null || horse.HorseID != horseId)))
                    return "Лошадь с такой кличкой уже есть в каталоге.";
                if (horseId.HasValue)
                {
                    var horse = db.Horses.Find(horseId.Value);
                    if (horse == null) return "Лошадь больше недоступна.";
                    if (db.RaceEntries.Any(entry => entry.HorseID == horseId.Value && entry.Races.Competitions.EventDate < values.BirthDate))
                        return "Дата рождения не может быть позже соревнования, на которое заявлена лошадь.";
                    horse.Name = values.Name;
                    horse.Gender = values.Gender;
                    horse.BirthDate = values.BirthDate;
                    horse.OwnerID = values.OwnerID;
                }
                else db.Horses.Add(values);
                db.SaveChanges();
                transaction.Commit();
                return null;
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
