using System.Windows.Controls;

namespace v2rayN.Base;

internal interface IMyDGColumn
{
    string ExName { get; set; }
}

internal class MyDGTextColumn : DataGridTextColumn, IMyDGColumn
{
    public string ExName { get; set; }
}

internal class MyDGTemplateColumn : DataGridTemplateColumn, IMyDGColumn
{
    public string ExName { get; set; }
}
