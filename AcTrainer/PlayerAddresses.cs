namespace AcTrainer
{
    struct PlayerAddresses
    {
        public IntPtr Health;
        public IntPtr Ammo;
        public IntPtr Grenades;
        public IntPtr Armor;
        public IntPtr X;
        public IntPtr Y;
        public IntPtr Z;

        public PlayerAddresses(IntPtr playerEntityAddr)
        {
            Health = playerEntityAddr + 0xEC;
            Ammo = playerEntityAddr + 0x140;
            Grenades = playerEntityAddr + 0x144;
            Armor = playerEntityAddr + 0xF0;
            X = playerEntityAddr + 0x04;
            Y = playerEntityAddr + 0x08;
            Z = playerEntityAddr + 0xC;
        }
    }
}