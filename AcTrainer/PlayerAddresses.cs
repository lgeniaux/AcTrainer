namespace AcTrainer
{
    struct PlayerAddresses
    {
        public IntPtr Health;
        public IntPtr Ammo;
        public IntPtr Grenades;
        public IntPtr Armor;

        public PlayerAddresses(IntPtr playerEntityAddr)
        {
            Health = playerEntityAddr + 0xEC;
            Ammo = playerEntityAddr + 0x140;
            Grenades = playerEntityAddr + 0x144;
            Armor = playerEntityAddr + 0xF0;
        }
    }
}