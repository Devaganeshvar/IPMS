using IPMS.Core.Interfaces;

namespace IPMS.Features.Dashboards;

public abstract class BaseMenu
{
    protected readonly Dictionary<int, ICommand> Commands = new();

    protected abstract string GetTitle();

    protected abstract void RegisterCommands();

    public void Run()
    {
        RegisterCommands();

        int maxOption = Commands.Count > 0
            ? Commands.Keys.Max()
            : 0;

        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                ConsoleHelper.Warning(
                    "Session expired. Please log in again.");

                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();

            ConsoleHelper.Banner(GetTitle());

            foreach (var command in Commands.OrderBy(c => c.Key))
            {
                ConsoleHelper.MenuOption(
                    command.Key,
                    command.Value.Label);
            }

            ConsoleHelper.MenuOption(0, "Logout");
            Console.WriteLine();

            int selectedOption =
                ConsoleHelper.PromptInt(
                    "Select option",
                    0,
                    maxOption);

            if (selectedOption == 0)
            {
                if (ConsoleHelper.Confirm("Logout?"))
                {
                    ConsoleHelper.Success(
                        $"Goodbye, {SessionManager.CurrentUsername}!");

                    SessionManager.Clear();
                    return;
                }

                continue;
            }

            if (Commands.TryGetValue(selectedOption, out var commandToExecute))
            {
                try
                {
                    commandToExecute.Execute();
                }
                catch (BackNavigationException)
                {
                    continue;
                }
                catch (IPMSException ex)
                {
                    ConsoleHelper.Error(ex.Message);
                }
                catch (Exception ex)
                {
                    ConsoleHelper.Error(
                        $"Unexpected error: {ex.Message}");
                }
            }
            else
            {
                ConsoleHelper.Error("Invalid option.");
            }
        }
    }
}

internal class ActionCommand : ICommand
{
    private readonly Action _action;

    public string Label { get; }

    public ActionCommand(string label, Action action)
    {
        Label = label;
        _action = action;
    }

    public void Execute()
    {
        _action.Invoke();
    }
}