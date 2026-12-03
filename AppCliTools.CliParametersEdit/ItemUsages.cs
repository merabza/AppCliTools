using System.Collections.Generic;
using AppCliTools.CliMenu;
using AppCliTools.CliTools.CliMenuCommands;

namespace AppCliTools.CliParametersEdit;

//სიის სტატუსში გამოყენების რაოდენობა და ჩანაწერის მენიუში გამოყენების ადგილები, ყველა სიისთვის ერთნაირად
public static class ItemUsages
{
    //რაოდენობა სტატუსის ბოლოშია; ცარიელი სტატუსისას მხოლოდ რაოდენობა ჩანს
    public static string AddUsageCount(string? status, IReadOnlyCollection<ItemUsage> usages)
    {
        string usageCount = $"Usage count: {usages.Count}";
        return string.IsNullOrWhiteSpace(status) ? usageCount : $"{status}, {usageCount}";
    }

    //ადგილები ჩანაწერის მენიუში ველების შემდეგ: არჩევისას პროგრამა ადგილის მენიუში გადადის
    public static void AddMenuItems(CliMenuSet itemSubMenuSet, IEnumerable<ItemUsage> usages)
    {
        foreach (ItemUsage usage in usages)
        {
            itemSubMenuSet.AddMenuItem(new InfoCliMenuCommand(usage.Name, usage.MenuLink));
        }
    }
}
