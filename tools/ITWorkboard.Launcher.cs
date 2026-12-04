using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal static class Launcher
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            if (args.Length != 0 && (args.Length != 2 || args[0] != "--data-root"))
                throw new ArgumentException("Gunakan --data-root diikuti folder workspace.");

            string directory = AppDomain.CurrentDomain.BaseDirectory;
            string script = Path.Combine(directory, "Start-ITWorkboard.ps1");
            if (!File.Exists(script))
                throw new FileNotFoundException("Skrip pembaruan IT Workboard tidak ditemukan.", script);

            string arguments = "-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File " + QuotePath(script);
            if (args.Length == 2)
                arguments += " -DataRoot " + QuotePath(args[1]);

            var start = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = arguments,
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };
            using (var process = new Process { StartInfo = start })
            {
                string error = null;
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (error == null && !string.IsNullOrWhiteSpace(e.Data)) error = e.Data;
                };
                process.Start();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(750)) ShowStartupStatus(process);
                process.WaitForExit();
                if (process.ExitCode != 0 && error != null) ShowError(error);
                return process.ExitCode;
            }
        }
        catch (Exception error)
        {
            ShowError(error.Message);
            return 1;
        }
    }

    private static string QuotePath(string path)
    {
        string fullPath = Path.GetFullPath(path);
        int trailingSlashes = fullPath.Length - fullPath.TrimEnd('\\').Length;
        return "\"" + fullPath + new string('\\', trailingSlashes) + "\"";
    }

    private static void ShowStartupStatus(Process process)
    {
        using (var form = new Form
        {
            Text = "Membuka IT Workboard",
            StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            AutoScaleMode = AutoScaleMode.Dpi,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            AutoSize = true,
            ControlBox = false,
            Padding = new Padding(18),
            Font = SystemFonts.MessageBoxFont
        })
        using (var timer = new Timer { Interval = 150 })
        {
            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            layout.Controls.Add(new Label
            {
                Text = "Memeriksa GitHub dan menyiapkan preview untuk dibuka.",
                AutoSize = true,
                MaximumSize = new Size(320, 0),
                Margin = new Padding(0, 0, 0, 12)
            });
            layout.Controls.Add(new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                Height = 8,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                AccessibleName = "Sedang menyiapkan IT Workboard"
            });
            form.Controls.Add(layout);
            timer.Tick += (sender, e) =>
            {
                if (!process.HasExited) return;
                timer.Stop();
                form.Close();
            };
            timer.Start();
            Application.Run(form);
        }
    }

    private static void ShowError(string message)
    {
        MessageBox.Show(message, "IT Workboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
