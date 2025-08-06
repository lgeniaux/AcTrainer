namespace AcTrainer{
    class CheatToggle
    {
        private bool _enabled = false;
        public bool IsEnabled => _enabled;

        public CheatToggle(IntPtr address, int value, MemoryClient memory)
        { 
            Thread cheatThread = new Thread(() =>
            {
                while (true)
                {
                    if (_enabled)
                        memory.WriteInt(address, value);
                    Thread.Sleep(100);
                }
            });
            cheatThread.IsBackground = true;
            cheatThread.Start();
        }

        public void Toggle()
        {
            _enabled = !_enabled;
        }
    }
}