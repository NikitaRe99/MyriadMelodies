using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MyriadMelodies
{
    internal static class InputIntegrity
    {
        private const int TokenIntegrityLevel = 25;
        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const uint TokenQuery = 8;
        private static readonly int? Current = Read(Environment.ProcessId);

        public static bool IsHigher(int processId) => Current.HasValue && Read(processId) > Current.Value;

        // TOKEN_MANDATORY_LABEL begins with a SID pointer. Its final RID is the integrity level.
        // Unknown access is not proof of a mismatch. SendInput still reports actual failures.
        private static int? Read(int processId)
        {
            using var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
            if (process.IsInvalid) return null;
            if (!OpenProcessToken(process, TokenQuery, out var token)) return null;
            using (token)
            {
                GetTokenInformation(token, TokenIntegrityLevel, IntPtr.Zero, 0, out int size);
                if (size <= 0) return null;
                IntPtr buffer = Marshal.AllocHGlobal(size);
                try
                {
                    if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, size, out _)) return null;
                    IntPtr sid = Marshal.ReadIntPtr(buffer);
                    int count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
                    return count == 0 ? null : Marshal.ReadInt32(GetSidSubAuthority(sid, count - 1));
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
        }

        [DllImport("kernel32.dll")]
        private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int id);
        [DllImport("advapi32.dll")]
        private static extern bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token);
        [DllImport("advapi32.dll")]
        private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int type, IntPtr buffer, int size, out int needed);
        [DllImport("advapi32.dll")]
        private static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);
        [DllImport("advapi32.dll")]
        private static extern IntPtr GetSidSubAuthority(IntPtr sid, int index);
    }
}
