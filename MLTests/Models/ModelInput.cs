namespace MLTests.Models;

class ModelInput
{
    public string Text { get; init; } = string.Empty;
    public bool LessThanNMessages { get; init; }
    public int EmojisCount { get; init; }
}