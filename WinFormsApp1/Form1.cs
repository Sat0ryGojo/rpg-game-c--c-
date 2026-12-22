using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public partial class Form1 : Form
    {
        private readonly GameSettings settings = new();
        private Label? btnExit;

        private readonly Color normalBg = Color.FromArgb(135, 30, 35, 45);
        private readonly Color hoverBg = Color.FromArgb(200, 65, 130, 95);

        public Form1()
        {
            InitializeComponent();
            SetupMenu();
        }

        private void SetupMenu()
        {
            Text = "RPG IGRA — Сказочный Лес";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            // Фиксим "НАСТРОЙКИ" (была чёрной и без центровки)
            label3.ForeColor = Color.White;
            label3.TextAlign = ContentAlignment.MiddleCenter;

            // Добавляем кнопку ВЫХОД в том же стиле
            btnExit = new Label
            {
                Name = "btnExit",
                Text = "ВЫХОД",
                Font = new Font("Segoe UI", 17F),
                ForeColor = Color.White,
                Location = new Point(12, 184),
                Size = new Size(160, 35),
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnExit.Click += (_, _) => Application.Exit();
            Controls.Add(btnExit);
            btnExit.BringToFront();

            foreach (Control c in Controls.Cast<Control>().ToList())
            {
                if (c is Label || c is Button)
                {
                    c.Parent = pictureBox1;
                    c.BackColor = normalBg;

                    if (c != label1)
                    {
                        c.Cursor = Cursors.Hand;
                        c.MouseEnter += (_, _) => c.BackColor = hoverBg;
                        c.MouseLeave += (_, _) => c.BackColor = normalBg;
                    }

                    if (c is Button btn)
                    {
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderSize = 0;
                    }
                }
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void label2_Click(object sender, EventArgs e)
        {
            Hide();
            using (var game = new GameForm(settings))
            {
                game.ShowDialog(this);
            }
            Show();
            Activate();
        }

        private void label3_Click(object sender, EventArgs e)
        {
            using var dlg = new Form
            {
                Text = "Настройки",
                Size = new Size(340, 290),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.FromArgb(24, 30, 34),
                ForeColor = Color.White
            };

            var lblDiff = new Label { Text = "Сложность:", Location = new Point(20, 20), AutoSize = true, Font = new Font("Segoe UI", 10F) };
            var cmbDiff = new ComboBox
            {
                Location = new Point(20, 45),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbDiff.Items.AddRange(new object[] { "Лёгкая", "Нормальная", "Хардкор" });
            cmbDiff.SelectedIndex = settings.Difficulty;

            var lblRes = new Label { Text = "Окно игры:", Location = new Point(20, 85), AutoSize = true, Font = new Font("Segoe UI", 10F) };
            var cmbRes = new ComboBox
            {
                Location = new Point(20, 110),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbRes.Items.AddRange(new object[] { "960 x 540", "1280 x 720", "На весь экран" });
            cmbRes.SelectedIndex = settings.ResolutionIndex;

            var lblControls = new Label
            {
                Text = "WASD — ход | ЛКМ — атака | 1/2/3 — оружие\nSpace — рывок | Q — хил | E — волна | Esc — пауза",
                Location = new Point(20, 150),
                Size = new Size(290, 42),
                ForeColor = Color.LightGray,
                Font = new Font("Segoe UI", 8.5F)
            };

            var btnSave = new Button
            {
                Text = "Сохранить",
                Location = new Point(20, 202),
                Size = new Size(280, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 125, 91),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += (_, _) =>
            {
                settings.Difficulty = cmbDiff.SelectedIndex;
                settings.ResolutionIndex = cmbRes.SelectedIndex;
                dlg.Close();
            };

            dlg.Controls.AddRange(new Control[] { lblDiff, cmbDiff, lblRes, cmbRes, lblControls, btnSave });
            dlg.ShowDialog(this);
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
        }
    }
}