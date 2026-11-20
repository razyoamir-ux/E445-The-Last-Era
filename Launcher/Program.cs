using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace E445Launcher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }
    }

    internal sealed class LauncherForm : Form
    {
        private TextBox gamePath;
        private ComboBox quality;
        private ComboBox resolution;
        private CheckBox fullscreen;

        public LauncherForm()
        {
            Text = "E445: THE LAST ERA - Launcher";
            ClientSize = new Size(470, 350);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 38);
            ForeColor = Color.White;
            Font = new Font("Tahoma", 9F);

            Label title = new Label();
            title.Text = "E445  |  THE LAST ERA";
            title.Font = new Font("Tahoma", 18F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(80, 205, 255);
            title.SetBounds(22, 18, 420, 36);
            Controls.Add(title);

            Label note = new Label();
            note.Text = "تنظیمات اجرا را انتخاب کن؛ برای سیستم ضعیف حالت خیلی پایین پیشنهاد می‌شود.";
            note.SetBounds(24, 60, 425, 36);
            note.ForeColor = Color.Gainsboro;
            Controls.Add(note);

            AddLabel("کیفیت گرافیک", 24, 112);
            quality = new ComboBox();
            quality.DropDownStyle = ComboBoxStyle.DropDownList;
            quality.Items.AddRange(new object[] { "خیلی پایین (پیشنهادی)", "پایین", "متوسط", "بالا" });
            quality.SelectedIndex = 0;
            quality.SetBounds(190, 106, 245, 28);
            Controls.Add(quality);

            AddLabel("وضوح تصویر", 24, 158);
            resolution = new ComboBox();
            resolution.DropDownStyle = ComboBoxStyle.DropDownList;
            resolution.Items.AddRange(new object[] { "640 x 480", "800 x 600", "1024 x 768", "1280 x 720" });
            resolution.SelectedIndex = 1;
            resolution.SetBounds(190, 152, 245, 28);
            Controls.Add(resolution);

            fullscreen = new CheckBox();
            fullscreen.Text = "اجرای تمام‌صفحه";
            fullscreen.Checked = false;
            fullscreen.SetBounds(190, 197, 230, 26);
            Controls.Add(fullscreen);

            gamePath = new TextBox();
            gamePath.ReadOnly = true;
            gamePath.SetBounds(24, 240, 335, 25);
            Controls.Add(gamePath);

            Button browse = new Button();
            browse.Text = "انتخاب بازی...";
            browse.SetBounds(365, 239, 80, 27);
            browse.Click += delegate { BrowseGame(); };
            Controls.Add(browse);

            Button launch = new Button();
            launch.Text = "اجرای بازی";
            launch.Font = new Font("Tahoma", 11F, FontStyle.Bold);
            launch.BackColor = Color.FromArgb(0, 115, 160);
            launch.ForeColor = Color.White;
            launch.FlatStyle = FlatStyle.Flat;
            launch.SetBounds(24, 286, 200, 42);
            launch.Click += delegate { LaunchGame(); };
            Controls.Add(launch);

            Button exit = new Button();
            exit.Text = "خروج";
            exit.SetBounds(245, 286, 90, 42);
            exit.Click += delegate { Close(); };
            Controls.Add(exit);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = {
                Path.Combine(baseDir, "E445.exe"),
                Path.Combine(baseDir, "Game\\E445.exe"),
                Path.Combine(baseDir, "The Last Era.exe")
            };
            foreach (string candidate in candidates)
                if (File.Exists(candidate)) { gamePath.Text = candidate; break; }
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 155, 25);
            Controls.Add(label);
        }

        private void BrowseGame()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "فایل اجرایی بازی را انتخاب کن";
            dialog.Filter = "Windows executable (*.exe)|*.exe";
            if (dialog.ShowDialog(this) == DialogResult.OK)
                gamePath.Text = dialog.FileName;
        }

        private void LaunchGame()
        {
            if (!File.Exists(gamePath.Text))
            {
                MessageBox.Show(this, "فایل بازی پیدا نشد. ابتدا فایل اجرایی E445.exe را انتخاب کن.", "E445 Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int[] widths = { 640, 800, 1024, 1280 };
            int[] heights = { 480, 600, 768, 720 };
            int index = Math.Max(0, resolution.SelectedIndex);
            string q = quality.SelectedIndex == 3 ? "high" :
                       quality.SelectedIndex == 2 ? "medium" :
                       quality.SelectedIndex == 1 ? "low" : "verylow";

            ProcessStartInfo start = new ProcessStartInfo();
            start.FileName = gamePath.Text;
            start.WorkingDirectory = Path.GetDirectoryName(gamePath.Text);
            start.Arguments = "-e445-quality " + q +
                " -e445-width " + widths[index] +
                " -e445-height " + heights[index] +
                (fullscreen.Checked ? " -e445-fullscreen" : " -e445-windowed");
            try
            {
                Process.Start(start);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "اجرای بازی ناموفق بود: " + ex.Message, "E445 Launcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
