
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HelmetDetectionKP
{
    public partial class Form1 : Form
    {
        private PictureBox pictureBoxImage = null!;
        private Button btnLoadImage = null!;
        private Button btnAnalyze = null!;
        private Button btnClear = null!;

        private Label lblTotalPeople = null!;
        private Label lblWithHelmet = null!;
        private Label lblWithoutHelmet = null!;
        private Label lblUnknown = null!;

        private DataGridView dgvResults = null!;

        private Bitmap? _originalImage;

        public Form1()
        {
            InitializeComponent();
            InitializeCustomInterface();
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
        }

        private void InitializeCustomInterface()
        {
            Text = "Helmet Detection — Система контролю касок";
            Size = new Size(1200, 750);
            MinimumSize = new Size(1000, 650);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(232, 237, 244);
            Font = new Font("Segoe UI", 10);

            Label title = new Label
            {
                Text = "СИСТЕМА КОНТРОЛЮ ЗАХИСНИХ КАСОК",
                Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 45, 65),
                Location = new Point(25, 20),
                Size = new Size(850, 45)
            };
            Controls.Add(title);

            Label subtitle = new Label
            {
                Text = "Інтелектуальний аналіз фотографій будівельних майданчиків",
                Location = new Point(28, 68),
                Size = new Size(800, 25),
                ForeColor = Color.Gray
            };
            Controls.Add(subtitle);

            Panel imagePanel = new Panel
            {
                Location = new Point(25, 115),
                Size = new Size(730, 470),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(imagePanel);

            Label imageTitle = new Label
            {
                Text = "ЗОБРАЖЕННЯ ДЛЯ АНАЛІЗУ",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 65, 100),
                Location = new Point(15, 12),
                Size = new Size(350, 30)
            };
            imagePanel.Controls.Add(imageTitle);

            pictureBoxImage = new PictureBox
            {
                Location = new Point(15, 50),
                Size = new Size(698, 400),
                BackColor = Color.FromArgb(235, 238, 243),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            imagePanel.Controls.Add(pictureBoxImage);

            Panel resultPanel = new Panel
            {
                Location = new Point(775, 115),
                Size = new Size(385, 470),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(resultPanel);

            Label resultTitle = new Label
            {
                Text = "РЕЗУЛЬТАТИ АНАЛІЗУ",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 65, 100),
                Location = new Point(15, 12),
                Size = new Size(300, 30)
            };
            resultPanel.Controls.Add(resultTitle);

            lblTotalPeople = CreateStatLabel(
                "Всього працівників: 0", 55,
                Color.FromArgb(45, 80, 130));

            lblWithHelmet = CreateStatLabel(
                "У касках: 0", 95,
                Color.FromArgb(30, 145, 85));

            lblWithoutHelmet = CreateStatLabel(
                "Без касок: 0", 135,
                Color.FromArgb(210, 65, 65));

            lblUnknown = CreateStatLabel(
                "Статус не визначено: 0", 175,
                Color.DarkOrange);

            resultPanel.Controls.Add(lblTotalPeople);
            resultPanel.Controls.Add(lblWithHelmet);
            resultPanel.Controls.Add(lblWithoutHelmet);
            resultPanel.Controls.Add(lblUnknown);

            Label tableTitle = new Label
            {
                Text = "Виявлені об'єкти",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 65, 100),
                Location = new Point(15, 220),
                Size = new Size(300, 25)
            };
            resultPanel.Controls.Add(tableTitle);

            dgvResults = new DataGridView
            {
                Location = new Point(15, 250),
                Size = new Size(353, 200),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 30 },
                GridColor = Color.FromArgb(225, 230, 237)
            };

            dgvResults.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(35, 65, 100);
            dgvResults.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvResults.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);

            dgvResults.DefaultCellStyle.Font = new Font("Segoe UI", 9);
            dgvResults.DefaultCellStyle.ForeColor =
                Color.FromArgb(40, 50, 65);
            dgvResults.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(205, 225, 245);
            dgvResults.DefaultCellStyle.SelectionForeColor =
                Color.FromArgb(30, 45, 65);

            dgvResults.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(240, 245, 250);

            dgvResults.Columns.Add("Object", "Клас об'єкта");
            dgvResults.Columns.Add("Confidence", "Впевненість");
            dgvResults.Columns.Add("X", "X");
            dgvResults.Columns.Add("Y", "Y");

            resultPanel.Controls.Add(dgvResults);

            btnLoadImage = CreateButton("Завантажити фото", 25, 610);
            btnAnalyze = CreateButton("Аналізувати", 265, 610);
            btnClear = CreateButton("Очистити", 505, 610);

            btnLoadImage.Click += BtnLoadImage_Click;
            btnAnalyze.Click += BtnAnalyze_Click;
            btnClear.Click += BtnClear_Click;

            Controls.Add(btnLoadImage);
            Controls.Add(btnAnalyze);
            Controls.Add(btnClear);

            btnAnalyze.Enabled = false;
        }

        
        private Label CreateStatLabel(string text, int y, Color color)
        {
            return new Label
            {
                Text = text,
                Location = new Point(15, y),
                Size = new Size(350, 35),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 50, 65),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5, 0, 0, 0)
            };
        }

        private Button CreateButton(string text, int x, int y)
        {
            return new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(210, 48),
                BackColor = Color.FromArgb(35, 90, 155),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                FlatAppearance =
                {
                    BorderSize = 0,
                    MouseOverBackColor = Color.FromArgb(55, 115, 185),
                    MouseDownBackColor = Color.FromArgb(25, 70, 125)
                }
            };
        }

        private void BtnLoadImage_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "Зображення|*.jpg;*.jpeg;*.png;*.bmp";

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _originalImage?.Dispose();

                    using (Image image = Image.FromFile(dialog.FileName))
                    {
                        _originalImage = new Bitmap(image);
                    }

                    pictureBoxImage.Image?.Dispose();
                    pictureBoxImage.Image = new Bitmap(_originalImage);

                    btnAnalyze.Enabled = true;
                    dgvResults.Rows.Clear();
                    ResetStatistics();
                }
            }
        }

        private void BtnAnalyze_Click(object? sender, EventArgs e)
        {
            if (_originalImage == null)
            {
                MessageBox.Show("Спочатку завантажте фотографію!");
                return;
            }

            string modelPath = Path.Combine(
                AppContext.BaseDirectory,
                "Models",
                "best.onnx");

            if (!File.Exists(modelPath))
            {
                MessageBox.Show("Файл моделі не знайдено!");
                return;
            }

            try
            {
                using Bitmap image = new Bitmap(_originalImage);
                using var model = new HelmetDetectionModel(modelPath);

                List<DetectionResult> detections = model.Detect(image);

                List<PersonAssessment> people =
                    BuildPeopleAssessments(detections);

                int totalPeople = people.Count;
                int withHelmet = people.Count(p => p.Status == "У касці");
                int withoutHelmet = people.Count(p => p.Status == "Без каски");
                int unknown = people.Count(p => p.Status == "Не визначено");

                lblTotalPeople.Text = $"Всього працівників: {totalPeople}";
                lblWithHelmet.Text = $"У касках: {withHelmet}";
                lblWithoutHelmet.Text = $"Без касок: {withoutHelmet}";
                lblUnknown.Text = $"Статус не визначено: {unknown}";

                dgvResults.Rows.Clear();

                foreach (DetectionResult detection in detections)
                {
                    dgvResults.Rows.Add(
                        detection.ClassName,
                        $"{detection.Confidence:P1}",
                        detection.X.ToString("F0"),
                        detection.Y.ToString("F0"));
                }

                Bitmap resultImage = new Bitmap(_originalImage);
                DrawPeople(resultImage, people);

                pictureBoxImage.Image?.Dispose();
                pictureBoxImage.Image = resultImage;

                MessageBox.Show(
                    $"Аналіз завершено!\n\n" +
                    $"Всього виявлених об'єктів: {detections.Count}\n" +
                    $"Всього працівників за касками: {totalPeople}\n" +
                    $"У касках: {withHelmet}\n" +
                    $"Без касок: {withoutHelmet}\n" +
                    $"Статус не визначено: {unknown}",
                    "Результати аналізу",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка аналізу:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private List<PersonAssessment> BuildPeopleAssessments(
            List<DetectionResult> detections)
        {
            List<PersonAssessment> result = new();

            foreach (DetectionResult detection in detections)
            {
                string status;

                if (detection.ClassName == "hardhat")
                {
                    status = "У касці";
                }
                else if (detection.ClassName == "no-hardhat")
                {
                    status = "Без каски";
                }
                else
                {
                    continue;
                }

                result.Add(new PersonAssessment
                {
                    Person = detection,
                    Status = status
                });
            }

            return result;
        }

        private void DrawPeople(
            Bitmap image,
            List<PersonAssessment> people)
        {
            using Graphics graphics = Graphics.FromImage(image);

            float penWidth = Math.Max(2f, image.Width / 400f);
            float fontSize = Math.Max(10f, image.Width / 65f);

            using Font font = new Font(
                "Arial",
                fontSize,
                FontStyle.Bold);

            foreach (PersonAssessment person in people)
            {
                Color color = person.Status switch
                {
                    "У касці" => Color.LimeGreen,
                    "Без каски" => Color.Red,
                    _ => Color.Orange
                };

                using Pen pen = new Pen(color, penWidth);
                using SolidBrush backgroundBrush = new SolidBrush(color);
                using SolidBrush textBrush = new SolidBrush(Color.White);

                RectangleF rectangle = new RectangleF(
                    person.Person.X,
                    person.Person.Y,
                    person.Person.Width,
                    person.Person.Height);

                graphics.DrawRectangle(
                    pen,
                    rectangle.X,
                    rectangle.Y,
                    rectangle.Width,
                    rectangle.Height);

                string label = person.Status;
                SizeF textSize = graphics.MeasureString(label, font);

                float labelY = Math.Max(
                    0,
                    rectangle.Y - textSize.Height - 6);

                graphics.FillRectangle(
                    backgroundBrush,
                    rectangle.X,
                    labelY,
                    textSize.Width + 8,
                    textSize.Height + 4);

                graphics.DrawString(
                    label,
                    font,
                    textBrush,
                    rectangle.X + 4,
                    labelY + 2);
            }
        }

        private void BtnClear_Click(object? sender, EventArgs e)
        {
            _originalImage?.Dispose();
            _originalImage = null;

            pictureBoxImage.Image?.Dispose();
            pictureBoxImage.Image = null;

            btnAnalyze.Enabled = false;
            dgvResults.Rows.Clear();

            ResetStatistics();
        }

        private void ResetStatistics()
        {
            lblTotalPeople.Text = "Всього працівників: 0";
            lblWithHelmet.Text = "У касках: 0";
            lblWithoutHelmet.Text = "Без касок: 0";
            lblUnknown.Text = "Статус не визначено: 0";
        }

        private class PersonAssessment
        {
            public DetectionResult Person { get; set; } = null!;
            public string Status { get; set; } = "Не визначено";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _originalImage?.Dispose();
            pictureBoxImage.Image?.Dispose();

            base.OnFormClosed(e);
        }
    }
}
