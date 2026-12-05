using System.Diagnostics;
using System.Runtime.InteropServices;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using ITWorkboard.Core;

namespace ITWorkboard.Ui.Tests;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (Environment.GetEnvironmentVariable("ITWORKBOARD_INTERACTIVE_TESTS") != "1" ||
            args is not [var binary] || !Path.IsPathFullyQualified(binary) || !File.Exists(binary))
        {
            Console.Error.WriteLine("Set ITWORKBOARD_INTERACTIVE_TESTS=1 dan berikan path absolut executable paket hasil ekstraksi.");
            return 2;
        }

        var root = Directory.CreateTempSubdirectory("itworkboard-ui-reference-");
        try
        {
            ReferenceFixture.Seed(root.FullName);
            using var automation = new UIA3Automation();
            var startup = new List<double>();
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var timer = Stopwatch.StartNew();
                using var process = Start(binary, root.FullName);
                try
                {
                    var window = WaitFor(() => process.MainWindowHandle == IntPtr.Zero ? null : automation.FromHandle(process.MainWindowHandle).AsWindow(),
                        "jendela paket hasil ekstraksi");
                    WaitFor(() => Count(window, "5000 dari 5000 tiket"), "Board dengan 5000 tiket siap");
                    startup.Add(timer.Elapsed.TotalMilliseconds);
                    if (attempt == 4)
                    {
                        Metric("startup cold process", startup);
                        Inspect(window, process);
                    }
                }
                finally
                {
                    if (!process.HasExited) process.CloseMainWindow();
                    if (!process.WaitForExit(10_000)) process.Kill();
                    process.WaitForExit();
                }
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static Process Start(string path, string dataRoot)
    {
        var launch = new ProcessStartInfo(path) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path)! };
        launch.ArgumentList.Add("--data-root");
        launch.ArgumentList.Add(dataRoot);
        launch.Environment.Remove("DOTNET_ROOT");
        launch.Environment.Remove("DOTNET_ROOT_X64");
        return Process.Start(launch) ?? throw new InvalidOperationException("Executable tidak dapat dijalankan.");
    }

    private static void Inspect(Window window, Process process)
    {
        var handle = process.MainWindowHandle;
        var perMonitorV2 = AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(handle), new IntPtr(-4));
        Console.WriteLine($"window DPI={GetDpiForWindow(handle)}; Per-Monitor V2={perMonitorV2}");
        var search = ById(window, "BoardSearchInput").AsTextBox();
        var quickAdd = ById(window, "QuickAddButton").AsButton();
        var searchTimes = new List<double>();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            search.Text = "";
            WaitFor(() => Count(window, "5000 dari 5000 tiket"), "filter bersih");
            var timer = Stopwatch.StartNew();
            search.Text = $"Penanda uji {attempt:0000}";
            WaitFor(() => Count(window, "1 dari 5000 tiket"), "satu hasil pencarian catatan");
            searchTimes.Add(timer.Elapsed.TotalMilliseconds);
        }
        search.Text = "";
        WaitFor(() => Count(window, "5000 dari 5000 tiket"), "filter bersih");
        Metric("pencarian catatan", searchTimes);

        var filter = ById(window, "BoardActiveFilter");
        var filterTimes = new List<double>();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            FocusFilter(window, filter);
            var timer = Stopwatch.StartNew();
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitFor(() => Count(window, "3750 dari 5000 tiket"), "filter aktif");
            filterTimes.Add(timer.Elapsed.TotalMilliseconds);
            FocusFilter(window, filter);
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitFor(() => Count(window, "5000 dari 5000 tiket"), "melepas filter aktif");
        }
        Metric("filter Aktif", filterTimes);

        var commit = new List<double>();
        var capture = new List<double>();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var start = Stopwatch.StartNew();
            if (attempt == 1)
            {
                window.Focus();
                Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_N);
            }
            else
            {
                quickAdd.Invoke();
            }
            var dialog = WaitFor(() => window.ModalWindows.FirstOrDefault(item => item.Title == "Buat tiket"), "dialog Buat tiket");
            ById(dialog, "TitleInput").AsTextBox().Text = $"Periksa printer ruang sintetis {attempt}";
            var writing = Stopwatch.StartNew();
            ById(dialog, "SaveButton").AsButton().Invoke();
            var next = 5000 + attempt;
            WaitFor(() => Count(window, $"{next} dari {next} tiket"), "tiket baru terlihat");
            commit.Add(writing.Elapsed.TotalMilliseconds);
            capture.Add(start.Elapsed.TotalMilliseconds);
        }
        Metric("commit Quick Add", commit);
        Metric("capture", capture);

        Thread.Sleep(TimeSpan.FromSeconds(30));
        process.Refresh();
        Console.WriteLine($"working set idle={process.WorkingSet64 / (1024.0 * 1024.0):F1} MiB");
        InspectBulk(window, VirtualKeyShort.KEY_2, "Laporan", "CopyReport", "Laporan IT ");
        InspectReportDropdowns(window);
        InspectBulk(window, VirtualKeyShort.KEY_3, "AI Handoff", "CopyHandoff", "# General Task Review");
        InspectInsights(window);
        InspectStudio(window);
        InspectTimeline(window);
        InspectCanvas(window);
    }

    private static void InspectCanvas(Window window)
    {
        const string first = "Tiket uji 0001";
        const string second = "Tiket uji 0002";
        ById(window, "ClearInsightScope").AsButton().Invoke();
        var search = ById(window, "BoardSearchInput").AsTextBox();
        search.Text = "Tiket uji 000";
        WaitFor(() => Count(window, "9 dari 5005 tiket"), "Canvas memakai filter Studio");
        ById(window, "StudioCanvasMode").Click();
        var table = ById(window, "StudioTicketTable");
        var agenda = ById(window, "TimelineWeekAgenda");
        var unscheduled = ById(window, "TimelineUnscheduled");
        if (table.BoundingRectangle.Right > agenda.BoundingRectangle.Left)
            throw new InvalidOperationException("Table dan Timeline tidak tampil berdampingan.");

        Row(table, first).Patterns.SelectionItem.Pattern.Select();
        WaitFor(() => IsSelected(unscheduled, first), "pilihan dari Table disorot di Timeline");
        var date = DateOnly.FromDateTime(DateTime.Today).AddDays(14).ToString("yyyy-MM-dd");
        ById(window, "TimelineDateInput").AsTextBox().Text = date;
        ById(window, "TimelineSaveDate").AsButton().Invoke();
        WaitFor(() => IsSelected(agenda, first), "tiket dipilih pada minggu jatuh tempo yang baru");
        WaitFor(() => IsSelected(table, first)?.FindFirstDescendant(criteria => criteria.ByName(date)),
            "tanggal yang disimpan langsung terlihat di Table tanpa ganti tampilan");

        Row(unscheduled, second).Patterns.SelectionItem.Pattern.Select();
        WaitFor(() => IsSelected(table, second), "pilihan dari Timeline disorot di Table");
        ById(window, "TimelineNextWeek").AsButton().Invoke();
        WaitFor(() => FindRow(ById(window, "TimelineOutsideWeek"), first), "pindah ke minggu lain");
        Row(table, first).Patterns.SelectionItem.Pattern.Select();
        WaitFor(() => IsSelected(agenda, first), "memilih tiket di Table membuka minggu yang sesuai");

        search.Text = "Penanda uji 0002";
        WaitFor(() => Count(window, "1 dari 5005 tiket"), "satu filter menyaring kedua panel");
        Row(table, second);
        Row(unscheduled, second);
        if (FindRow(table, first) is not null || FindRow(agenda, first) is not null)
            throw new InvalidOperationException("Tiket di luar filter masih tampil di Canvas.");
        Console.WriteLine("Canvas menampilkan Table dan Timeline berdampingan, dengan pilihan dua arah dan tanggal yang langsung sinkron.");

        static AutomationElement? FindRow(AutomationElement list, string title) =>
            list.FindFirstDescendant(criteria => criteria.ByControlType(ControlType.ListItem).And(criteria.ByName(title)));

        static AutomationElement Row(AutomationElement list, string title) =>
            WaitFor(() => FindRow(list, title), title);

        static AutomationElement? IsSelected(AutomationElement list, string title) =>
            FindRow(list, title) is { } row && row.Patterns.SelectionItem.Pattern.IsSelected.Value ? row : null;
    }

    private static void InspectTimeline(Window window)
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo("id-ID");
        var today = DateOnly.FromDateTime(DateTime.Today);
        var previous = today.AddDays(-1);
        const string ticket = "Tiket uji 0001";
        ById(window, "StudioTimelineMode").Click();
        WaitFor(() => Count(window, "1 dari 1 tiket"), "Timeline memakai pilihan Insights yang sama");
        var input = ById(window, "TimelineDateInput").AsTextBox();
        WaitFor(() => input.Text == previous.ToString("yyyy-MM-dd") ? input : null, "tanggal tiket terpilih terbawa ke Timeline");

        input.Text = "2026-02-30";
        ById(window, "TimelineSaveDate").AsButton().Invoke();
        WaitFor(() => ById(window, "DateError").Name.Contains("YYYY-MM-DD", StringComparison.Ordinal) ? window : null,
            "Timeline menolak tanggal tidak valid");
        var dayButton = WaitFor(() => window.FindFirstDescendant(criteria =>
            criteria.ByControlType(ControlType.Button).And(criteria.ByName(previous.ToString("dddd, d MMMM yyyy", culture)))),
            "tombol tanggal di header hari");
        dayButton.AsButton().Invoke();
        WaitFor(() => input.Text == previous.ToString("yyyy-MM-dd") ? input : null, "header hari mengisi tanggal");

        var next = today.AddDays(14);
        input.Text = next.ToString("yyyy-MM-dd");
        ById(window, "TimelineSaveDate").AsButton().Invoke();
        InDay(next);
        ById(window, "TimelineNextWeek").AsButton().Invoke();
        WaitFor(() => ById(window, "TimelineOutsideWeek").FindFirstDescendant(criteria => criteria.ByName(ticket)),
            "tiket di luar minggu masih dapat dipilih");
        ById(window, "TimelineGoToTicketWeek").AsButton().Invoke();
        InDay(next);

        ById(window, "StudioTableView").Click();
        var table = ById(window, "StudioTicketTable");
        var row = WaitFor(() => table.FindFirstDescendant(criteria => criteria.ByName(ticket)), "tiket yang dijadwalkan terlihat di Table");
        WaitFor(() => row.FindFirstDescendant(criteria => criteria.ByName(next.ToString("yyyy-MM-dd"))), "tanggal baru terlihat di Table");
        row.Focus();
        Keyboard.Type(VirtualKeyShort.ENTER);
        WaitFor(() => ById(window, "TicketHeading").Name == ticket ? window : null, "detail tiket terbuka dari Table");
        ById(window, "StudioTimelineMode").Click();
        WaitFor(() => ById(window, "TicketHeading").Name == ticket ? window : null, "detail tetap terbuka saat beralih ke Timeline");
        ById(window, "CloseButton").AsButton().Invoke();
        ById(window, "TimelineClearDate").AsButton().Invoke();
        WaitFor(() => ById(window, "TimelineUnscheduled").FindFirstDescendant(criteria => criteria.ByName(ticket)),
            "tanggal dihapus dan tiket pindah ke tanpa tanggal");
        WaitFor(() => ById(window, "TimelineDateInput").AsTextBox().Text.Length == 0 ? window : null, "input tanggal ikut dikosongkan");
        Console.WriteLine("Timeline memakai scope Studio, menjadwalkan dan menghapus tanggal, serta berbagi pilihan dan panel detail dengan Table.");

        void InDay(DateOnly date) =>
            WaitFor(() => window.FindFirstDescendant(criteria =>
                    criteria.ByControlType(ControlType.List).And(criteria.ByName(date.ToString("dddd, d MMMM yyyy", culture))))
                ?.FindFirstDescendant(criteria => criteria.ByName(ticket)), "tiket terlihat pada jalur tanggal yang benar");
    }

    private static void InspectStudio(Window window)
    {
        GoTo(VirtualKeyShort.KEY_1, "Workboard Studio");
        const string search = "Penanda uji 0002";
        ById(window, "BoardSearchInput").AsTextBox().Text = search;
        WaitFor(() => Count(window, "1 dari 5005 tiket"), "filter Studio sebelum drill-down");
        ById(window, "StudioTableView").Click();
        var table = ById(window, "StudioTicketTable");
        FindRow(table, "Tiket uji 0002");
        ById(window, "StudioBoardView").Click();
        WaitFor(() => Count(window, "1 dari 5005 tiket"), "Board memakai filter Table yang sama");

        OpenOverdue("OpenInsightTable");
        table = ById(window, "StudioTicketTable");
        var row = FindRow(table, "Tiket uji 0001");
        WaitFor(() => row.Patterns.SelectionItem.Pattern.IsSelected.Value ? row : null, "pilihan tiket dari Insights di Table");
        row.Focus();
        Keyboard.Type(VirtualKeyShort.ENTER);
        WaitFor(() => ById(window, "TicketHeading").Name == "Tiket uji 0001" ? window : null, "detail tiket dari Table");
        ById(window, "StudioBoardView").Click();
        WaitFor(() => ById(window, "BoardScroll").Properties.IsOffscreen.ValueOrDefault == false ? window : null,
            "Board muncul saat detail tetap terbuka");
        WaitFor(() => ById(window, "TicketHeading").Name == "Tiket uji 0001" ? window : null, "panel detail sama setelah pindah");
        ById(window, "StudioTableView").Click();
        row = FindRow(ById(window, "StudioTicketTable"), "Tiket uji 0001");
        WaitFor(() => row.Patterns.SelectionItem.Pattern.IsSelected.Value ? row : null, "pilihan tetap setelah kembali ke Table");
        ById(window, "CloseButton").AsButton().Invoke();
        ById(window, "ClearInsightScope").AsButton().Invoke();
        WaitFor(() => Count(window, "1 dari 5005 tiket"), "filter sebelum Insights dipulihkan");
        FindRow(ById(window, "StudioTicketTable"), "Tiket uji 0002");
        WaitFor(() => ById(window, "BoardSearchInput").AsTextBox().Text == search ? window : null, "teks filter dipulihkan");

        OpenOverdue("OpenInsightBoard");
        WaitFor(() => ById(window, "BoardScroll").Properties.IsOffscreen.ValueOrDefault == false ? window : null,
            "tombol drill-down membuka Board");
        WaitFor(() => window.FindFirstDescendant(criteria => criteria.ByName("Tiket uji 0001")), "kartu sesuai scope Insights");
        Console.WriteLine("Studio berbagi filter, pilihan tiket, dan detail. Kedua tujuan Insights memakai kelompok tiket yang sama.");

        void GoTo(VirtualKeyShort shortcut, string heading)
        {
            window.Focus();
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, shortcut);
            WaitFor(() => ById(window, "PageHeading").Name == heading ? window : null, heading);
        }

        void OpenOverdue(string destination)
        {
            GoTo(VirtualKeyShort.KEY_4, "Insights");
            ById(window, "Insight-Overdue").AsButton().Invoke();
            FindRow(ById(window, "TicketResults"), "Tiket uji 0001");
            ById(window, destination).AsButton().Invoke();
            WaitFor(() => Count(window, "1 dari 1 tiket"), "Studio menampilkan kelompok tiket Insights");
            WaitFor(() => ById(window, "StudioInsightHeading").Name.Contains("Tiket terlambat", StringComparison.Ordinal) ? window : null,
                "judul kelompok tiket Insights");
        }

        static AutomationElement FindRow(AutomationElement list, string title) =>
            WaitFor(() => list.FindFirstDescendant(criteria => criteria.ByName(title)), title);
    }

    private static void InspectInsights(Window window)
    {
        window.Focus();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_4);
        WaitFor(() => ById(window, "PageHeading").Name == "Insights" ? window : null, "halaman Insights");
        var week = InsightsCalendar.WeekStart(DateOnly.FromDateTime(DateTime.Today))
            .ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        InspectSegment($"Insight-Opened-{week}", "Tiket dibuat", 5005);
        InspectSegment($"Insight-Completed-{week}", "Tiket selesai", 1250);
        InspectSegment("Insight-Age-0", "Usia tiket terbuka", 3755);
        var overdue = InspectSegment("Insight-Overdue", "Tiket terlambat", 1, returnToCharts: false);
        WaitFor(() => overdue.FindFirstDescendant(criteria => criteria.ByName("Tiket uji 0001")),
            "tiket terlambat yang benar");
        Keyboard.Type(VirtualKeyShort.ENTER);
        WaitFor(() => ById(window, "TicketHeading").Name == "Tiket uji 0001" ? window : null, "detail tiket dari Insights");
        ById(window, "CloseButton").AsButton().Invoke();
        WaitFor(() => overdue.IsEnabled ? overdue : null, "kembali ke hasil Insights");
        Console.WriteLine("Insights membuka hasil untuk dibuat, selesai, usia, dan terlambat, serta detail tiket melalui keyboard.");

        AutomationElement InspectSegment(string id, string heading, int count, bool returnToCharts = true)
        {
            var chart = ById(window, id);
            if (!chart.Name.StartsWith(heading, StringComparison.Ordinal) ||
                !chart.Name.EndsWith($", {count} tiket", StringComparison.Ordinal))
                throw new InvalidOperationException($"Nilai grafik {id} berbeda: {chart.Name}");
            chart.AsButton().Invoke();
            WaitFor(() => ById(window, "ResultsHeading").Name.StartsWith(heading, StringComparison.Ordinal) ? window : null,
                $"hasil {heading}");
            var results = ById(window, "TicketResults");
            if (returnToCharts) ById(window, "ReturnToChart").AsButton().Invoke();
            return results;
        }
    }

    private static void InspectReportDropdowns(Window window)
    {
        string[] ids = ["PeriodPicker", "CategoryPicker", "DepartmentPicker", "PriorityPicker", "TemplatePicker", "FormatPicker"];
        foreach (var id in ids)
        {
            var dropdown = ById(window, id);
            var expand = dropdown.Patterns.ExpandCollapse.Pattern;
            dropdown.Click();
            WaitFor(() => expand.ExpandCollapseState.Value == ExpandCollapseState.Expanded ? dropdown : null,
                $"{id} terbuka lewat klik pointer");
            Keyboard.Type(VirtualKeyShort.ESC);
            WaitFor(() => expand.ExpandCollapseState.Value == ExpandCollapseState.Collapsed ? dropdown : null,
                $"{id} tertutup lewat Escape");
            Thread.Sleep(120);
        }
        Console.WriteLine("Enam dropdown Laporan terbuka lewat klik dan tertutup lewat Escape.");
    }

    private static void InspectBulk(Window window, VirtualKeyShort shortcut, string page, string actionId, string marker)
    {
        var start = Stopwatch.StartNew();
        window.Focus();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, shortcut);
        WaitFor(() => window.FindFirstDescendant(criteria => criteria.ByAutomationId("PageHeading")) is { } heading
            && heading.Name == page ? heading : null, page);
        var list = ById(window, "CandidateList");
        var visible = WaitFor(() =>
        {
            var boxes = list.FindAllDescendants(criteria => criteria.ByControlType(ControlType.CheckBox));
            return boxes.Length >= 3 ? boxes : null;
        }, "tiga kandidat tersedia");
        foreach (var box in visible.Take(3)) box.AsCheckBox().Toggle();
        var action = ById(window, actionId);
        var preview = ById(window, "Preview").AsTextBox();
        WaitFor(() => action.IsEnabled && preview.Text.StartsWith(marker, StringComparison.Ordinal)
            ? action : null, "pratinjau tiga tiket");
        Console.WriteLine($"{page} tiga tiket: {start.Elapsed.TotalMilliseconds:F0} ms");
    }

    private static AutomationElement ById(AutomationElement parent, string id) =>
        WaitFor(() => parent.FindFirstDescendant(criteria => criteria.ByAutomationId(id)), id);

    private static void FocusFilter(Window window, AutomationElement filter)
    {
        if (!filter.Properties.HasKeyboardFocus.ValueOrDefault)
        {
            window.Focus();
            filter.Focus();
        }
        WaitFor(() => filter.Properties.HasKeyboardFocus.ValueOrDefault ? filter : null, "fokus keyboard pada filter Aktif");
    }

    private static AutomationElement? Count(Window window, string text)
    {
        var counter = window.FindFirstDescendant(criteria => criteria.ByAutomationId("BoardResultCount"));
        return counter is not null && counter.Name == text ? counter : null;
    }

    private static T WaitFor<T>(Func<T?> read, string detail) where T : class
    {
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(12))
        {
            try
            {
                if (read() is { } value) return value;
            }
            catch (COMException)
            {
                // WPF can replace a template while UI Automation is inspecting it.
            }
            Thread.Sleep(25);
        }
        throw new TimeoutException(detail);
    }

    private static void Metric(string name, IReadOnlyList<double> times) =>
        Console.WriteLine($"{name}: [{string.Join(", ", times.Select(value => value.ToString("F0")))}] ms, median {times.Order().ElementAt(times.Count / 2):F0} ms");

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetDpiForWindow(IntPtr window);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetWindowDpiAwarenessContext(IntPtr window);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AreDpiAwarenessContextsEqual(IntPtr left, IntPtr right);
}
