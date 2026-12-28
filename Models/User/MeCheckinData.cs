namespace FishPi.Desktop.Models.User;

/// <summary>GET /api/v3/me/checkin</summary>
public sealed class MeCheckinData
{
    public bool CheckedIn { get; init; }

    /// <summary>今日活跃度百分比数值（如 10.7 表示 10.7%）。</summary>
    public double Liveness { get; init; }

    public double Threshold { get; init; }

    public int Streak { get; init; }
}