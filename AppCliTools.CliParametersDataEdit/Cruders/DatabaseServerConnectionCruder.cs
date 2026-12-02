using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters;
using AppCliTools.CliParameters.FieldEditors;
using AppCliTools.CliParametersApiClientsEdit.FieldEditors;
using AppCliTools.CliParametersDataEdit.CliMenuCommands;
using AppCliTools.CliParametersDataEdit.FieldEditors;
using AppCliTools.CliParametersDataEdit.Models;
using AppCliTools.CliTools.CliMenuCommands;
using DatabaseTools.DbTools.Models;
using Microsoft.Extensions.Logging;
using ParametersManagement.LibApiClientParameters;
using ParametersManagement.LibDatabaseParameters;
using ParametersManagement.LibParameters;
using SystemTools.SharedKernel;
using SystemTools.SystemToolsShared;
using ToolsManagement.DatabasesManagement;

namespace AppCliTools.CliParametersDataEdit.Cruders;

public sealed class DatabaseServerConnectionCruder : ParCruder<DatabaseServerConnectionData>
{
    private readonly IApplication _application;

    private readonly Func<DatabaseServerConnectionData, ApiClients, CancellationToken,
        ValueTask<Result<IDatabaseManager>>> _createDatabaseManager;

    //კავშირის გამოყენების ადგილები კავშირის სახელით. მათ აპლიკაცია იძლევა, რადგან მხოლოდ მან იცის, რომელი მისი
    //პარამეტრები მიუთითებს კავშირზე. null — რაოდენობა სტატუსში არ ჩანს და ადგილების სია მენიუში არ არის
    private readonly Func<string, IReadOnlyList<DatabaseServerConnectionUsage>>? _getUsages;

    private readonly IHttpClientFactory? _httpClientFactory;
    private readonly ILogger _logger;

    //public კონსტრუქტორი საჭიროა. გამოიყენება რეფლექსიით DictionaryFieldEditor-ში
    // ReSharper disable once MemberCanBePrivate.Global
    public DatabaseServerConnectionCruder(IApplication application, ILogger logger,
        IHttpClientFactory? httpClientFactory, IParametersManager parametersManager,
        Dictionary<string, DatabaseServerConnectionData> currentValuesDictionary,
        Func<string, IReadOnlyList<DatabaseServerConnectionUsage>>? getUsages = null) : this(application, logger,
        httpClientFactory, parametersManager, currentValuesDictionary,
        (databaseServerConnection, apiClients, cancellationToken) => DatabaseManagersFactory.CreateDatabaseManager(
            application.AppName, logger, true, databaseServerConnection, apiClients, httpClientFactory, null, null,
            cancellationToken), getUsages)
    {
    }

    //ტესტებისთვის: ბაზის მენეჯერი ბაზის სერვერთან დაკავშირების გარეშე
    internal DatabaseServerConnectionCruder(IApplication application, ILogger logger,
        IHttpClientFactory? httpClientFactory, IParametersManager parametersManager,
        Dictionary<string, DatabaseServerConnectionData> currentValuesDictionary,
        Func<DatabaseServerConnectionData, ApiClients, CancellationToken, ValueTask<Result<IDatabaseManager>>>
            createDatabaseManager, Func<string, IReadOnlyList<DatabaseServerConnectionUsage>>? getUsages = null) : base(
        parametersManager, currentValuesDictionary, "Database Server Connection", "Database Server Connections")
    {
        _application = application;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _createDatabaseManager = createDatabaseManager;
        _getUsages = getUsages;
        FieldEditors.Add(new EnumFieldEditor<EDatabaseProvider>(
            nameof(DatabaseServerConnectionData.DatabaseServerProvider), EDatabaseProvider.None));

        //მონაცემთა ბაზასთან დამაკავშირებელი ვებაგენტის სახელი
        if (httpClientFactory is not null)
        {
            FieldEditors.Add(new ApiClientNameFieldEditor(nameof(DatabaseServerConnectionData.DbWebAgentName), logger,
                httpClientFactory, ParametersManager, true));

            FieldEditors.Add(new RemoteDbConnectionNameFieldEditor(logger, httpClientFactory,
                nameof(DatabaseServerConnectionData.RemoteDbConnectionName), ParametersManager,
                nameof(DatabaseServerConnectionData.DbWebAgentName)));
        }

        FieldEditors.Add(new TextFieldEditor(nameof(DatabaseServerConnectionData.ServerAddress)));
        FieldEditors.Add(new BoolFieldEditor(nameof(DatabaseServerConnectionData.WindowsNtIntegratedSecurity)));
        FieldEditors.Add(new TextFieldEditor(nameof(DatabaseServerConnectionData.ServerUser)));
        FieldEditors.Add(new TextFieldEditor(nameof(DatabaseServerConnectionData.ServerPass), null, false,
            ParametersEditor.PasswordChar));
        FieldEditors.Add(new BoolFieldEditor(nameof(DatabaseServerConnectionData.TrustServerCertificate), true));
        FieldEditors.Add(new BoolFieldEditor(nameof(DatabaseServerConnectionData.Encrypt)));
        FieldEditors.Add(new IntFieldEditor(nameof(DatabaseServerConnectionData.ConnectionTimeOut), 15));
        //არასავალდებულოა: ბაზების სია ჩანაწერის სერვერიდან მოდის
        FieldEditors.Add(new DatabaseServerConnectionDatabaseNameFieldEditor(
            nameof(DatabaseServerConnectionData.DatabaseName),
            (databaseServerConnection, cancellationToken) =>
                _createDatabaseManager(databaseServerConnection, GetApiClients(), cancellationToken)));
        FieldEditors.Add(new DictionaryFieldEditor<DatabaseFoldersSetCruder, DatabaseFoldersSet>(
            nameof(DatabaseServerConnectionData.DatabaseFoldersSets),
            x => new DatabaseFoldersSetCruder(parametersManager, x)));
    }

    public static DatabaseServerConnectionCruder Create(IApplication application, ILogger logger,
        IHttpClientFactory? httpClientFactory, IParametersManager parametersManager)
    {
        var parameters = (IParametersWithDatabaseServerConnections)parametersManager.Parameters;
        return new DatabaseServerConnectionCruder(application, logger, httpClientFactory, parametersManager,
            parameters.DatabaseServerConnections);
    }

    public override bool CheckValidation(ItemData item)
    {
        try
        {
            DatabaseServerConnectionData databaseServerConnectionData = GetTItem(item);

            ApiClients apiClients = GetApiClients();

            // ReSharper disable once using
            // ReSharper disable once DisposableConstructor
            using var cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;
            token.ThrowIfCancellationRequested();

            Result<IDatabaseManager> createDatabaseManagerResult =
                _createDatabaseManager(databaseServerConnectionData, apiClients, token).Preserve().Result;

            if (createDatabaseManagerResult.IsFailure)
            {
                createDatabaseManagerResult.Error.PrintErrorsOnConsole();
                StShared.WriteErrorLine("dbManager could not created", true);
                return false;
            }

            Console.WriteLine("Try connect to server...");

            IDatabaseManager dbManager = createDatabaseManagerResult.Value;

            Result dbmTestConnectionResult = dbManager.TestConnection(null, token).Result;
            if (dbmTestConnectionResult.IsFailure)
            {
                dbmTestConnectionResult.Error.PrintErrorsOnConsole();
                return false;
            }

            if (dbManager is RemoteDatabaseManager)
            {
                return true;
            }

            //თუ დაკავშირება მოხერხდა, მაშინ დადგინდეს სერვერის მხარეს შემდეგი პარამეტრები:
            //ბექაპირების ფოლდერი, ბაზის აღდგენის ფოლდერი, ბაზის ლოგების ფაილის აღდგენის ფოლდერი.
            Result<DbServerInfo> getDbServerInfoResult = dbManager.GetDatabaseServerInfo(token).Result;
            if (getDbServerInfoResult.IsFailure)
            {
                getDbServerInfoResult.Error.PrintErrorsOnConsole();
                return false;
            }

            DbServerInfo dbServerInfo = getDbServerInfoResult.Value;

            Console.WriteLine($"Server Name is {dbServerInfo.ServerName}");
            Console.WriteLine(
                $"Server is {(dbServerInfo.AllowsCompression ? string.Empty : "NOT ")} Allows Compression");
            Result<bool> isServerLocalResult = dbManager.IsServerLocal(token).Result;
            //შეცდომის დროს Value-ს წაკითხვა გამონაკლისს ისვრის, ამიტომ იკითხება მხოლოდ წარმატებისას
            if (isServerLocalResult.IsSuccess)
            {
                string notOrNot = isServerLocalResult.Value ? string.Empty : "NOT ";
                Console.WriteLine($"Server is {notOrNot} local");
            }
            else
            {
                Console.WriteLine("Server is local or not is not detected");
            }

            Console.WriteLine($"Server Product Version is {dbServerInfo.ServerProductVersion}");
            Console.WriteLine($"Server Instance Name is {dbServerInfo.ServerInstanceName}");
            Console.WriteLine($"Backup Directory is {dbServerInfo.BackupDirectory}");
            Console.WriteLine($"Default Data Directory is {dbServerInfo.DefaultDataDirectory}");
            Console.WriteLine($"Default Log Directory is {dbServerInfo.DefaultLogDirectory}");

            databaseServerConnectionData.SetDefaultFolders(dbServerInfo);

            return true;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Operation was canceled.");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An exception occurred while validating the database server connection.");
        }

        return false;
    }

    private ApiClients GetApiClients()
    {
        var acParameters = (IParametersWithApiClients)ParametersManager.Parameters;
        return new ApiClients(acParameters.ApiClients);
    }

    protected override void CheckFieldsEnables(ItemData itemData, string? lastEditedFieldName = null)
    {
        var databaseServerConnection = (DatabaseServerConnectionData)itemData;

        EDatabaseProvider databaseServerProvider = databaseServerConnection.DatabaseServerProvider;
        (bool toReturn, bool enablePassword, bool enableUser, bool enableServerProps, bool enableSqlServerProps,
                bool enableWebAgentProps) =
            EnableDisableByDatabaseProvider(databaseServerProvider, databaseServerConnection);
        if (toReturn)
        {
            return;
        }

        //EnableFieldByName(nameof(DatabaseServerConnectionData.DatabaseServerProvider));

        EnableFieldByName(nameof(DatabaseServerConnectionData.DbWebAgentName), enableWebAgentProps);

        EnableFieldByName(nameof(DatabaseServerConnectionData.RemoteDbConnectionName), enableWebAgentProps);
        //EnableFieldByName(nameof(DatabaseServerConnectionData.FullDbBackupParameters), !enableWebAgentProps);
        EnableFieldByName(nameof(DatabaseServerConnectionData.DatabaseFoldersSets), !enableWebAgentProps);

        EnableFieldByName(nameof(DatabaseServerConnectionData.ServerAddress), enableServerProps);
        EnableFieldByName(nameof(DatabaseServerConnectionData.WindowsNtIntegratedSecurity), enableSqlServerProps);

        EnableFieldByName(nameof(DatabaseServerConnectionData.ServerUser), enableUser);

        EnableFieldByName(nameof(DatabaseServerConnectionData.ServerPass), enablePassword);

        EnableFieldByName(nameof(DatabaseServerConnectionData.TrustServerCertificate), enableSqlServerProps);
        EnableFieldByName(nameof(DatabaseServerConnectionData.ConnectionTimeOut), enableServerProps);
        EnableFieldByName(nameof(DatabaseServerConnectionData.Encrypt), enableSqlServerProps);
        //ბაზის სახელი ConnectionString-ისთვისაა, ამიტომ მხოლოდ იმ პროვაიდერებს აქვთ, რომლებისთვისაც ის იქმნება
        EnableFieldByName(nameof(DatabaseServerConnectionData.DatabaseName),
            DatabaseServerConnectionStringConverter.CanCreateConnectionString(databaseServerProvider));

        if (lastEditedFieldName != nameof(DatabaseServerConnectionData.ServerUser) &&
            lastEditedFieldName != nameof(DatabaseServerConnectionData.ServerPass) &&
            lastEditedFieldName != nameof(DatabaseServerConnectionData.ServerAddress))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(databaseServerConnection.ServerAddress) &&
            !string.IsNullOrWhiteSpace(databaseServerConnection.ServerUser) &&
            !string.IsNullOrWhiteSpace(databaseServerConnection.ServerPass))
        {
            CheckValidation(itemData);
        }
    }

    private (bool, bool, bool, bool, bool, bool) EnableDisableByDatabaseProvider(
        EDatabaseProvider databaseServerProvider, DatabaseServerConnectionData databaseServerConnection)
    {
        switch (databaseServerProvider)
        {
            case EDatabaseProvider.None:
                EnableAllFieldButOne(nameof(DatabaseServerConnectionData.DatabaseServerProvider), false);
                return (true, false, false, false, false, false);
            case EDatabaseProvider.SqlServer:
                bool enablePassword = !databaseServerConnection.WindowsNtIntegratedSecurity;
                return (false, enablePassword, enablePassword, true, true, false);
            //MariaDB-ს Windows-ის ავთენტიფიკაცია, TrustServerCertificate და Encrypt არ აქვს
            case EDatabaseProvider.MariaDb:
                return (false, true, true, true, false, false);
            case EDatabaseProvider.SqLite:
            case EDatabaseProvider.OleDb:
                return (false, true, false, false, false, false);
            case EDatabaseProvider.WebAgent:
                return (false, false, false, false, false, true);
            default:
                throw new ArgumentOutOfRangeException(nameof(databaseServerProvider), databaseServerProvider,
                    "Unexpected database server provider value.");
        }
    }

    public override string GetStatusFor(string name)
    {
        var databaseServerConnection = (DatabaseServerConnectionData?)GetItemByName(name);
        string status =
            $"{databaseServerConnection?.DatabaseServerProvider.ToString()}: {databaseServerConnection?.ServerAddress}";
        return _getUsages is null ? status : $"{status}, Usage count: {_getUsages(name).Count}";
    }

    public override void FillDetailsSubMenu(CliMenuSet itemSubMenuSet, string itemName)
    {
        base.FillDetailsSubMenu(itemSubMenuSet, itemName);

        AddServerCommands(itemSubMenuSet, itemName);

        if (_getUsages is null)
        {
            return;
        }

        //კავშირის გამოყენების ადგილები ბრძანებების შემდეგ: არჩევისას პროგრამა ადგილის მენიუში გადადის
        foreach (DatabaseServerConnectionUsage usage in _getUsages(itemName))
        {
            itemSubMenuSet.AddMenuItem(new InfoCliMenuCommand(usage.Name, usage.MenuLink));
        }
    }

    private void AddServerCommands(CliMenuSet itemSubMenuSet, string itemName)
    {
        var parameters = (IParametersWithDatabaseServerConnections)ParametersManager.Parameters;
        DatabaseServerConnectionData databaseServerConnectionDataByKey = parameters.DatabaseServerConnections[itemName];

        if (databaseServerConnectionDataByKey.DatabaseServerProvider == EDatabaseProvider.WebAgent)
        {
            return;
        }

        var getDbServerFoldersCliMenuCommand = new GetDbServerFoldersCliMenuCommand(_application.AppName, _logger,
            _httpClientFactory, itemName, ParametersManager);
        itemSubMenuSet.AddMenuItem(getDbServerFoldersCliMenuCommand);

        if (!DatabaseServerConnectionStringConverter.CanCreateConnectionString(databaseServerConnectionDataByKey
                .DatabaseServerProvider))
        {
            return;
        }

        itemSubMenuSet.AddMenuItem(new GenerateConnectionStringCliMenuCommand(itemName, ParametersManager));
        itemSubMenuSet.AddMenuItem(new SetParametersFromConnectionStringCliMenuCommand(itemName, ParametersManager));
    }
}
