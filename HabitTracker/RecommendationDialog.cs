#nullable disable
using System;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Менеджер пишет рекомендацию по привычке своего подопечного.</summary>
    public class RecommendationDialog : BaseDialog
    {
        private readonly ComboBox cbWard;
        private readonly ComboBox cbHabit;
        private readonly TextBox txtText;
        private bool loading;

        public RecommendationDialog(int wardId) : base("Новая рекомендация")
        {
            cbWard = Add("Подопечный *", new ComboBox());
            cbHabit = Add("Привычка *", new ComboBox());
            txtText = Add("Рекомендация *", new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,
                Height = 90,
                MaxLength = 500,
                ScrollBars = ScrollBars.Vertical
            });
            BtnOk.Text = "Отправить";
            Finish();

            loading = true;
            Ui.FillCombo(cbWard, Db.Query(
                "SELECT user_id AS id, CAST(full_name AS text) AS name FROM users " +
                "WHERE curator_id = @m ORDER BY full_name", Db.P("m", Session.UserId)));
            loading = false;

            if (wardId > 0) cbWard.SelectedValue = wardId;
            LoadHabits();
            cbWard.SelectedIndexChanged += (s, e) => { if (!loading) LoadHabits(); };
        }

        private void LoadHabits()
        {
            int ward = Ui.ComboValue(cbWard);
            Ui.FillCombo(cbHabit, Db.Query(
                "SELECT habit_id AS id, CAST(name AS text) AS name FROM habits WHERE user_id = @u ORDER BY name",
                Db.P("u", ward)));
        }

        protected override void OnSave()
        {
            int ward = Ui.ComboValue(cbWard);
            int habit = Ui.ComboValue(cbHabit);
            string text = txtText.Text.Trim();

            if (ward < 0)
            {
                Ui.Warn("У вас пока нет подопечных. Куратора назначает администратор.");
                return;
            }
            if (habit < 0)
            {
                Ui.Warn("У выбранного подопечного пока нет привычек.");
                return;
            }
            if (text.Length == 0)
            {
                Ui.Warn("Напишите текст рекомендации.");
                return;
            }

            Db.Execute(
                "INSERT INTO habit_comments (habit_id, manager_id, comment_text) VALUES (@h, @m, @t)",
                Db.P("h", habit), Db.P("m", Session.UserId), Db.P("t", text));
            DialogResult = DialogResult.OK;
        }
    }
}
