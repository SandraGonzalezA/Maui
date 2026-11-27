using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MyApp.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private string _display = "0";
    private string _expression = string.Empty;
    private decimal? _firstOperand;
    private string? _pendingOperator;
    private bool _replaceDisplay;

    public MainViewModel()
    {
        DigitCommand = new Command<string>(AppendDigit);
        DecimalCommand = new Command(AppendDecimal);
        OperatorCommand = new Command<string>(ChooseOperator);
        EqualsCommand = new Command(Calculate);
        ClearCommand = new Command(Clear);
        BackspaceCommand = new Command(Backspace);
        PercentCommand = new Command(ApplyPercent);
        ToggleSignCommand = new Command(ToggleSign);
    }

    public string Display
    {
        get => _display;
        private set => SetProperty(ref _display, value);
    }

    public string Expression
    {
        get => _expression;
        private set => SetProperty(ref _expression, value);
    }

    public ICommand DigitCommand { get; }
    public ICommand DecimalCommand { get; }
    public ICommand OperatorCommand { get; }
    public ICommand EqualsCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand BackspaceCommand { get; }
    public ICommand PercentCommand { get; }
    public ICommand ToggleSignCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void AppendDigit(string? digit)
    {
        if (string.IsNullOrEmpty(digit))
            return;

        Display = _replaceDisplay || Display == "0"
            ? digit
            : Display + digit;
        _replaceDisplay = false;
    }

    private void AppendDecimal()
    {
        if (_replaceDisplay)
        {
            Display = "0.";
            _replaceDisplay = false;
            return;
        }

        if (!Display.Contains('.'))
            Display += ".";
    }

    private void ChooseOperator(string? operation)
    {
        if (string.IsNullOrEmpty(operation))
            return;

        if (_firstOperand is not null && _pendingOperator is not null && !_replaceDisplay)
            Calculate();

        if (!decimal.TryParse(Display, NumberStyles.Any, CultureInfo.InvariantCulture, out var operand))
            return;

        _firstOperand = operand;
        _pendingOperator = operation;
        Expression = $"{Format(operand)} {operation}";
        _replaceDisplay = true;
    }

    private void Calculate()
    {
        if (_firstOperand is null || _pendingOperator is null)
            return;

        if (!decimal.TryParse(Display, NumberStyles.Any, CultureInfo.InvariantCulture, out var secondOperand))
            return;

        decimal result;
        try
        {
            result = _pendingOperator switch
            {
                "+" => _firstOperand.Value + secondOperand,
                "-" => _firstOperand.Value - secondOperand,
                "\u2212" => _firstOperand.Value - secondOperand,
                "×" => _firstOperand.Value * secondOperand,
                "÷" => secondOperand == 0
                    ? throw new DivideByZeroException()
                    : _firstOperand.Value / secondOperand,
                _ => secondOperand
            };
        }
        catch (DivideByZeroException)
        {
            Expression = "Error";
            Display = "No se puede dividir entre cero";
            _firstOperand = null;
            _pendingOperator = null;
            _replaceDisplay = true;
            return;
        }

        Expression = $"{Format(_firstOperand.Value)} {_pendingOperator} {Format(secondOperand)} =";
        Display = Format(result);
        _firstOperand = null;
        _pendingOperator = null;
        _replaceDisplay = true;
    }

    private void Clear()
    {
        Display = "0";
        Expression = string.Empty;
        _firstOperand = null;
        _pendingOperator = null;
        _replaceDisplay = false;
    }

    private void Backspace()
    {
        if (_replaceDisplay)
            return;

        Display = Display.Length <= 1
            ? "0"
            : Display[..^1];
    }

    private void ApplyPercent()
    {
        if (decimal.TryParse(Display, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            Display = Format(value / 100m);
    }

    private void ToggleSign()
    {
        if (decimal.TryParse(Display, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            Display = Format(-value);
    }

    private static string Format(decimal value)
    {
        return value.ToString("0.##########", CultureInfo.InvariantCulture);
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
