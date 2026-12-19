using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Pampam.Models;

namespace Pampam.Services
{
    public class ProcessManager
    {
        private readonly string _baseDir;
        private readonly Dictionary<string, (TimeSpan totalCpu, DateTime sampleTime)> _lastCpuSamples = new();

        public event Action<string, string, string>? OnLog; // (source, level, message)

        public ProcessManager(string? baseDir = null)
        {
            _baseDir = baseDir ?? AppDomain.CurrentDomain.BaseDirectory;
        }

        private void Log(string source, string level, string message)
        {
            OnLog?.Invoke(source, level, message);
        }

        public string GetNginxDir() => Path.Combine(_baseDir, "nginx");
        public string GetPhpDir() => Path.Combine(_baseDir, "php");
        public string GetMysqlDir() => Path.Combine(_baseDir, "mysql");

        #region Port & Process Utilities

        public async Task<bool> IsPortListeningAsync(int port, int timeoutMs = 250)
        {
            try
            {
                using var client = new TcpClient();
                using var cts = new CancellationTokenSource(timeoutMs);
                var connectTask = client.ConnectAsync("127.0.0.1", port);
                var completedTask = await Task.WhenAny(connectTask, Task.Delay(timeoutMs, cts.Token));

                if (completedTask == connectTask && client.Connected)
                {
                    return true;
                }
            }
            catch
            {
                // Port closed or connect failed
            }
            return false;
        }

        public List<Process> GetProcessesForService(string serviceId)
        {
            var results = new List<Process>();
            try
            {
                var processNames = serviceId switch
                {
                    "nginx" => new[] { "nginx" },
                    "php" => new[] { "php-cgi" },
                    "mysql" => new[] { "mysqld" },
                    _ => Array.Empty<string>()
                };

                foreach (var name in processNames)
                {
                    results.AddRange(Process.GetProcessesByName(name));
                }
            }
            catch
            {
                // Ignore process enumeration errors
            }
            return results;
        }

        #endregion

        #region Nginx Control

        /// <summary>
        /// Memastikan folder yang dibutuhkan Nginx tersedia (logs &amp; temp).
        /// Nginx gagal start bila folder ini tidak ada, dan Git tidak menyimpan folder kosong,
        /// jadi folder dibuat otomatis agar paket tetap jalan setelah di-clone/di-copy.
        /// </summary>
        private static void EnsureNginxDirectories(string nginxDir)
        {
            foreach (var sub in new[] { "logs", "temp" })
            {
                try
                {
                    var path = Path.Combine(nginxDir, sub);
                    if (!Directory.Exists(path))
                    {
                        Directory.CreateDirectory(path);
                    }
                }
                catch
                {
                    // Diabaikan: bila gagal, Nginx akan melaporkan error aslinya saat dijalankan.
                }
            }
        }

        public async Task<bool> StartNginxAsync(ServiceItem item)
        {
            item.Status = ServiceStatus.Starting;
            Log("NGINX", "INFO", $"Starting Nginx on port {item.Port}...");

            var nginxDir = GetNginxDir();
            var nginxExe = Path.Combine(nginxDir, "nginx.exe");

            if (!File.Exists(nginxExe))
            {
                Log("NGINX", "ERROR", $"Executable not found at {nginxExe}");
                item.Status = ServiceStatus.Error;
                return false;
            }

            EnsureNginxDirectories(nginxDir);

            // Check if port is already taken by another process
            if (await IsPortListeningAsync(item.Port))
            {
                var procs = GetProcessesForService("nginx");
                if (procs.Count == 0)
                {
                    Log("NGINX", "ERROR", $"Port {item.Port} is already in use by another application!");
                    item.Status = ServiceStatus.Error;
                    return false;
                }
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = nginxExe,
                    WorkingDirectory = nginxDir,
                    CreateNoWindow = true,
                    UseShellExecute = false
                };

                using var proc = Process.Start(psi);
                await Task.Delay(800);

                var running = GetProcessesForService("nginx");
                if (running.Count > 0)
                {
                    item.Status = ServiceStatus.Running;
                    item.StartTime = DateTime.Now;
                    item.PidList = string.Join(", ", running.Select(p => p.Id));
                    Log("NGINX", "SUCCESS", $"Nginx started successfully (PID: {item.PidList}).");
                    return true;
                }
                else
                {
                    Log("NGINX", "ERROR", "Nginx failed to launch. Check nginx/logs/error.log for details.");
                    item.Status = ServiceStatus.Error;
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log("NGINX", "ERROR", $"Error starting Nginx: {ex.Message}");
                item.Status = ServiceStatus.Error;
                return false;
            }
        }

        public async Task<bool> StopNginxAsync(ServiceItem item)
        {
            item.Status = ServiceStatus.Stopping;
            Log("NGINX", "INFO", "Stopping Nginx service...");

            var nginxDir = GetNginxDir();
            var nginxExe = Path.Combine(nginxDir, "nginx.exe");

            try
            {
                if (File.Exists(nginxExe))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = nginxExe,
                        Arguments = "-s stop",
                        WorkingDirectory = nginxDir,
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };

                    using var proc = Process.Start(psi);
                    if (proc != null)
                    {
                        await proc.WaitForExitAsync();
                    }
                }

                await Task.Delay(1000);

                // Check if any instances remain and terminate them
                var remaining = GetProcessesForService("nginx");
                foreach (var p in remaining)
                {
                    try
                    {
                        p.Kill(true);
                    }
                    catch { }
                }

                item.Status = ServiceStatus.Stopped;
                item.PidList = "-";
                item.CpuPercent = 0;
                item.MemoryMb = 0;
                item.StartTime = null;
                item.UptimeDisplay = "-";
                item.IsPortListening = false;
                Log("NGINX", "SUCCESS", "Nginx service stopped.");
                return true;
            }
            catch (Exception ex)
            {
                Log("NGINX", "ERROR", $"Error stopping Nginx: {ex.Message}");
                item.Status = ServiceStatus.Stopped;
                return false;
            }
        }

        public async Task<bool> ReloadNginxAsync(ServiceItem item)
        {
            Log("NGINX", "INFO", "Reloading Nginx configuration...");
            var nginxDir = GetNginxDir();
            var nginxExe = Path.Combine(nginxDir, "nginx.exe");

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = nginxExe,
                    Arguments = "-s reload",
                    WorkingDirectory = nginxDir,
                    CreateNoWindow = true,
                    UseShellExecute = false
                };

                using var proc = Process.Start(psi);
                if (proc != null) await proc.WaitForExitAsync();
                Log("NGINX", "SUCCESS", "Nginx configuration reloaded.");
                return true;
            }
            catch (Exception ex)
            {
                Log("NGINX", "ERROR", $"Failed to reload Nginx: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region PHP FastCGI Control

        private Process? _phpProcess;

        public async Task<bool> StartPhpAsync(ServiceItem item)
        {
            item.Status = ServiceStatus.Starting;
            Log("PHP", "INFO", $"Starting PHP FastCGI on port {item.Port}...");

            var phpDir = GetPhpDir();
            var phpCgiExe = Path.Combine(phpDir, "php-cgi.exe");

            if (!File.Exists(phpCgiExe))
            {
                Log("PHP", "ERROR", $"Executable not found at {phpCgiExe}");
                item.Status = ServiceStatus.Error;
                return false;
            }

            if (await IsPortListeningAsync(item.Port))
            {
                var procs = GetProcessesForService("php");
                if (procs.Count == 0)
                {
                    Log("PHP", "ERROR", $"Port {item.Port} is already in use by another application!");
                    item.Status = ServiceStatus.Error;
                    return false;
                }
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = phpCgiExe,
                    Arguments = $"-b 127.0.0.1:{item.Port}",
                    WorkingDirectory = phpDir,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };

                // Windows PHP-CGI fix: prevent self-termination after 500 requests
                psi.EnvironmentVariables["PHP_FCGI_MAX_REQUESTS"] = "0";

                _phpProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };

                _phpProcess.ErrorDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                        Log("PHP", "WARN", e.Data);
                };

                _phpProcess.Exited += (s, e) =>
                {
                    if (item.Status == ServiceStatus.Running)
                    {
                        Log("PHP", "WARN", "PHP FastCGI process exited unexpectedly.");
                        item.Status = ServiceStatus.Stopped;
                        item.PidList = "-";
                        item.StartTime = null;
                    }
                };

                _phpProcess.Start();
                _phpProcess.BeginErrorReadLine();

                await Task.Delay(600);

                if (!_phpProcess.HasExited)
                {
                    item.Status = ServiceStatus.Running;
                    item.StartTime = DateTime.Now;
                    item.PidList = _phpProcess.Id.ToString();
                    Log("PHP", "SUCCESS", $"PHP FastCGI running (PID: {item.PidList}, Port: {item.Port}).");
                    return true;
                }
                else
                {
                    Log("PHP", "ERROR", "PHP FastCGI failed to start.");
                    item.Status = ServiceStatus.Error;
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log("PHP", "ERROR", $"Error starting PHP: {ex.Message}");
                item.Status = ServiceStatus.Error;
                return false;
            }
        }

        public async Task<bool> StopPhpAsync(ServiceItem item)
        {
            item.Status = ServiceStatus.Stopping;
            Log("PHP", "INFO", "Stopping PHP FastCGI service...");

            try
            {
                if (_phpProcess != null && !_phpProcess.HasExited)
                {
                    _phpProcess.Kill(true);
                    await _phpProcess.WaitForExitAsync();
                    _phpProcess.Dispose();
                    _phpProcess = null;
                }

                var remaining = GetProcessesForService("php");
                foreach (var p in remaining)
                {
                    try { p.Kill(true); } catch { }
                }

                item.Status = ServiceStatus.Stopped;
                item.PidList = "-";
                item.CpuPercent = 0;
                item.MemoryMb = 0;
                item.StartTime = null;
                item.UptimeDisplay = "-";
                item.IsPortListening = false;
                Log("PHP", "SUCCESS", "PHP FastCGI service stopped.");
                return true;
            }
            catch (Exception ex)
            {
                Log("PHP", "ERROR", $"Error stopping PHP: {ex.Message}");
                item.Status = ServiceStatus.Stopped;
                return false;
            }
        }

        #endregion

        #region MySQL Control

        private Process? _mysqlProcess;

        public async Task<bool> StartMysqlAsync(ServiceItem item)
        {
            item.Status = ServiceStatus.Starting;
            Log("MYSQL", "INFO", $"Starting MySQL Database on port {item.Port}...");

            var mysqlDir = GetMysqlDir();
            var mysqldExe = Path.Combine(mysqlDir, "bin", "mysqld.exe");
            var myIni = Path.Combine(mysqlDir, "my.ini");
            var dataDir = Path.Combine(mysqlDir, "data");

            if (!File.Exists(mysqldExe))
            {
                Log("MYSQL", "ERROR", $"Executable not found at {mysqldExe}");
                item.Status = ServiceStatus.Error;
                return false;
            }

            // Auto-initialize if data directory does not exist
            if (!Directory.Exists(dataDir) || Directory.GetFileSystemEntries(dataDir).Length == 0)
            {
                Log("MYSQL", "INFO", "Initializing MySQL data directory for first time use (insecure root mode)...");
                var initPsi = new ProcessStartInfo
                {
                    FileName = mysqldExe,
                    Arguments = $"--initialize-insecure --basedir=\"{mysqlDir}\" --datadir=\"{dataDir}\" --console",
                    WorkingDirectory = mysqlDir,
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using var initProc = Process.Start(initPsi);
                if (initProc != null)
                {
                    await initProc.WaitForExitAsync();
                    Log("MYSQL", "SUCCESS", "MySQL data directory initialized.");
                }
            }

            if (await IsPortListeningAsync(item.Port))
            {
                var procs = GetProcessesForService("mysql");
                if (procs.Count == 0)
                {
                    Log("MYSQL", "ERROR", $"Port {item.Port} is already in use by another application!");
                    item.Status = ServiceStatus.Error;
                    return false;
                }
            }

            try
            {
                var args = File.Exists(myIni)
                    ? $"--defaults-file=\"{myIni}\" --console"
                    : $"--basedir=\"{mysqlDir}\" --datadir=\"{dataDir}\" --port={item.Port} --console";

                var psi = new ProcessStartInfo
                {
                    FileName = mysqldExe,
                    Arguments = args,
                    WorkingDirectory = mysqlDir,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                _mysqlProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };

                _mysqlProcess.OutputDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data) && (e.Data.Contains("[ERROR]") || e.Data.Contains("[Warning]")))
                    {
                        Log("MYSQL", e.Data.Contains("[ERROR]") ? "ERROR" : "WARN", e.Data);
                    }
                };

                _mysqlProcess.ErrorDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data) && (e.Data.Contains("[ERROR]") || e.Data.Contains("[Warning]")))
                    {
                        Log("MYSQL", e.Data.Contains("[ERROR]") ? "ERROR" : "WARN", e.Data);
                    }
                };

                _mysqlProcess.Exited += (s, e) =>
                {
                    if (item.Status == ServiceStatus.Running)
                    {
                        Log("MYSQL", "WARN", "MySQL Database engine exited.");
                        item.Status = ServiceStatus.Stopped;
                        item.PidList = "-";
                        item.StartTime = null;
                    }
                };

                _mysqlProcess.Start();
                _mysqlProcess.BeginOutputReadLine();
                _mysqlProcess.BeginErrorReadLine();

                await Task.Delay(1500);

                if (!_mysqlProcess.HasExited)
                {
                    item.Status = ServiceStatus.Running;
                    item.StartTime = DateTime.Now;
                    item.PidList = _mysqlProcess.Id.ToString();
                    Log("MYSQL", "SUCCESS", $"MySQL Database online (PID: {item.PidList}, Port: {item.Port}).");
                    return true;
                }
                else
                {
                    Log("MYSQL", "ERROR", "MySQL Database engine failed to start.");
                    item.Status = ServiceStatus.Error;
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log("MYSQL", "ERROR", $"Error starting MySQL: {ex.Message}");
                item.Status = ServiceStatus.Error;
                return false;
            }
        }

        public async Task<bool> StopMysqlAsync(ServiceItem item)
        {
            item.Status = ServiceStatus.Stopping;
            Log("MYSQL", "INFO", "Shutting down MySQL Database engine...");

            var mysqlDir = GetMysqlDir();
            var adminExe = Path.Combine(mysqlDir, "bin", "mysqladmin.exe");

            try
            {
                if (File.Exists(adminExe))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = adminExe,
                        Arguments = $"-u root --port={item.Port} shutdown",
                        WorkingDirectory = mysqlDir,
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };

                    using var proc = Process.Start(psi);
                    if (proc != null)
                    {
                        await proc.WaitForExitAsync();
                    }
                }

                await Task.Delay(1000);

                if (_mysqlProcess != null && !_mysqlProcess.HasExited)
                {
                    try { _mysqlProcess.Kill(true); } catch { }
                    _mysqlProcess.Dispose();
                    _mysqlProcess = null;
                }

                var remaining = GetProcessesForService("mysql");
                foreach (var p in remaining)
                {
                    try { p.Kill(true); } catch { }
                }

                item.Status = ServiceStatus.Stopped;
                item.PidList = "-";
                item.CpuPercent = 0;
                item.MemoryMb = 0;
                item.StartTime = null;
                item.UptimeDisplay = "-";
                item.IsPortListening = false;
                Log("MYSQL", "SUCCESS", "MySQL Database stopped cleanly.");
                return true;
            }
            catch (Exception ex)
            {
                Log("MYSQL", "ERROR", $"Error stopping MySQL: {ex.Message}");
                item.Status = ServiceStatus.Stopped;
                return false;
            }
        }

        #endregion

        #region Resource & Monitoring Tick

        public async Task UpdateServiceMetricsAsync(ServiceItem item)
        {
            var processes = GetProcessesForService(item.Id);

            if (processes.Count == 0)
            {
                if (item.Status == ServiceStatus.Running)
                {
                    item.Status = ServiceStatus.Stopped;
                    item.PidList = "-";
                    item.StartTime = null;
                    item.CpuPercent = 0;
                    item.MemoryMb = 0;
                    item.UptimeDisplay = "-";
                    item.IsPortListening = false;
                }
                return;
            }

            // Update PIDs
            item.PidList = string.Join(", ", processes.Select(p => p.Id));

            if (item.Status != ServiceStatus.Running && item.Status != ServiceStatus.Starting)
            {
                item.Status = ServiceStatus.Running;
                item.StartTime ??= processes.First().StartTime;
            }

            // Memory usage (MB)
            long totalBytes = 0;
            TimeSpan currentTotalCpu = TimeSpan.Zero;

            foreach (var p in processes)
            {
                try
                {
                    p.Refresh();
                    if (!p.HasExited)
                    {
                        totalBytes += p.WorkingSet64;
                        currentTotalCpu += p.TotalProcessorTime;
                    }
                }
                catch { }
            }

            item.MemoryMb = totalBytes / (1024.0 * 1024.0);

            // CPU %
            var now = DateTime.UtcNow;
            if (_lastCpuSamples.TryGetValue(item.Id, out var lastSample))
            {
                var timeDeltaMs = (now - lastSample.sampleTime).TotalMilliseconds;
                var cpuDeltaMs = (currentTotalCpu - lastSample.totalCpu).TotalMilliseconds;

                if (timeDeltaMs > 100)
                {
                    var cpuPercent = (cpuDeltaMs / (timeDeltaMs * Environment.ProcessorCount)) * 100.0;
                    item.CpuPercent = Math.Clamp(cpuPercent, 0.0, 100.0);
                }
            }
            _lastCpuSamples[item.Id] = (currentTotalCpu, now);

            // Uptime
            if (item.StartTime.HasValue)
            {
                var uptime = DateTime.Now - item.StartTime.Value;
                item.UptimeDisplay = uptime.TotalHours >= 1
                    ? $"{(int)uptime.TotalHours:D2}:{uptime.Minutes:D2}:{uptime.Seconds:D2}"
                    : $"{uptime.Minutes:D2}:{uptime.Seconds:D2}";
            }

            // Port Check
            item.IsPortListening = await IsPortListeningAsync(item.Port);
        }

        #endregion
    }
}
