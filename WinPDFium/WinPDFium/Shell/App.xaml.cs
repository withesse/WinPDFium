using Microsoft.UI.Xaml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        private MainWindow? _window;

        /// <summary>
        /// Initializes the singleton application object.
        /// </summary>
        public App()
        {
            InitializeComponent();
            UnhandledException += (_, e) => WriteUnhandledExceptionLog(e.Exception);
        }

        /// <summary>
        /// Invoked when the application is launched.
        /// </summary>
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            MainWindow window = EnsureMainWindow();

            string[] initialPdfPaths = GetInitialPdfPaths(args.Arguments);
            if (initialPdfPaths.Length > 0)
            {
                _ = OpenInitialDocumentsAsync(window, initialPdfPaths);
            }
        }

        private MainWindow EnsureMainWindow()
        {
            if (_window is null)
            {
                _window = new MainWindow();
                _window.Closed += (_, _) =>
                {
                    PdfiumRuntime.Shutdown();
                    _window = null;
                };
            }

            _window.Activate();
            return _window;
        }

        private static string[] GetInitialPdfPaths(string launchArguments)
        {
            return NormalizePdfArguments(GetLaunchArgumentCandidates(launchArguments));
        }

        internal static string[] NormalizePdfArguments(IEnumerable<string> candidates)
        {
            return candidates
                .Select(NormalizePdfArgument)
                .Where(argument =>
                    !string.IsNullOrWhiteSpace(argument) &&
                    IsOpenablePdfSource(argument))
                .Select(argument => argument!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static IEnumerable<string> GetLaunchArgumentCandidates(string launchArguments)
        {
            foreach (string argument in Environment.GetCommandLineArgs().Skip(1))
            {
                yield return argument;
            }

            foreach (string argument in GetNativeCommandLineArguments().Skip(1))
            {
                yield return argument;
            }

            foreach (string argument in ParseLaunchArguments(Environment.CommandLine).Skip(1))
            {
                yield return argument;
            }

            foreach (string argument in ParseLaunchArguments(launchArguments))
            {
                yield return argument;
            }
        }

        internal static string? NormalizePdfArgument(string argument)
        {
            if (string.IsNullOrWhiteSpace(argument))
            {
                return null;
            }

            string trimmed = argument.Trim().Trim('"');
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) && uri.IsFile)
            {
                trimmed = uri.LocalPath;
            }

            if (!HttpRangePdfSource.IsSupportedSource(trimmed))
            {
                try
                {
                    trimmed = Path.GetFullPath(trimmed);
                }
                catch
                {
                    // Keep the original token; IsOpenablePdfSource will reject invalid local paths.
                }
            }

            return trimmed;
        }

        private static IEnumerable<string> ParseLaunchArguments(string launchArguments)
        {
            if (string.IsNullOrWhiteSpace(launchArguments))
            {
                yield break;
            }

            var current = new System.Text.StringBuilder();
            bool quoted = false;
            foreach (char ch in launchArguments)
            {
                if (ch == '"')
                {
                    quoted = !quoted;
                    continue;
                }

                if (char.IsWhiteSpace(ch) && !quoted)
                {
                    if (current.Length > 0)
                    {
                        yield return current.ToString();
                        current.Clear();
                    }

                    continue;
                }

                current.Append(ch);
            }

            if (current.Length > 0)
            {
                yield return current.ToString();
            }
        }

        private static bool IsOpenablePdfSource(string source)
        {
            if (HttpRangePdfSource.IsSupportedSource(source))
            {
                return Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) &&
                    UriPathLooksLikePdf(uri);
            }

            return string.Equals(Path.GetExtension(source), ".pdf", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(source);
        }

        private static bool UriPathLooksLikePdf(Uri uri)
        {
            string path = Uri.UnescapeDataString(uri.AbsolutePath);
            return path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
        }

        private static IReadOnlyList<string> GetNativeCommandLineArguments()
        {
            IntPtr argv = CommandLineToArgvW(Environment.CommandLine, out int argc);
            if (argv == IntPtr.Zero || argc <= 0)
            {
                return Array.Empty<string>();
            }

            try
            {
                var arguments = new string[argc];
                for (int index = 0; index < argc; index++)
                {
                    IntPtr argumentPointer = Marshal.ReadIntPtr(argv, index * IntPtr.Size);
                    arguments[index] = Marshal.PtrToStringUni(argumentPointer) ?? string.Empty;
                }

                return arguments;
            }
            finally
            {
                _ = LocalFree(argv);
            }
        }

        [DllImport("shell32.dll", SetLastError = true)]
        private static extern IntPtr CommandLineToArgvW(
            [MarshalAs(UnmanagedType.LPWStr)] string lpCmdLine,
            out int pNumArgs);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static async Task OpenInitialDocumentsAsync(MainWindow window, string[] filePaths)
        {
            foreach (string filePath in filePaths)
            {
                await window.OpenDocumentAsync(filePath);
            }
        }

        private static void WriteUnhandledExceptionLog(Exception exception)
        {
            try
            {
                string logDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WinPDFium",
                    "Logs");
                Directory.CreateDirectory(logDirectory);
                string logPath = Path.Combine(logDirectory, "startup-crash.log");
                File.WriteAllText(logPath, exception.ToString());
            }
            catch
            {
                // Last-chance diagnostics must not mask the original XAML exception.
            }
        }
    }
}
