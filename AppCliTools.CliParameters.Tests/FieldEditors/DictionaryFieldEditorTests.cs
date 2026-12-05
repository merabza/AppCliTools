using System.Collections.Generic;
using AppCliTools.CliParameters.Cruders;
using AppCliTools.CliParameters.FieldEditors;
using SystemTools.SystemToolsShared;
using Xunit;

namespace AppCliTools.CliParameters.Tests.FieldEditors;

public sealed class DictionaryFieldEditorTests
{
    private Dictionary<string, ItemData>? _cruderDictionary;

    private DictionaryFieldEditor<TestListCruder, ItemData> CreateSut()
    {
        return new DictionaryFieldEditor<TestListCruder, ItemData>(nameof(TestRecord.Items), x =>
        {
            _cruderDictionary = x;
            return new TestListCruder();
        });
    }

    //a new record of a cruder gets the default of every field editor, so a null default would replace the
    //dictionary that the model creates (a new project had null Endpoints and RouteClasses, and the registry sync failed)
    [Fact]
    public void SetDefault_WhenCalled_SetsAnEmptyDictionary()
    {
        // Arrange
        var record = new TestRecord { Items = null };

        // Act
        CreateSut().SetDefault(record);

        // Assert
        Assert.NotNull(record.Items);
        Assert.Empty(record.Items);
    }

    //the items added through the list menu must reach the record, so the cruder gets the dictionary of the record
    [Fact]
    public void GetSubMenu_WhenTheDictionaryIsNull_GivesTheCruderANewDictionaryOfTheRecord()
    {
        // Arrange
        var record = new TestRecord { Items = null };

        // Act
        CreateSut().GetSubMenu(record);

        // Assert
        Assert.NotNull(record.Items);
        Assert.Same(record.Items, _cruderDictionary);
    }

    [Fact]
    public void GetSubMenu_WithADictionary_GivesTheCruderThatDictionary()
    {
        // Arrange
        Dictionary<string, ItemData> items = new() { ["First"] = new ItemData() };
        var record = new TestRecord { Items = items };

        // Act
        CreateSut().GetSubMenu(record);

        // Assert
        Assert.Same(items, _cruderDictionary);
        Assert.Same(items, record.Items);
    }

    private sealed class TestRecord : ItemData
    {
        public Dictionary<string, ItemData>? Items { get; set; }
    }

    private sealed class TestListCruder : SimpleNamesListCruder
    {
        public TestListCruder() : base("Name", "Names")
        {
        }

        protected override List<string> GetList()
        {
            return [];
        }
    }
}
