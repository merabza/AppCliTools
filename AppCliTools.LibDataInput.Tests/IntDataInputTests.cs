using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace AppCliTools.LibDataInput.Tests;

//The test host has no console input, so the keys are fed through the internal constructor and the clearing of the
//input line is recorded instead of moving the cursor. Console.SetOut acts on the whole process: keep the tests that
//capture the console output in this one class (xUnit runs the tests of a class one after another)
public sealed class IntDataInputTests : IDisposable
{
    private const string FieldName = "Count";
    private const string Prompt = "Count : ";

    private static readonly ConsoleKeyInfo Backspace = new('\b', ConsoleKey.Backspace, false, false, false);
    private static readonly ConsoleKeyInfo Enter = new('\r', ConsoleKey.Enter, false, false, false);
    private static readonly ConsoleKeyInfo Escape = new('\u001b', ConsoleKey.Escape, false, false, false);
    private static readonly ConsoleKeyInfo LetterA = new('a', ConsoleKey.A, false, false, false);
    private static readonly ConsoleKeyInfo Minus = new('-', ConsoleKey.OemMinus, false, false, false);
    private static readonly ConsoleKeyInfo NumPadMinus = new('-', ConsoleKey.Subtract, false, false, false);
    private static readonly ConsoleKeyInfo ShiftMinus = new('_', ConsoleKey.OemMinus, true, false, false);

    private readonly List<int> _clearedFromColumns = [];
    private readonly StringWriter _consoleOutput = new(CultureInfo.InvariantCulture);
    private readonly TextWriter _originalConsoleOutput;

    public IntDataInputTests()
    {
        _originalConsoleOutput = Console.Out;
        Console.SetOut(_consoleOutput);
    }

    public void Dispose()
    {
        Console.SetOut(_originalConsoleOutput);
        _consoleOutput.Dispose();
    }

    [Fact]
    public void DoInput_WithoutDefaultValue_ShowsThePromptWithoutADefault()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Escape);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(Prompt, ConsoleText());
    }

    [Fact]
    public void DoInput_WithDefaultValue_ShowsTheDefaultInThePrompt()
    {
        // Arrange
        IntDataInput sut = CreateSut(5, Escape);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal("Count [5]: ", ConsoleText());
    }

    [Fact]
    public void DoInput_EnterWithoutTyping_AcceptsTheDefaultValue()
    {
        // Arrange
        IntDataInput sut = CreateSut(5, Enter);

        // Act
        bool result = sut.DoInput();

        // Assert
        Assert.True(result);
        Assert.Equal(5, sut.Value);
    }

    [Fact]
    public void DoInput_EnterWithoutTyping_ShowsTheDefaultValue()
    {
        // Arrange
        IntDataInput sut = CreateSut(5, Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal($"Count [5]: 5{Environment.NewLine}", ConsoleText());
    }

    [Fact]
    public void DoInput_DigitsThenEnter_AcceptsTheTypedNumber()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(4), Digit(2), Enter);

        // Act
        bool result = sut.DoInput();

        // Assert
        Assert.True(result);
        Assert.Equal(42, sut.Value);
    }

    [Fact]
    public void DoInput_DigitsThenEnter_EchoesTheDigitsAndEndsTheLine()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(4), Digit(2), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal($"{Prompt}42{Environment.NewLine}", ConsoleText());
    }

    [Fact]
    public void DoInput_NumPadDigits_AreAccepted()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, NumPadDigit(7), NumPadDigit(3), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(73, sut.Value);
    }

    //the parts count question of CrawlerConsole offers -1 for unlimited
    [Fact]
    public void DoInput_MinusAsFirstKey_AcceptsANegativeNumber()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Minus, Digit(1), Enter);

        // Act
        bool result = sut.DoInput();

        // Assert
        Assert.True(result);
        Assert.Equal(-1, sut.Value);
    }

    [Fact]
    public void DoInput_MinusAsFirstKey_EchoesTheMinus()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Minus, Digit(1), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal($"{Prompt}-1{Environment.NewLine}", ConsoleText());
    }

    [Fact]
    public void DoInput_NumPadMinusAsFirstKey_AcceptsANegativeNumber()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, NumPadMinus, Digit(7), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(-7, sut.Value);
    }

    [Fact]
    public void DoInput_MinusAfterADigit_IsIgnored()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(1), Minus, Digit(2), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(12, sut.Value);
    }

    [Fact]
    public void DoInput_SecondMinus_IsIgnored()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Minus, Minus, Digit(4), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(-4, sut.Value);
    }

    //Shift on the minus key types '_', not a minus
    [Fact]
    public void DoInput_ShiftMinus_IsIgnored()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, ShiftMinus, Digit(2), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(2, sut.Value);
    }

    [Fact]
    public void DoInput_EnterAfterOnlyMinus_KeepsReadingTheNumber()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Minus, Enter, Digit(5), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(-5, sut.Value);
    }

    [Fact]
    public void DoInput_EnterWithNumberTooLargeForInt_DoesNotAcceptIt()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, [.. Enumerable.Repeat(Digit(9), 10), Enter, Escape]);

        // Act
        bool result = sut.DoInput();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void DoInput_Escape_ReturnsFalse()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(1), Escape);

        // Act
        bool result = sut.DoInput();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void DoInput_NonDigitKey_IsIgnored()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, LetterA, Digit(5), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal($"{Prompt}5{Environment.NewLine}", ConsoleText());
    }

    [Fact]
    public void DoInput_BackspaceOnEmptyInput_DoesNotClearTheLine()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Backspace, Digit(7), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Empty(_clearedFromColumns);
        Assert.Equal(7, sut.Value);
    }

    [Fact]
    public void DoInput_Backspace_RemovesTheLastTypedKey()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(1), Digit(2), Backspace, Digit(3), Enter);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(13, sut.Value);
    }

    [Fact]
    public void DoInput_Backspace_ClearsTheLineAfterThePrompt()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(1), Digit(2), Backspace, Escape);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal(Prompt.Length, Assert.Single(_clearedFromColumns));
    }

    //the recorded clearing does not erase the captured text, so the rewritten input follows the old one
    [Fact]
    public void DoInput_Backspace_RewritesTheRemainingInput()
    {
        // Arrange
        IntDataInput sut = CreateSut(0, Digit(1), Digit(2), Backspace, Escape);

        // Act
        sut.DoInput();

        // Assert
        Assert.Equal($"{Prompt}121", ConsoleText());
    }

    //the test host has no console input, so the public constructor fails right after the prompt
    [Fact]
    public void DoInput_CreatedWithPublicConstructor_ReadsTheConsole()
    {
        // Arrange
        var sut = new IntDataInput(FieldName);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.DoInput());
        Assert.Equal(Prompt, ConsoleText());
    }

    private static ConsoleKeyInfo Digit(int digit)
    {
        return new ConsoleKeyInfo((char)('0' + digit), ConsoleKey.D0 + digit, false, false, false);
    }

    private static ConsoleKeyInfo NumPadDigit(int digit)
    {
        return new ConsoleKeyInfo((char)('0' + digit), ConsoleKey.NumPad0 + digit, false, false, false);
    }

    private IntDataInput CreateSut(int defaultValue, params ConsoleKeyInfo[] keys)
    {
        var pendingKeys = new Queue<ConsoleKeyInfo>(keys);
        return new IntDataInput(FieldName, defaultValue, pendingKeys.Dequeue, _clearedFromColumns.Add);
    }

    private string ConsoleText()
    {
        return _consoleOutput.ToString();
    }
}
