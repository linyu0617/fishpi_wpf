namespace FishPi.Desktop.Models.User;

/// <summary>GET /api/v3/me/pet 片段（游园币与停车接口共用钱包时作兜底）。</summary>
public sealed class MePetWalletData
{
    public MePetWallet? Wallet { get; init; }

    public sealed class MePetWallet
    {
        public int Coins { get; init; }
    }
}