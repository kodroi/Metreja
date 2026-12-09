using System.CommandLine;
using System.Runtime.InteropServices;

namespace Metreja.Tool.Commands;

public static class FlushCommand
{
    public static Command Create()
    {
        var pidOption = new Option<int>("--pid", "-p")
        {
            Description = "PID of the profiled process to flush",
            Required = true
        };

        var command = new Command("flush", "Trigger manual stats flush on a running profiled process");
        command.Options.Add(pidOption);

        command.SetAction((parseResult, _) =>
        {
            var pid = parseResult.GetValue(pidOption);

            if (pid <= 0)
            {
                Console.Error.WriteLine($"Error: --pid must be a positive integer, got {pid}.");
                return Task.FromResult(1);
            }

            if (OperatingSystem.IsWindows())
                return Task.FromResult(FlushWindows(pid));
            if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
                return Task.FromResult(FlushPosix(pid));

            Console.Error.WriteLine("Error: flush command is only supported on Windows, macOS and Linux.");
            return Task.FromResult(1);
        });

        return command;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static int FlushWindows(int pid)
    {
        var eventName = $"MetrejaFlush_{pid}";

        try
        {
            using var handle = EventWaitHandle.OpenExisting(eventName);
            handle.Set();
            Console.WriteLine($"Flush signaled for PID {pid}");
            return 0;
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            Console.Error.WriteLine(
                $"Error: No profiled process found with PID {pid}. " +
                "Ensure the process is running with stats events enabled (method_stats or exception_stats).");
            return 1;
        }
        catch (UnauthorizedAccessException)
        {
            Console.Error.WriteLine(
                $"Error: Access denied to flush event for PID {pid}. " +
                "Try running with elevated privileges.");
            return 1;
        }
    }

    private static int FlushPosix(int pid)
    {
        var semName = $"/MetrejaFlush_{pid}";

        var sem = SemOpen(semName, 0, 0, 0);
        if (sem == SEM_FAILED || sem == IntPtr.Zero)
        {
            Console.Error.WriteLine(
                $"Error: No profiled process found with PID {pid}. " +
                "Ensure the process is running with stats events enabled (method_stats or exception_stats).");
            return 1;
        }

        if (SemPost(sem) != 0)
        {
            var errno = Marshal.GetLastPInvokeError();
            _ = SemClose(sem);
            Console.Error.WriteLine($"Error: Failed to signal flush for PID {pid} (errno {errno}).");
            return 1;
        }

        if (SemClose(sem) != 0)
        {
            var errno = Marshal.GetLastPInvokeError();
            Console.Error.WriteLine($"Warning: sem_close failed for PID {pid} (errno {errno}).");
        }

        Console.WriteLine($"Flush signaled for PID {pid}");
        return 0;
    }

    // macOS returns (sem_t*)-1 on failure, glibc returns NULL
    private static readonly IntPtr SEM_FAILED = new(-1);

    private static IntPtr SemOpen(string name, int oflag, uint mode, uint value) =>
        OperatingSystem.IsMacOS() ? MacSemOpen(name, oflag, mode, value) : LibcSemOpen(name, oflag, mode, value);

    private static int SemPost(IntPtr sem) => OperatingSystem.IsMacOS() ? MacSemPost(sem) : LibcSemPost(sem);

    private static int SemClose(IntPtr sem) => OperatingSystem.IsMacOS() ? MacSemClose(sem) : LibcSemClose(sem);

    [DllImport("libSystem.B.dylib", EntryPoint = "sem_open", SetLastError = true,
        CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern IntPtr MacSemOpen(string name, int oflag, uint mode, uint value);

    [DllImport("libSystem.B.dylib", EntryPoint = "sem_post", SetLastError = true)]
    private static extern int MacSemPost(IntPtr sem);

    [DllImport("libSystem.B.dylib", EntryPoint = "sem_close", SetLastError = true)]
    private static extern int MacSemClose(IntPtr sem);

    [DllImport("libc", EntryPoint = "sem_open", SetLastError = true,
        CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern IntPtr LibcSemOpen(string name, int oflag, uint mode, uint value);

    [DllImport("libc", EntryPoint = "sem_post", SetLastError = true)]
    private static extern int LibcSemPost(IntPtr sem);

    [DllImport("libc", EntryPoint = "sem_close", SetLastError = true)]
    private static extern int LibcSemClose(IntPtr sem);
}
