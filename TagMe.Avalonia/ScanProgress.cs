using TagMe.Avalonia.Models;

namespace TagMe.Avalonia;

public record ScanProgress(Track Track, int Processed, int Total)
{
    public int Percent => Total == 0 ? 100 : Processed * 100 / Total;
}