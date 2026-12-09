using System;
using System.Runtime.InteropServices;

namespace NetBanana.Logs
{
    public sealed class ConsoleWindow
    {
        private const string KERNEL_LIBRARY = "kernel32.dll";
        private const int STANDARD_INPUT_HANDLE = -10;
        private const uint QUICK_EDIT_MODE = 0x0040;
        private const uint EXTENDED_FLAGS = 0x0080;

        public bool TryDisableQuickEdit()
        {
            IntPtr inputHandle = GetStdHandle(STANDARD_INPUT_HANDLE);

            if (!GetConsoleMode(inputHandle, out uint consoleMode))
                return false;

            return SetConsoleMode(inputHandle, (consoleMode & ~QUICK_EDIT_MODE) | EXTENDED_FLAGS);
        }

        [DllImport(KERNEL_LIBRARY, SetLastError = true)]
        private static extern IntPtr GetStdHandle(int standardHandle);

        [DllImport(KERNEL_LIBRARY, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetConsoleMode(IntPtr consoleHandle, out uint consoleMode);

        [DllImport(KERNEL_LIBRARY, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetConsoleMode(IntPtr consoleHandle, uint consoleMode);
    }
}
