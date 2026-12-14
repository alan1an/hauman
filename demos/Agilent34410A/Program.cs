using Ivi.Visa;
using Keysight.Visa;

namespace Agilent34410A.Demo;

/// <summary>
/// Minimal GPIB demo for Agilent/Keysight 34410A:
/// open session → *IDN? → configure DCV → READ? → close.
/// </summary>
internal static class Program
{
    private const string DefaultResource = "GPIB0::22::INSTR";
    private const int OpenTimeoutMs = 5000;
    private const int IoTimeoutMs = 10000;

    private static int Main(string[] args)
    {
        if (HasHelpFlag(args))
        {
            PrintUsage();
            return 0;
        }

        var resource = ResolveResource(args);
        Console.WriteLine($"VISA 资源字符串: {resource}");
        Console.WriteLine("正在打开会话...");

        ResourceManager? manager = null;
        IMessageBasedSession? session = null;

        try
        {
            manager = new ResourceManager();
            session = (IMessageBasedSession)manager.Open(
                resource,
                AccessModes.None,
                OpenTimeoutMs);

            session.TimeoutMilliseconds = IoTimeoutMs;
            // Prefer termination character for SCPI replies from the 34410A.
            session.TerminationCharacterEnabled = true;

            Console.WriteLine("会话已打开。");
            Console.WriteLine();

            // 1) Identify
            var idn = Query(session, "*IDN?");
            Console.WriteLine($"*IDN? → {idn}");
            Console.WriteLine();

            // 2) Configure a simple DC voltage measurement (auto range)
            Write(session, "CONF:VOLT:DC");
            Console.WriteLine("已发送: CONF:VOLT:DC");

            // 3) Trigger a reading
            var reading = Query(session, "READ?");
            Console.WriteLine($"READ?  → {reading} V (DC)");
            Console.WriteLine();

            Console.WriteLine("测量完成。");
            return 0;
        }
        catch (NativeVisaException ex)
        {
            Console.Error.WriteLine($"VISA 错误: {ex.Message}");
            Console.Error.WriteLine($"  错误码: 0x{ex.ErrorCode:X8}");
            Console.Error.WriteLine();
            Console.Error.WriteLine("请检查：");
            Console.Error.WriteLine("  1) 已安装 Keysight IO Libraries Suite 2025 Update 1 或更高版本");
            Console.Error.WriteLine("  2) Connection Expert 中能看到该 GPIB 仪器");
            Console.Error.WriteLine("  3) 资源字符串中的板卡号/主地址是否正确（默认 GPIB0::22::INSTR）");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"失败: {ex.Message}");
            return 1;
        }
        finally
        {
            if (session is not null)
            {
                try
                {
                    session.Dispose();
                    Console.WriteLine("会话已关闭。");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"关闭会话时出错: {ex.Message}");
                }
            }

            if (manager is not null)
            {
                try
                {
                    manager.Dispose();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"释放 ResourceManager 时出错: {ex.Message}");
                }
            }
        }
    }

    private static string ResolveResource(string[] args)
    {
        // Priority: --resource / -r → first non-flag arg → env AGILENT_34410A_VISA → default
        for (var i = 0; i < args.Length; i++)
        {
            if ((args[i] is "--resource" or "-r") && i + 1 < args.Length)
            {
                return args[i + 1].Trim();
            }
        }

        foreach (var arg in args)
        {
            if (!arg.StartsWith('-') && !string.IsNullOrWhiteSpace(arg))
            {
                return arg.Trim();
            }
        }

        var fromEnv = Environment.GetEnvironmentVariable("AGILENT_34410A_VISA");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv.Trim();
        }

        return DefaultResource;
    }

    private static bool HasHelpFlag(string[] args) =>
        args.Any(a => a is "-h" or "--help" or "/?");

    private static void PrintUsage()
    {
        Console.WriteLine("Agilent/Keysight 34410A GPIB 演示程序");
        Console.WriteLine();
        Console.WriteLine("用法:");
        Console.WriteLine("  Agilent34410A.Demo [GPIB资源字符串]");
        Console.WriteLine("  Agilent34410A.Demo --resource GPIB0::22::INSTR");
        Console.WriteLine();
        Console.WriteLine("也可设置环境变量 AGILENT_34410A_VISA。");
        Console.WriteLine($"默认资源: {DefaultResource}");
    }

    private static void Write(IMessageBasedSession session, string command)
    {
        // WriteLine appends the termination character expected by SCPI instruments.
        session.FormattedIO.WriteLine(command);
    }

    private static string Query(IMessageBasedSession session, string command)
    {
        Write(session, command);
        return session.FormattedIO.ReadLine().Trim();
    }
}
