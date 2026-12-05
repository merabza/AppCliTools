namespace AppCliTools.CliParametersEdit;

//სიის ჩანაწერის (ფაილსაცავის, ჭკვიანი სქემის და სხვ.) გამოყენების ადგილი. Name ჩანაწერის მენიუში ჩანს, MenuLink კი იმ
//მენიუს ბმულია (მთავარი მენიუდან მენიუს ჩანაწერების სახელები "/"-ით), რომელშიც პროგრამა ამ ჩანაწერის არჩევისას გადადის
public sealed record ItemUsage(string Name, string MenuLink);
