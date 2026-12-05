using System.Collections.Generic;
using System.Linq;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters.FieldEditors;
using AppCliTools.CliParametersEdit.CliMenuCommands;
using AppCliTools.CliParametersEdit.Cruders;
using AppCliTools.CliParametersEdit.FieldEditors;
using AppCliTools.CliTools.CliMenuCommands;
using Moq;
using ParametersManagement.LibFileParameters.Interfaces;
using ParametersManagement.LibFileParameters.Models;
using ParametersManagement.LibParameters;

namespace AppCliTools.CliParametersEdit.Tests.Cruders;

public sealed class SmartSchemaCruderTests
{
    private readonly Mock<IParametersWithSmartSchemas> _parameters = new();
    private readonly Mock<IParametersManager> _parametersManager = new();
    private readonly Dictionary<string, SmartSchema> _smartSchemas = new() { ["Daily"] = new SmartSchema() };

    public SmartSchemaCruderTests()
    {
        _parameters.SetupGet(x => x.SmartSchemas).Returns(_smartSchemas);
        _parametersManager.SetupGet(x => x.Parameters).Returns(_parameters.Object);
    }

    //a schema is edited by the count of the newest copies to keep and by its details
    [Fact]
    public void Constructor_WhenCalled_EditsLastPreserveCountAndDetails()
    {
        // Act
        var sut = new SmartSchemaCruder(_parametersManager.Object, _smartSchemas);

        // Assert
        List<FieldEditor> fieldEditors = CliMenuTestAccess.GetFieldEditors(sut);
        Assert.Equal([nameof(SmartSchema.LastPreserveCount), nameof(SmartSchema.Details)],
            fieldEditors.Select(x => x.PropertyName));
        Assert.IsType<IntFieldEditor>(fieldEditors[0]);
        Assert.IsType<SmartSchemaDetailsFieldEditor>(fieldEditors[1]);
    }

    [Fact]
    public void Constructor_WhenCalled_NamesTheRecordsSmartSchemas()
    {
        // Act
        var sut = new SmartSchemaCruder(_parametersManager.Object, _smartSchemas);

        // Assert
        Assert.Equal("Smart Schema", sut.CrudName);
        Assert.Equal("Smart Schemas", sut.CrudNamePlural);
    }

    [Fact]
    public void Create_WhenCalled_EditsTheSmartSchemasOfTheParameters()
    {
        // Act
        var sut = SmartSchemaCruder.Create(_parametersManager.Object);

        // Assert
        Assert.Equal(["Daily"], sut.GetKeys());
    }

    [Fact]
    public void GetListMenu_WhenCalled_OffersToGenerateTheStandardSchemas()
    {
        // Arrange
        var sut = new SmartSchemaCruder(_parametersManager.Object, _smartSchemas);

        // Act
        CliMenuSet listMenu = sut.GetListMenu();

        // Assert
        Assert.Single(CliMenuTestAccess.GetMenuItems(listMenu),
            x => x.CliMenuCommand is GenerateStandardSmartSchemasCliMenuCommand);
    }

    //the list of the application's parameters editor also counts the places that use a schema; a schema has no other
    //status
    [Fact]
    public void GetStatusFor_WhenUsagesAreGiven_ShowsTheUsageCount()
    {
        // Act & Assert
        Assert.Equal("Usage count: 1", CreateSutWithUsages().GetStatusFor("Daily"));
        Assert.Null(SmartSchemaCruder.Create(_parametersManager.Object).GetStatusFor("Daily"));
    }

    //the places come right after the fields; choosing one goes to its menu
    [Fact]
    public void GetItemMenu_WhenUsagesAreGiven_ListsThePlacesAsMenuLinksAfterTheFields()
    {
        // Act
        List<CliMenuItem> menuItems = CliMenuTestAccess.GetMenuItems(CreateSutWithUsages().GetItemMenu("Daily"));

        // Assert
        Assert.Equal(["Details", "Editor/Smart Schema Name"],
            menuItems.Select(x => x.MenuItemName).SkipLast(1).TakeLast(2));
        Assert.Equal("Editor",
            Assert.Single(menuItems.Select(x => x.CliMenuCommand).OfType<InfoCliMenuCommand>()).GetMenuLinkToGo());
    }

    [Fact]
    public void GetItemMenu_WithoutUsages_ListsNoPlaces()
    {
        // Act
        CliMenuSet itemMenu = SmartSchemaCruder.Create(_parametersManager.Object).GetItemMenu("Daily");

        // Assert
        Assert.DoesNotContain(CliMenuTestAccess.GetMenuItems(itemMenu), x => x.CliMenuCommand is InfoCliMenuCommand);
    }

    private SmartSchemaCruder CreateSutWithUsages()
    {
        return new SmartSchemaCruder(_parametersManager.Object, _smartSchemas,
            name => name == "Daily" ? [new ItemUsage("Editor/Smart Schema Name", "Editor")] : []);
    }
}
