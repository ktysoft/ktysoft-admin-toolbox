using System.ComponentModel;
using System.Runtime.InteropServices;

namespace KTYSoft.AdminTools.Core.Users;

public sealed class LocalUserItem
{
    public string Username { get; init; } = string.Empty;
    public bool Enabled { get; init; }
    public string Description { get; init; } = string.Empty;

    /// <summary>Hesap hiç kullanılmadıysa null.</summary>
    public DateTime? LastLogon { get; init; }
}

public sealed class LocalGroupItem
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IReadOnlyList<string> Members { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Yerel kullanıcı ve grup bilgilerini toplar (TASK-011). Yalnızca görüntüler.
/// Windows ağ yönetim API'si kullanılır: net.exe çıktısını ayrıştırmak boşluklu
/// adları ("NT AUTHORITY\INTERACTIVE") bölüyor ve Windows diline bağlı kalıyordu.
/// </summary>
public static class LocalUsersService
{
    private const int MaxPreferredLength = -1;
    private const int FilterNormalAccount = 2;
    private const int AccountDisabledFlag = 0x0002;

    public static IReadOnlyList<LocalUserItem> GetUsers() =>
        Read<UserInfo2>((out IntPtr buffer, out int read) =>
                NetUserEnum(null, 2, FilterNormalAccount, out buffer, MaxPreferredLength, out read, out _, IntPtr.Zero))
            .Select(u => new LocalUserItem
            {
                Username = u.Name ?? string.Empty,
                Enabled = (u.Flags & AccountDisabledFlag) == 0,
                Description = u.Comment ?? string.Empty,
                LastLogon = u.LastLogon == 0
                    ? null
                    : DateTimeOffset.FromUnixTimeSeconds(u.LastLogon).LocalDateTime
            })
            .OrderBy(u => u.Username, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public static IReadOnlyList<LocalGroupItem> GetGroups() =>
        Read<GroupInfo1>((out IntPtr buffer, out int read) =>
                NetLocalGroupEnum(null, 1, out buffer, MaxPreferredLength, out read, out _, IntPtr.Zero))
            .Select(g => new LocalGroupItem
            {
                Name = g.Name ?? string.Empty,
                Description = g.Comment ?? string.Empty,
                Members = GetMembers(g.Name ?? string.Empty)
            })
            .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    private static IReadOnlyList<string> GetMembers(string groupName)
    {
        try
        {
            return Read<GroupMembersInfo3>((out IntPtr buffer, out int read) =>
                    NetLocalGroupGetMembers(null, groupName, 3, out buffer, MaxPreferredLength, out read, out _, IntPtr.Zero))
                .Select(m => m.DomainAndName ?? string.Empty)
                .Where(n => n.Length > 0)
                .ToList();
        }
        catch (Win32Exception)
        {
            // Tek bir grubun üyeleri okunamazsa liste yine gösterilir.
            return Array.Empty<string>();
        }
    }

    private delegate int NetQuery(out IntPtr buffer, out int entriesRead);

    private static List<T> Read<T>(NetQuery query) where T : struct
    {
        var status = query(out var buffer, out var count);
        try
        {
            if (status != 0)
            {
                throw new Win32Exception(status);
            }

            var size = Marshal.SizeOf<T>();
            return Enumerable.Range(0, count)
                .Select(i => Marshal.PtrToStructure<T>(buffer + i * size))
                .ToList();
        }
        finally
        {
            if (buffer != IntPtr.Zero)
            {
                _ = NetApiBufferFree(buffer);
            }
        }
    }

    // USER_INFO_2
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct UserInfo2
    {
        public string? Name;
        public IntPtr Password;
        public uint PasswordAge;
        public uint Privilege;
        public string? HomeDir;
        public string? Comment;
        public uint Flags;
        public string? ScriptPath;
        public uint AuthFlags;
        public string? FullName;
        public string? UserComment;
        public string? Parameters;
        public string? Workstations;
        public uint LastLogon;
        public uint LastLogoff;
        public uint AccountExpires;
        public uint MaxStorage;
        public uint UnitsPerWeek;
        public IntPtr LogonHours;
        public uint BadPasswordCount;
        public uint LogonCount;
        public string? LogonServer;
        public uint CountryCode;
        public uint CodePage;
    }

    // LOCALGROUP_INFO_1
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct GroupInfo1
    {
        public string? Name;
        public string? Comment;
    }

    // LOCALGROUP_MEMBERS_INFO_3
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct GroupMembersInfo3
    {
        public string? DomainAndName;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetUserEnum(string? server, int level, int filter, out IntPtr buffer,
        int maxLength, out int entriesRead, out int totalEntries, IntPtr resumeHandle);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetLocalGroupEnum(string? server, int level, out IntPtr buffer,
        int maxLength, out int entriesRead, out int totalEntries, IntPtr resumeHandle);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetLocalGroupGetMembers(string? server, string group, int level, out IntPtr buffer,
        int maxLength, out int entriesRead, out int totalEntries, IntPtr resumeHandle);

    [DllImport("netapi32.dll")]
    private static extern int NetApiBufferFree(IntPtr buffer);
}
