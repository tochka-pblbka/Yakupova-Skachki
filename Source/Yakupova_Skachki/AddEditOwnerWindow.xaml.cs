using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;

namespace Yakupova_Skachki
{
    public partial class AddEditOwnerWindow : Window
    {
        private readonly int? ownerId;

        public AddEditOwnerWindow(Owners owner = null)
        {
            InitializeComponent();
            if (owner == null) return;
            ownerId = owner.OwnerID;
            Title = "Редактирование владельца";
            TbLastName.Text = owner.LastName;
            TbFirstName.Text = owner.FirstName;
            TbPhone.Text = owner.Phone;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!Login.IsAdmin) return;
            string lastName = TbLastName.Text.Trim();
            string firstName = TbFirstName.Text.Trim();
            if (lastName.Length == 0 || firstName.Length == 0 || lastName.Length > 50 || firstName.Length > 50)
            {
                MessageBox.Show(this, "Введите имя и фамилию. Каждое поле должно содержать от 1 до 50 символов.");
                return;
            }
            string phone = NormalizePhone(TbPhone.Text);
            if (phone == null)
            {
                MessageBox.Show(this, "Введите 11 цифр, начиная с +7, 7 или 8. Например: +7 (900) 123-45-67.");
                return;
            }

            try
            {
                using (var db = new Yakupova_Skachki3Entities())
                {
                    var owner = ownerId.HasValue ? db.Owners.Find(ownerId.Value) : db.Owners.Add(new Owners { Address = "Не указан" });
                    if (owner == null) { MessageBox.Show(this, "Владелец больше недоступен."); return; }
                    owner.LastName = lastName;
                    owner.FirstName = firstName;
                    owner.Phone = phone;
                    db.SaveChanges();
                }
                DialogResult = true;
            }
            catch (DbUpdateException) { MessageBox.Show(this, "Не удалось сохранить владельца. Проверьте данные."); }
            catch (EntityException) { MessageBox.Show(this, "Не удалось подключиться к базе."); }
        }

        internal static string NormalizePhone(string input)
        {
            input = input.Trim();
            if (!Regex.IsMatch(input, @"^(?:\+7|[78])[0-9 ()-]*$")) return null;
            string digits = new string(input.Where(c => c >= '0' && c <= '9').ToArray());
            if (digits.Length != 11) return null;
            return $"+7 ({digits.Substring(1, 3)}) {digits.Substring(4, 3)}-{digits.Substring(7, 2)}-{digits.Substring(9, 2)}";
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
