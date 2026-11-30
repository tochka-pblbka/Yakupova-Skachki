using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.Common;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Windows;

namespace Yakupova_Skachki
{
    public partial class AddEditRaceWindow : Window
    {
        private readonly int? raceId;

        public AddEditRaceWindow(Races race = null)
        {
            InitializeComponent();
            using (var db = new Yakupova_Skachki3Entities())
            {
                CbCompetition.ItemsSource = db.Competitions.ToList();
                CbHorse.ItemsSource = db.Horses.ToList();
                CbJockey.ItemsSource = db.Jockeys.ToList();
            }
            if (race == null) return;

            raceId = race.RaceID;
            Title = "Добавление участника";
            TbRaceNumber.Text = race.RaceNumber.ToString();
            CbCompetition.SelectedValue = race.CompetitionID;
            CbCompetition.IsEnabled = false;
            TbRaceNumber.IsReadOnly = true;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!Login.IsAdmin) return;
            if (!(CbCompetition.SelectedValue is int competitionId)
                || !(CbHorse.SelectedValue is int horseId) || !(CbJockey.SelectedValue is int jockeyId))
            {
                ShowError("Выберите соревнование, лошадь и жокея.");
                return;
            }
            if (!int.TryParse(TbRaceNumber.Text, out int number) || number <= 0)
            {
                ShowError("Номер заезда должен быть положительным целым числом.");
                return;
            }
            try
            {
                SaveEntry(raceId, competitionId, number, horseId, jockeyId);
                DialogResult = true;
            }
            catch (ValidationException ex) { ShowError(ex.Message); }
            catch (DbUpdateException) { ShowSaveFailure(); }
            catch (EntityException) { ShowSaveFailure(); }
            catch (DbException) { ShowSaveFailure(); }
        }

        internal static void SaveEntry(int? raceId, int competitionId, int number, int horseId, int jockeyId)
        {
            using (var db = new Yakupova_Skachki3Entities())
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var competition = db.Competitions.Find(competitionId);
                var horse = db.Horses.Find(horseId);
                var jockey = db.Jockeys.Find(jockeyId);
                if (competition == null || horse == null || jockey == null)
                    throw new ValidationException("Соревнование, лошадь или жокей больше недоступны.");
                if (horse.BirthDate.Date > competition.EventDate.Date || jockey.BirthDate.Date > competition.EventDate.Date)
                    throw new ValidationException("Лошадь и жокей должны быть рождены к дате соревнования.");

                Races race;
                if (raceId.HasValue)
                {
                    race = db.Races.Find(raceId.Value);
                    if (race == null || race.CompetitionID != competitionId || race.RaceNumber != number)
                        throw new ValidationException("Данные заезда изменились. Откройте его заново.");
                    if (db.Races.Any(other => other.CompetitionID == competitionId && other.RaceNumber == number && other.RaceID != race.RaceID))
                        throw new ValidationException("У этого соревнования несколько записей заезда с таким номером. Состав заезда нельзя изменить.");
                    if (db.RaceEntries.Any(entry => entry.RaceID == raceId.Value && entry.HorseID == horseId))
                        throw new ValidationException("Эта лошадь уже заявлена на этот заезд.");
                    if (db.RaceEntries.Any(entry => entry.RaceID == raceId.Value && entry.JockeyID == jockeyId))
                        throw new ValidationException("Этот жокей уже заявлен на этот заезд с другой лошадью.");
                    if (db.Results.Any(result => result.RaceID == raceId.Value))
                        throw new ValidationException("Нельзя добавить участника после внесения результатов заезда.");
                }
                else
                {
                    if (number <= 0)
                        throw new ValidationException("Номер заезда должен быть положительным целым числом.");
                    if (db.Races.Any(other => other.CompetitionID == competitionId && other.RaceNumber == number))
                        throw new ValidationException("Заезд с таким номером уже есть. Чтобы добавить участника, откройте заезд в журнале.");
                    race = db.Races.Add(new Races { CompetitionID = competitionId, RaceNumber = number });
                }
                db.RaceEntries.Add(new RaceEntries { Races = race, HorseID = horseId, JockeyID = jockeyId });
                db.SaveChanges();
                transaction.Commit();
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, "Проверка заявки", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void ShowSaveFailure()
        {
            ShowError("Не удалось сохранить заявку. Проверьте подключение или повторите после обновления данных.");
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
