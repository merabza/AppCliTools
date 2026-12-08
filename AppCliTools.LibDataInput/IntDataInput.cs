using System;
using System.Text;

namespace AppCliTools.LibDataInput;

public sealed class IntDataInput : DataInput
{
    private readonly Action<int> _clearCurrentInput;
    private readonly int _defaultValue;
    private readonly string _fieldName;
    private readonly Func<ConsoleKeyInfo> _readKey;

    public IntDataInput(string fieldName, int defaultValue = 0) : this(fieldName, defaultValue,
        () => Console.ReadKey(true), ClearCurrentInput)
    {
    }

    //lets tests feed the keys and watch the line clearing without a real console
    internal IntDataInput(string fieldName, int defaultValue, Func<ConsoleKeyInfo> readKey,
        Action<int> clearCurrentInput)
    {
        _fieldName = fieldName;
        _defaultValue = defaultValue;
        _readKey = readKey;
        _clearCurrentInput = clearCurrentInput;
    }

    public int Value { get; private set; }

    public override bool DoInput()
    {
        string prompt = $"{_fieldName} {(_defaultValue == 0 ? string.Empty : $"[{_defaultValue}]")}: ";
        Console.Write(prompt);

        int promptLength = prompt.Length;
        var sb = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo ch = _readKey();
            switch (ch.Key)
            {
                case ConsoleKey.Enter when sb.Length == 0:
                    Console.WriteLine(_defaultValue);
                    Value = _defaultValue;
                    return true;
                case ConsoleKey.Enter:
                    {
                        if (sb.Length > 0 && int.TryParse(sb.ToString(), out int result))
                        {
                            Value = result;
                            Console.WriteLine();
                            return true;
                        }

                        break;
                    }
                case ConsoleKey.Escape:
                    return false;
                case ConsoleKey.Backspace:
                    if (sb.Length > 0)
                    {
                        sb.Remove(sb.Length - 1, 1);
                        _clearCurrentInput(promptLength);
                        Console.Write(sb.ToString());
                    }

                    break;
            }

            //მინუსი მხოლოდ პირველ სიმბოლოდ მიიღება, რომ უარყოფითი რიცხვის (მაგ. -1) შეყვანაც შეიძლებოდეს
            string? key = sb.Length == 0 && ch.KeyChar == '-' ? "-" : ch.Key.IntValue();
            if (key == null)
            {
                continue;
            }

            sb.Append(key);
            Console.Write(key);
        }
    }
}
