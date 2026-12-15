namespace OneWingedHuman
{
    /// <summary>Konstanta global game. Ubah di sini kalau jumlah slot / nama scene berubah.</summary>
    public static class GameConfig
    {
        public const int InventorySlots = 6;   // total kotak inventory
        public const int SecretSlot = 4;       // indeks kotak "?" (0 = paling kiri, jadi 4 = kotak ke-5)
        public const int GallerySlots = 8;     // total gambar di Gallery

        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Game";
    }
}
