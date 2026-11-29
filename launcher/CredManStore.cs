using System.Runtime.InteropServices;
using System.Text;

namespace PriorityAgent;

/// <summary>Read Medatech ERP username from Windows CredMan (FR #814). Never logs passwords.</summary>
public static class CredManStore
{
    public const string TargetEnv = "PRIORITY_AGENT_MEDATECH_CREDMAN_TARGET";
    public const string TestUsernameEnv = "PRIORITY_AGENT_TEST_CREDMAN_USERNAME";
    public const string DefaultTarget = "CE/Priority/Medatech";

    public static string ResolveTarget()
    {
        string? raw = Environment.GetEnvironmentVariable(TargetEnv);
        if (!string.IsNullOrWhiteSpace(raw))
            return raw.Trim();
        return DefaultTarget;
    }

    public static bool HasPassword(string? target = null)
    {
        target ??= ResolveTarget();
        string? testPass = Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD");
        if (!string.IsNullOrEmpty(testPass))
            return true;
        return TryReadCredential(target, out _, out _, out bool hasBlob) && hasBlob;
    }

    /// <summary>CredMan UserName for the target, or test override. Never returns password.</summary>
    public static string? ReadUsername(string? target = null)
    {
        target ??= ResolveTarget();
        string? test = Environment.GetEnvironmentVariable(TestUsernameEnv);
        if (!string.IsNullOrWhiteSpace(test))
            return test.Trim();
        if (TryReadCredential(target, out string? user, out _, out _))
            return user;
        return null;
    }

    static bool TryReadCredential(string target, out string? username, out string? password, out bool hasPasswordBlob)
    {
        username = null;
        password = null;
        hasPasswordBlob = false;
        if (!OperatingSystem.IsWindows())
            return false;

        IntPtr ptr = IntPtr.Zero;
        try
        {
            if (!CredRead(target, CRED_TYPE_GENERIC, 0, out ptr))
                return false;
            var cred = Marshal.PtrToStructure<NativeCredential>(ptr);
            username = (cred.UserName ?? "").Trim();
            if (cred.CredentialBlob != IntPtr.Zero && cred.CredentialBlobSize > 0)
            {
                hasPasswordBlob = true;
                password = Marshal.PtrToStringUni(cred.CredentialBlob, (int)cred.CredentialBlobSize / 2);
            }
            return username.Length > 0;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (ptr != IntPtr.Zero)
                CredFree(ptr);
        }
    }

    const uint CRED_TYPE_GENERIC = 1;

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll")]
    static extern void CredFree(IntPtr cred);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NativeCredential
    {
        public uint Flags;
        public uint Type;
        public string TargetName;
        public string Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public string TargetAlias;
        public string UserName;
    }
}