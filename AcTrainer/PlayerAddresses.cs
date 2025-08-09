namespace AcTrainer
{
    struct PlayerAddresses
    {
        public IntPtr Health;
        public IntPtr Ammo;
        public IntPtr Grenades;
        public IntPtr Armor;

        public IntPtr HeadX;
        public IntPtr HeadY;
        public IntPtr HeadZ;

        public IntPtr FootX;
        public IntPtr FootY;
        public IntPtr FootZ;

        public IntPtr Yaw;
        public IntPtr Pitch;

        public PlayerAddresses(IntPtr playerEntityAddr)
        {
            Health = playerEntityAddr + 0xEC;
            Ammo = playerEntityAddr + 0x140;
            Grenades = playerEntityAddr + 0x144;
            Armor = playerEntityAddr + 0xF0;

            HeadX = playerEntityAddr + 0x04;
            HeadY = playerEntityAddr + 0x08;
            HeadZ = playerEntityAddr + 0x0C;

            FootX = playerEntityAddr + 0x28;
            FootY = playerEntityAddr + 0x2C;
            FootZ = playerEntityAddr + 0x30;

            Yaw = playerEntityAddr + 0x34;
            Pitch = playerEntityAddr + 0x38;
        }

        // Temporary 
        public IntPtr X => HeadX;
        public IntPtr Y => HeadY;
        public IntPtr Z => HeadZ;
    }
}
