using Microsoft.ML.Data;
namespace MLEngineer.API.Models;

public class ModelInput
{
    public string Text { get; set; }
    public bool Label { get; set; }
    public bool LessThanNMessages { get; set; }
    public bool MoreThanNEmojis { get; set; }
}

public class ModelOutput
{
    [ColumnName("PredictedLabel")] public bool IsSpam { get; set; }

    public float Score { get; set; }
}