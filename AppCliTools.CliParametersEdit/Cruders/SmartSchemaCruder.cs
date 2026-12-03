using System;
using System.Collections.Generic;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters;
using AppCliTools.CliParameters.FieldEditors;
using AppCliTools.CliParametersEdit.CliMenuCommands;
using AppCliTools.CliParametersEdit.FieldEditors;
using ParametersManagement.LibFileParameters.Interfaces;
using ParametersManagement.LibFileParameters.Models;
using ParametersManagement.LibParameters;

namespace AppCliTools.CliParametersEdit.Cruders;

public sealed class SmartSchemaCruder : ParCruder<SmartSchema>
{
    //ჭკვიანი სქემის გამოყენების ადგილები სქემის სახელით. მათ აპლიკაცია იძლევა. null — რაოდენობა სტატუსში არ ჩანს და
    //ადგილების სია მენიუში არ არის (სქემის არჩევა)
    private readonly Func<string, IReadOnlyList<ItemUsage>>? _getUsages;

    //public საჭიროა რეფლექსიით კონსტრუირებისას DictionaryFieldEditor კლასიდან
    // ReSharper disable once MemberCanBePrivate.Global
    public SmartSchemaCruder(IParametersManager parametersManager,
        Dictionary<string, SmartSchema> currentValuesDictionary,
        Func<string, IReadOnlyList<ItemUsage>>? getUsages = null) : base(parametersManager, currentValuesDictionary,
        "Smart Schema", "Smart Schemas")
    {
        _getUsages = getUsages;
        FieldEditors.Add(new IntFieldEditor(nameof(SmartSchema.LastPreserveCount), 1));
        FieldEditors.Add(new SmartSchemaDetailsFieldEditor(nameof(SmartSchema.Details), parametersManager));
    }

    public static SmartSchemaCruder Create(IParametersManager parametersManager)
    {
        var parameters = (IParametersWithSmartSchemas)parametersManager.Parameters;
        return new SmartSchemaCruder(parametersManager, parameters.SmartSchemas);
    }

    public override string? GetStatusFor(string name)
    {
        string? status = base.GetStatusFor(name);
        return _getUsages is null ? status : ItemUsages.AddUsageCount(status, _getUsages(name));
    }

    public override void FillDetailsSubMenu(CliMenuSet itemSubMenuSet, string itemName)
    {
        base.FillDetailsSubMenu(itemSubMenuSet, itemName);

        if (_getUsages is not null)
        {
            ItemUsages.AddMenuItems(itemSubMenuSet, _getUsages(itemName));
        }
    }

    protected override void FillListMenuAdditional(CliMenuSet cruderSubMenuSet)
    {
        var generateCommand = new GenerateStandardSmartSchemasCliMenuCommand(ParametersManager);
        cruderSubMenuSet.AddMenuItem(generateCommand);
    }
}
