namespace MLEngineer.Trainer.Models;

public class ModelInput
{
    public string Text { get; set; }
    public bool IsSpam { get; set; }
    public bool LessThanNMessages { get; set; }
    public float EmojisCount { get; set; }
}