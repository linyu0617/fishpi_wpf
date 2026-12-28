namespace FishPi.Desktop.Models.User;

/// <summary>GET /api/v3/me/parking 片段（仅解析游园币余额字段 coins）。</summary>
public sealed class MeParkingSnapshotData
{
    public int Coins { get; init; }
}