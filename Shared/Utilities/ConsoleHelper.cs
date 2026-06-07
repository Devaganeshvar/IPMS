using System.Globalization;
using System.Text;
using IPMS.Core.Exceptions;
using Spectre.Console;

namespace IPMS.Core.Utilities;

public static class ConsoleHelper
{
    private sealed record PendingMenuItem(int Value, string Label);

    private static readonly List<PendingMenuItem> PendingMenuItems = new();
    private static readonly Color BrandColor = Color.DeepSkyBlue1;
    private static readonly Color AccentColor = Color.CornflowerBlue;

    private static string Escape(string? value) => Markup.Escape(value ?? string.Empty);

    private static string NormalizeStatus(string status)
    {
        var cleaned = status.Trim();
        var parts = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[^1] : cleaned;
    }

    private static Color StatusColor(string status) => NormalizeStatus(status).ToLowerInvariant() switch
    {
        "active" or "verified" => Color.Green,
        "pending" or "underreview" or "submitted" or "initiated" => Color.Yellow,
        "approved" or "processed" or "matured" => Color.DeepSkyBlue1,
        "rejected" or "failed" => Color.Red,
        "settled" => Color.Blue,
        "closed" or "inactive" => Color.Grey,
        "lapsed" => Color.Orange1,
        "cancelled" or "suspended" or "surrendered" => Color.DarkRed,
        _ => Color.White,
    };

    private static string StatusMarkup(string status)
    {
        var normalized = NormalizeStatus(status);
        var color = StatusColor(normalized);
        if (color == Color.White)
            return Escape(status);

        return $"[{color.ToMarkup()}] {Escape(normalized.ToUpperInvariant())} [/]";
    }

    public static string GetStatusDisplay(string status) => NormalizeStatus(status).ToUpperInvariant();

    private static void ShowSessionBar()
    {
        if (!SessionManager.IsLoggedIn) return;

        var timeout = SessionManager.CurrentRole == UserRole.Policyholder
            ? AppSettings.SessionTimeoutPolicyholder
            : AppSettings.SessionTimeoutStaff;

        var elapsed = SessionManager.LoginTime.HasValue
            ? (DateTime.Now - SessionManager.LoginTime.Value).TotalMinutes
            : 0;

        var remaining = Math.Max(0, (int)(timeout - elapsed));
        var timeColor = remaining <= 5 ? "red" : remaining <= 15 ? "yellow" : "grey";

        var grid = new Grid()
            .AddColumn()
            .AddColumn()
            .AddColumn()
            .AddColumn();

        grid.AddRow(
            $"[bold white]{Escape(SessionManager.CurrentUsername)}[/]",
            $"[cyan]{Escape(SessionManager.CurrentRole?.ToString())}[/]",
            $"[{timeColor}]{remaining} min left[/]",
            $"[grey]{DateTime.Now:HH:mm}[/]");

        AnsiConsole.Write(grid);
    }

    public static void Banner(string title)
    {
        AnsiConsole.Clear();

        var header = new Grid()
            .AddColumn(new GridColumn().NoWrap())
            .AddColumn();

        header.AddRow(
            new FigletText("IPMS").Color(BrandColor),
            new Markup(
                $"[bold white]{Escape(title)}[/]\n" +
                "[grey]Insurance Policy Management System[/]\n" +
                "[cyan]Secure operations | Policy lifecycle | Claims | Reports[/]"));

        AnsiConsole.Write(
            new Panel(header)
                .Header("[bold white]Enterprise Console[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(BrandColor)
                .Padding(2, 0));

        if (SessionManager.IsLoggedIn)
            ShowSessionBar();

        AnsiConsole.WriteLine();
    }

    public static void SectionDivider(string title = "")
    {
        var rule = string.IsNullOrWhiteSpace(title)
            ? new Spectre.Console.Rule()
            : new Spectre.Console.Rule($"[grey]{Escape(title)}[/]");

        rule.Style = Style.Parse("grey");
        AnsiConsole.Write(rule);
    }

    public static void SubHeader(string t)
    {
        AnsiConsole.Write(new Spectre.Console.Rule($"[bold cyan]{Escape(t)}[/]").LeftJustified());
    }

    public static void Success(string m) => Notification("SUCCESS", m, Color.Green);
    public static void Error(string m) => Notification("ERROR", m, Color.Red);
    public static void Warning(string m) => Notification("WARNING", m, Color.Yellow);

    public static void Info(string m)
    {
        AnsiConsole.MarkupLine($"[grey]INFO[/] {Escape(m)}");
    }

    private static void Notification(string title, string message, Color color)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(
            new Panel(Escape(message))
                .Header($"[bold {color.ToMarkup()}]{title}[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(color)
                .Padding(1, 0));
    }

    public static void ComingSoon()
    {
        AnsiConsole.Write(
            new Panel("[yellow]This screen is under development.[/]")
                .Header("[bold yellow]Coming Soon[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.Yellow));
        PressAnyKey();
    }

    public static void InfoCard(string title, (string Label, string Value)[] rows)
    {
        var grid = new Grid();
        grid.AddColumn(new GridColumn().PadRight(3));
        grid.AddColumn();

        foreach (var (label, value) in rows)
            grid.AddRow($"[grey]{Escape(label)}[/]", $"[white]{Escape(value)}[/]");

        AnsiConsole.Write(
            new Panel(grid)
                .Header($"[bold cyan]{Escape(title)}[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.DeepSkyBlue1)
                .Padding(1, 0));
    }

    public static void MenuOption(int n, string label)
    {
        PendingMenuItems.RemoveAll(item => item.Value == n);
        PendingMenuItems.Add(new PendingMenuItem(n, label));
    }

    public static void MenuGroup(string groupName)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[grey]{Escape(groupName).ToUpperInvariant()}[/]");
    }

    public static string Prompt(string label)
    {
        var value = AnsiConsole.Prompt(
            new TextPrompt<string>($"[grey]{Escape(label)}[/] [cyan]>[/] [grey](type 'back' to return)[/]")
                .AllowEmpty())
            .Trim();

        ThrowIfBack(value);
        return value;
    }

    public static int PromptInt(string label, int min = int.MinValue, int max = int.MaxValue)
    {
        if (PendingMenuItems.Count > 0)
            return PromptPendingMenu(label, min, max);

        while (true)
        {
            var response = Prompt(label);
            if (IsBack(response))
                return min <= 0 ? 0 : min;

            if (int.TryParse(response, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                && value >= min
                && value <= max)
            {
                return value;
            }

            Error($"Enter a whole number between {min} and {max}.");
        }
    }

    private static int PromptPendingMenu(string label, int min, int max)
    {
        try
        {
            var items = PendingMenuItems
                .Where(item => item.Value >= min && item.Value <= max)
                .OrderBy(item => item.Value == 0 ? int.MaxValue : item.Value)
                .ToList();

            if (SessionManager.IsLoggedIn && items.All(item => item.Value != 0))
                items.Add(new PendingMenuItem(0, "Back"));

            var choices = items
                .Select(item => $"{item.Value}. {item.Label}")
                .ToList();

            if (choices.Count == 0)
                return min;

            RenderMenuPanel(items, label);

            var selected = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title($"[cyan]{Escape(label)}[/]")
                    .PageSize(Math.Min(Math.Max(choices.Count, 3), 12))
                    .MoreChoicesText("[grey](Move up and down to reveal more actions)[/]")
                    .HighlightStyle(new Style(Color.Black, BrandColor))
                    .AddChoices(choices));

            var dotIndex = selected.IndexOf('.');
            var value = int.Parse(selected[..dotIndex], CultureInfo.InvariantCulture);
            if (value == 0 && min > 0)
                throw new BackNavigationException();

            return value;
        }
        finally
        {
            PendingMenuItems.Clear();
        }
    }

    private static void RenderMenuPanel(List<PendingMenuItem> items, string title)
    {
        var table = new Spectre.Console.Table()
            .Border(TableBorder.None)
            .HideHeaders();

        table.AddColumn(new TableColumn("Key").Width(8));
        table.AddColumn(new TableColumn("Action"));

        foreach (var item in items)
        {
            var isBack = item.Value == 0;
            var keyStyle = isBack ? "yellow" : "cyan";

            table.AddRow(
                $"[{keyStyle}][[{item.Value}]][/]",
                $"[white]{Escape(item.Label)}[/]");
        }

        AnsiConsole.Write(
            new Panel(table)
                .Header($"[bold white]{Escape(title)}[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(AccentColor)
                .Padding(1, 0));

        FooterHint();
    }

    public static void FooterHint()
    {
        AnsiConsole.MarkupLine("[grey]Use arrow keys to select | type 'back' in input screens | Tab toggles password visibility[/]");
        AnsiConsole.WriteLine();
    }

    public static decimal PromptDecimal(string label, decimal min = 0)
    {
        while (true)
        {
            var response = Prompt(label);
            if (decimal.TryParse(response, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                && value >= min)
            {
                return value;
            }

            Error($"Enter a valid number (minimum {min}).");
        }
    }

    public static DateTime PromptDate(string label)
    {
        while (true)
        {
            var response = Prompt($"{label} (YYYY-MM-DD)");
            if (DateTime.TryParseExact(
                    response,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var date))
            {
                return date;
            }

            Error("Invalid date. Use YYYY-MM-DD format, for example 1990-06-15.");
        }
    }

    public static string PromptPassword(string label = "Password")
    {
        AnsiConsole.Markup($"[grey]{Escape(label)}[/] [cyan]>[/] ");
        var password = new StringBuilder();
        var visible = false;
        var promptLength = $"{label} > ".Length;

        RenderPasswordInput(password, visible);

        while (true)
        {
            var key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                var value = password.ToString();
                ThrowIfBack(value);
                return value;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                    password.Remove(password.Length - 1, 1);

                RedrawPasswordInput(promptLength, password, visible);
                continue;
            }

            if (key.Key == ConsoleKey.Tab)
            {
                visible = !visible;
                RedrawPasswordInput(promptLength, password, visible);
                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                RedrawPasswordInput(promptLength, password, visible);
            }
        }
    }

    private static void RedrawPasswordInput(int promptLength, StringBuilder password, bool visible)
    {
        Console.CursorLeft = promptLength;
        Console.Write(new string(' ', Math.Max(0, Console.WindowWidth - promptLength - 1)));
        Console.CursorLeft = promptLength;
        RenderPasswordInput(password, visible);
    }

    private static void RenderPasswordInput(StringBuilder password, bool visible)
    {
        var value = visible ? Escape(password.ToString()) : new string('*', password.Length);
        var hint = visible ? " [yellow](Tab: hide)[/]" : " [grey](Tab: show)[/]";
        AnsiConsole.Markup(value + hint);
    }

    public static bool Confirm(string msg)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(
            new Panel($"[white]{Escape(msg)}[/]")
                .Header("[bold yellow]Confirmation Required[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.Yellow)
                .Padding(1, 0));

        return AnsiConsole.Prompt(
            new ConfirmationPrompt("[yellow]Continue?[/]")
            {
                DefaultValue = false,
            });
    }

    public static bool ConfirmDelete(string desc)
    {
        Warning($"Permanently deleting: {desc}");
        var response = AnsiConsole.Prompt(
            new TextPrompt<string>("[red]Type DELETE to confirm[/] [grey](Enter to cancel)[/] [cyan]>[/]")
                .AllowEmpty());

        return response.Trim() == "DELETE";
    }

    public static void PressAnyKey(string msg = "Press Enter to continue...")
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Markup($"[grey]{Escape(msg)}[/]");
        Console.ReadLine();
    }

    public static string PromptName(string label = "Name")
    {
        while (true)
        {
            var value = Prompt(label);
            try
            {
                ValidationHelper.Name(value);
                return value;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static string? PromptEmail(string label = "Email")
    {
        while (true)
        {
            var value = Prompt(label);
            try
            {
                ValidationHelper.Email(value);
                return value;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static string? PromptMobile(string label = "Mobile")
    {
        while (true)
        {
            var value = Prompt(label);
            try
            {
                ValidationHelper.Mobile(value);
                return value;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static string? PromptPAN(string label = "PAN")
    {
        while (true)
        {
            var value = Prompt(label);
            try
            {
                ValidationHelper.PAN(value);
                return value.ToUpperInvariant();
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static string? PromptAadhaar(string label = "Aadhaar")
    {
        while (true)
        {
            var value = Prompt(label);
            try
            {
                ValidationHelper.Aadhaar(value);
                return value;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static string? PromptValidatedPassword(string label = "New Password")
    {
        while (true)
        {
            var value = PromptPassword(label);
            try
            {
                ValidationHelper.Password(value);
                return value;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static DateTime PromptValidatedDOB(string label = "Date of Birth")
    {
        while (true)
        {
            var date = PromptDate(label);
            try
            {
                ValidationHelper.DateOfBirth(date);
                return date;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static decimal PromptPositiveDecimal(string label)
    {
        while (true)
        {
            var value = PromptDecimal(label);

            try
            {
                ValidationHelper.Positive(value, label);
                return value;
            }
            catch (ValidationException ex)
            {
                Error(ex.Message);
            }
        }
    }

    public static string PromptRequired(string label)
    {
        while (true)
        {
            var value = Prompt(label);
            if (!string.IsNullOrWhiteSpace(value)) return value;
            Error($"{label} cannot be empty.");
        }
    }

    public static string PromptProductLine()
    {
        return PromptChoice("Product Line", new[] { "Life", "Health", "Motor", "Property", "Travel" });
    }

    public static string PromptPaymentMode(string label = "Payment Mode (NetBanking/UPI/Card/NEFT)")
    {
        return PromptChoice(label, new[] { "NetBanking", "UPI", "Card", "NEFT" });
    }

    public static string PromptChoice(string label, IEnumerable<string> choices)
    {
        var options = choices.ToList();
        options.Add("Back");

        var selected = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title($"[cyan]{Escape(label)}[/]")
                .PageSize(Math.Min(Math.Max(options.Count, 3), 10))
                .HighlightStyle(new Style(Color.Black, BrandColor))
                .AddChoices(options));

        if (selected == "Back")
            throw new BackNavigationException();

        return selected;
    }

    public static bool IsBack(string? value)
        => !string.IsNullOrWhiteSpace(value) && value.Equals("back", StringComparison.OrdinalIgnoreCase);

    public static void ThrowIfBack(string? value)
    {
        if (IsBack(value))
            throw new BackNavigationException();
    }

    public static string MaskPII(string? v)
    {
        if (string.IsNullOrEmpty(v) || v.Length <= 4) return "****";
        return v[..2] + new string('*', v.Length - 4) + v[^2..];
    }

    public static void Table(string[] hdrs, List<string[]> rows, int[]? widths = null)
    {
        var table = new Spectre.Console.Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey)
            .ShowRowSeparators();

        foreach (var header in hdrs)
            table.AddColumn(new TableColumn($"[bold cyan]{Escape(header)}[/]"));

        if (rows.Count == 0)
        {
            table.AddRow(new[] { $"[grey]No records found.[/]" }
                .Concat(Enumerable.Repeat(string.Empty, Math.Max(0, hdrs.Length - 1)))
                .ToArray());
        }
        else
        {
            foreach (var row in rows)
            {
                table.AddRow(row
                    .Take(hdrs.Length)
                    .Concat(Enumerable.Repeat(string.Empty, Math.Max(0, hdrs.Length - row.Length)))
                    .Select(FormatTableCell)
                    .ToArray());
            }
        }

        AnsiConsole.Write(table);
    }

    public static void MetricDashboard((string Label, string Value, string Status)[] metrics)
    {
        var grid = new Grid();
        grid.AddColumn();
        grid.AddColumn();
        grid.AddColumn();

        for (var i = 0; i < metrics.Length; i += 3)
        {
            var row = new List<Spectre.Console.Rendering.IRenderable>();

            foreach (var metric in metrics.Skip(i).Take(3))
            {
                row.Add(
                    new Panel($"[bold white]{Escape(metric.Value)}[/]\n[grey]{Escape(metric.Label)}[/]")
                        .Header(StatusMarkup(metric.Status))
                        .Border(BoxBorder.Rounded)
                        .BorderColor(StatusColor(metric.Status)));
            }

            while (row.Count < 3)
                row.Add(new Markup(""));

            grid.AddRow(row.ToArray());
        }

        AnsiConsole.Write(grid);
    }

    private static string FormatTableCell(string cell)
    {
        var normalized = NormalizeStatus(cell);
        return StatusColor(normalized) == Color.White ? Escape(cell) : StatusMarkup(normalized);
    }

    public static void PaginatedTable(string[] hdrs, List<string[]> rows, int[]? widths = null, int pageSize = 10)
    {
        if (rows.Count == 0)
        {
            Table(hdrs, rows, widths);
            return;
        }

        var page = 0;
        var total = (int)Math.Ceiling(rows.Count / (double)pageSize);

        while (true)
        {
            Table(hdrs, rows.Skip(page * pageSize).Take(pageSize).ToList(), widths);
            AnsiConsole.MarkupLine($"[grey]Page {page + 1} of {total}[/]");

            var choices = new List<string>();
            if (page < total - 1) choices.Add("Next");
            if (page > 0) choices.Add("Previous");
            choices.Add("Back");

            var selected = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[cyan]Page action[/]")
                    .AddChoices(choices));

            if (selected == "Back") break;
            if (selected == "Next") page++;
            if (selected == "Previous") page--;
        }
    }

    public static async Task ShowProgressAsync(string message, int durationMs = 800)
    {
        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("cyan"))
            .StartAsync(Escape(message), async _ => await Task.Delay(durationMs));

        Success($"{message} completed.");
    }
}
