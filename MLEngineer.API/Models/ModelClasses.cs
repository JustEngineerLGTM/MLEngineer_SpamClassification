using Microsoft.ML.Data;
namespace MLEngineer.API.Models;

public class ModelInput
{
    public string Text { get; set; }
    public bool LessThanNMessages { get; set; }
    public float EmojisCount { get; set; }
}

public class ModelOutput
{
    [ColumnName("PredictedLabel")] public bool IsSpam { get; set; }

    public float Score { get; set; }
}