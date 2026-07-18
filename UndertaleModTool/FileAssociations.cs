using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UndertaleModTool;

internal class FileAssociations
{
    /// <summary>
    /// GameMaker WAD 使用的所有文件扩展名。
    /// </summary>
    public static readonly IReadOnlyList<string> Extensions = new string[] { ".win", ".unx", ".ios", ".droid", ".3ds", ".symbian" };

    // Windows 导入
    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(long wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
    private const long SHCNE_ASSOCCHANGED = 0x08000000;

    // 用于文件关联的类名
    private const string SoftwareClassName = "UndertaleModTool";

    /// <summary>
    /// 设置 Windows 注册表子项的值。
    /// </summary>
    /// <param name="parent">父注册表项。</param>
    /// <param name="name">子项名称。</param>
    /// <param name="value">要设置的子项值。</param>
    /// <returns>如果有任何更改则返回 <see langword="true"/>；否则返回 <see langword="false"/>。</returns>
    private static bool SetSubkeyValue(RegistryKey parent, string name, string value)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return false;
        }

        RegistryKey subkey = parent.CreateSubKey(name);
        if (subkey.GetValue("") is string existingValue && existingValue == value)
        {
            // 现有值相同，无需更改
            return false;
        }

        // 更改实际值
        subkey.SetValue("", value, RegistryValueKind.String);
        return true;
    }

    /// <summary>
    /// 创建文件关联。
    /// </summary>
    public static void CreateAssociations()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }

        // 获取此可执行文件的路径（供后续启动使用）
        string procFileName = Environment.ProcessPath;

        // 为该工具创建软件类
        RegistryKey HKCU_Classes = Registry.CurrentUser.OpenSubKey(@"Software\Classes", true);
        RegistryKey UndertaleModTool_app = HKCU_Classes.CreateSubKey(SoftwareClassName);
        UndertaleModTool_app.SetValue("", SoftwareClassName);

        // 创建启动命令
        bool anythingChanged = false;
        anythingChanged |= SetSubkeyValue(UndertaleModTool_app, @"shell\open\command", $"\"{procFileName}\" \"%1\"");
        anythingChanged |= SetSubkeyValue(UndertaleModTool_app, @"shell\launch\command", $"\"{procFileName}\" \"%1\" launch");
        anythingChanged |= SetSubkeyValue(UndertaleModTool_app, @"shell\launch", "正常运行游戏");
        anythingChanged |= SetSubkeyValue(UndertaleModTool_app, @"shell\special_launch\command", $"\"{procFileName}\" \"%1\" special_launch");
        anythingChanged |= SetSubkeyValue(UndertaleModTool_app, @"shell\special_launch", "运行扩展选项");

        // 关联文件扩展名
        foreach (string extStr in Extensions)
        {
            anythingChanged |= SetSubkeyValue(HKCU_Classes, extStr, SoftwareClassName);
        }

        // 如果有任何更改，发送通知
        if (anythingChanged)
        {
            SHChangeNotify(SHCNE_ASSOCCHANGED, 0, IntPtr.Zero, IntPtr.Zero);
        }
    }

    /// <summary>
    /// 移除文件关联。
    /// </summary>
    public static void RemoveAssociations()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }

        // 移除该工具的软件类
        RegistryKey HKCU_Classes = Registry.CurrentUser.OpenSubKey(@"Software\Classes", true);
        HKCU_Classes.DeleteSubKeyTree(SoftwareClassName);

        // 解除文件扩展名的关联（如果专门关联到 UndertaleModTool）
        bool anythingRemoved = false;
        foreach (string extStr in Extensions)
        {
            RegistryKey key = HKCU_Classes.OpenSubKey(extStr);
            if (key is not null && key.GetValue("") is string value && value == SoftwareClassName)
            {
                HKCU_Classes.DeleteSubKeyTree(extStr);
                anythingRemoved = true;
            }
        }

        // 如果移除了任何扩展名，发送通知
        if (anythingRemoved)
        {
            SHChangeNotify(SHCNE_ASSOCCHANGED, 0, IntPtr.Zero, IntPtr.Zero);
        }
    }
}
