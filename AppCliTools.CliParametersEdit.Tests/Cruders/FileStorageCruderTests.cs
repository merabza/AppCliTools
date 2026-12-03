using System.Collections.Generic;
using System.Linq;
using AppCliTools.CliMenu;
using AppCliTools.CliParametersEdit.Cruders;
using AppCliTools.CliTools.CliMenuCommands;
using Microsoft.Extensions.Logging;
using Moq;
using ParametersManagement.LibFileParameters.Interfaces;
using ParametersManagement.LibFileParameters.Models;
using ParametersManagement.LibParameters;

namespace AppCliTools.CliParametersEdit.Tests.Cruders;

public sealed class FileStorageCruderTests
{
    private const string StorageName = "Local";
    private const string StoragePath = @"D:\Backups";

    private readonly Dictionary<string, FileStorageData> _fileStorages = new()
    {
        [StorageName] = new FileStorageData { FileStoragePath = StoragePath }, ["Empty"] = new FileStorageData()
    };

    private readonly Mock<ILogger> _logger = new();
    private readonly Mock<IParametersWithFileStorages> _parameters = new();
    private readonly Mock<IParametersManager> _parametersManager = new();

    public FileStorageCruderTests()
    {
        _parameters.SetupGet(x => x.FileStorages).Returns(_fileStorages);
        _parametersManager.SetupGet(x => x.Parameters).Returns(_parameters.Object);
    }

    //the file storage choices (FileStorageNameFieldEditor) create the cruder without the places
    [Fact]
    public void GetStatusFor_WithoutUsages_ShowsOnlyThePath()
    {
        // Act & Assert
        Assert.Equal(StoragePath, FileStorageCruder.Create(_logger.Object, _parametersManager.Object)
            .GetStatusFor(StorageName));
    }

    //the list of the application's parameters editor also counts the places that use a file storage
    [Theory]
    [InlineData(StorageName, $"{StoragePath}, Usage count: 2")]
    [InlineData("Empty", "Usage count: 0")]
    public void GetStatusFor_WhenUsagesAreGiven_AddsTheUsageCountAfterThePath(string name, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CreateSut().GetStatusFor(name));
    }

    //the places come right after the fields (a local path shows only its path); choosing one goes to its menu
    [Fact]
    public void GetItemMenu_WhenUsagesAreGiven_ListsThePlacesAsMenuLinksAfterTheFields()
    {
        // Act
        List<CliMenuItem> menuItems = CliMenuTestAccess.GetMenuItems(CreateSut().GetItemMenu(StorageName));

        // Assert
        Assert.Equal(["File Storage Path", "P1", "P2"],
            menuItems.Select(x => x.MenuItemName).SkipLast(1).TakeLast(3));
        Assert.Equal(["L1", "L2"],
            menuItems.Select(x => x.CliMenuCommand).OfType<InfoCliMenuCommand>().Select(x => x.GetMenuLinkToGo()));
    }

    [Fact]
    public void GetItemMenu_WithoutUsages_ListsNoPlaces()
    {
        // Act
        CliMenuSet itemMenu = FileStorageCruder.Create(_logger.Object, _parametersManager.Object)
            .GetItemMenu(StorageName);

        // Assert
        Assert.DoesNotContain(CliMenuTestAccess.GetMenuItems(itemMenu), x => x.CliMenuCommand is InfoCliMenuCommand);
    }

    private FileStorageCruder CreateSut()
    {
        return new FileStorageCruder(_logger.Object, _parametersManager.Object, _fileStorages,
            name => name == StorageName ? [new ItemUsage("P1", "L1"), new ItemUsage("P2", "L2")] : []);
    }
}
