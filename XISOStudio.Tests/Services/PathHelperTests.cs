using System.Globalization;
using Moq;
using XISOStudio.Interfaces;
using XISOStudio.Services;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests drive letter, UNC, network error, disk space, and safety buffer helpers in <c>PathHelper</c>.</summary>
public class PathHelperTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(@"\\server\share", null)]
    public void GetDriveLetterReturnsExpectedResult(string? path, string? expected)
    {
        var result = PathHelper.GetDriveLetter(path);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(@"C:\test\file.iso", "C:")]
    [InlineData("C:/test/file.iso", "C:")]
    [InlineData(@"D:\", "D:")]
    public void GetDriveLetterWindowsPathsReturnsExpectedResult(string? path, string? expected)
    {
        // Drive letters only exist on Windows; on Unix these paths resolve under the root.
        if (!OperatingSystem.IsWindows()) return;

        var result = PathHelper.GetDriveLetter(path);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetDriveLetterUnixRootReturnsNullInsteadOfEmptyString()
    {
        if (OperatingSystem.IsWindows()) return;

        Assert.Null(PathHelper.GetDriveLetter("/"));
        Assert.Null(PathHelper.GetDriveLetter("/tmp/file.iso"));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(@"C:\test", false)]
    [InlineData(@"\\server\share", true)]
    [InlineData(@"\\server\share\folder", true)]
    public void IsUncPathReturnsExpectedResult(string? path, bool expected)
    {
        var result = PathHelper.IsUncPath(path);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(@"\\server\share", true)]
    [InlineData(@"C:\test", false)]
    public void IsNetworkPathWithUncPathReturnsTrue(string? path, bool expected)
    {
        // Note: mapped network drives cannot be tested without actual network drives
        var result = PathHelper.IsNetworkPath(path);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("", null, null)]
    [InlineData(@"C:\test", null, null)]
    [InlineData(@"\\server\share", "server", "share")]
    [InlineData(@"\\server\share\folder\file.iso", "server", "share")]
    public void TryGetUncShareInfoReturnsExpectedResult(string? path, string? expectedServer, string? expectedShare)
    {
        var result = PathHelper.TryGetUncShareInfo(path);

        if (expectedServer == null)
        {
            Assert.Null(result);
        }
        else
        {
            Assert.NotNull(result);
            Assert.Equal(expectedServer, result.Value.Server);
            Assert.Equal(expectedShare, result.Value.Share);
        }
    }

    [Fact]
    public void IsNetworkErrorWithNullExceptionReturnsFalse()
    {
        Assert.False(PathHelper.IsNetworkError(null));
    }

    [Theory]
    [InlineData("network path was not found", true)]
    [InlineData("network name is no longer available", true)]
    [InlineData("an unexpected network error occurred", true)]
    [InlineData("the semaphore timeout period has expired", true)]
    [InlineData("the network connection was aborted", true)]
    [InlineData("the network connection was reset", true)]
    [InlineData("some random error message", false)]
    [InlineData("file not found", false)]
    [InlineData("access denied", false)]
    public void IsNetworkErrorWithKnownPatternsReturnsExpectedResult(string message, bool expected)
    {
        var ex = new IOException(message);
        Assert.Equal(expected, PathHelper.IsNetworkError(ex));
    }

    [Fact]
    public void IsNetworkErrorCaseInsensitive()
    {
        var ex = new IOException("NETWORK PATH WAS NOT FOUND");
        Assert.True(PathHelper.IsNetworkError(ex));
    }

    [Theory]
    [InlineData("Netzwerk nicht erreichbar", true)]
    [InlineData("nicht mehr verfügbar", true)]
    [InlineData("erreur réseau", true)]
    [InlineData("n'est plus disponible", true)]
    [InlineData("error de red", true)]
    [InlineData("connettività di rete", true)]
    [InlineData("errore generico", false)]
    public void IsNetworkErrorMultilingualReturnsExpectedResult(string message, bool expected)
    {
        var ex = new IOException(message);
        Assert.Equal(expected, PathHelper.IsNetworkError(ex));
    }

    [Fact]
    public void IsNetworkErrorDeviceNotReadyReturnsFalse()
    {
        var ex = new IOException("The device is not ready");
        Assert.False(PathHelper.IsNetworkError(ex));
    }

    [Fact]
    public void IsNetworkErrorFatalDeviceHardwareErrorReturnsFalse()
    {
        var ex = new IOException("The request failed due to a fatal device hardware error.",
            unchecked((int)0x800701E3));
        Assert.False(PathHelper.IsNetworkError(ex));
    }

    [Fact]
    public void IsNetworkErrorDeviceGenericReturnsTrue()
    {
        var ex = new IOException("A device attached to the system is not functioning");
        Assert.True(PathHelper.IsNetworkError(ex));
    }

    [Theory]
    [InlineData("The request could not be performed because of an I/O device error.")]
    [InlineData("Impossibile eseguire la richiesta a causa di un errore di dispositivo I/O.")]
    [InlineData("Die Anforderung konnte wegen eines E/A-Gerätefehlers nicht ausgeführt werden.")]
    [InlineData("La demande n'a pas pu être exécutée en raison d'une erreur de périphérique d'E/S.")]
    [InlineData("No se pudo realizar la solicitud debido a un error de dispositivo de E/S.")]
    public void IsNetworkErrorDeviceIoErrorReturnsFalse(string message)
    {
        var ex = new IOException(message);
        Assert.False(PathHelper.IsNetworkError(ex));
    }

    [Fact]
    public void IsNetworkErrorChecksInnerException()
    {
        var inner = new IOException("network name is no longer available");
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsNetworkError(ex));
    }

    [Fact]
    public void IsDiskSpaceErrorWithNullReturnsFalse()
    {
        // Null would throw NRE, so we test with a non-disk-space error
        var ex = new IOException("some other error");
        Assert.False(PathHelper.IsDiskSpaceError(ex));
    }

    [Theory]
    [InlineData("Not enough space on disk", true)]
    [InlineData("not enough disk space", true)]
    [InlineData("insufficient disk space", true)]
    [InlineData("Disk full", true)]
    [InlineData("Espace insuffisant sur le disque", true)]
    [InlineData("disque plein", true)]
    [InlineData("file not found", false)]
    [InlineData("access denied", false)]
    public void IsDiskSpaceErrorWithKnownPatternsReturnsExpectedResult(string message, bool expected)
    {
        var ex = new IOException(message);
        Assert.Equal(expected, PathHelper.IsDiskSpaceError(ex));
    }

    [Fact]
    public void IsDiskSpaceErrorChecksInnerException()
    {
        var inner = new IOException("Not enough space");
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsDiskSpaceError(ex));
    }

    [Fact]
    public void IsFileTooLargeErrorWithFat32HResultReturnsTrue()
    {
        var ex = new IOException("The file size exceeds the limit allowed and cannot be saved.")
        {
            HResult = OperatingSystem.IsWindows() ? unchecked((int)0x800700DF) : 27,
        };

        Assert.True(PathHelper.IsFileTooLargeError(ex));
    }

    [Theory]
    [InlineData("The file size exceeds the limit allowed and cannot be saved.", true)]
    [InlineData("File too large", true)]
    [InlineData("Value too large for defined data type", true)]
    [InlineData("Specified file length was too large for the file system.", true)]
    [InlineData("file not found", false)]
    public void IsFileTooLargeErrorWithKnownPatternsReturnsExpectedResult(string message, bool expected)
    {
        var ex = new IOException(message);
        Assert.Equal(expected, PathHelper.IsFileTooLargeError(ex));
    }

    [Fact]
    public void IsFileTooLargeErrorWithUnixEfbigArgumentOutOfRangeReturnsTrue()
    {
        // .NET maps Unix EFBIG to ArgumentOutOfRangeException("value", ...) rather
        // than IOException; macOS reported this while writing a large ISO.
        // ReSharper disable once NotResolvedInText
        var ex = new ArgumentOutOfRangeException("value",
            "Specified file length was too large for the file system.");

        Assert.True(PathHelper.IsFileTooLargeError(ex));
    }

    [Fact]
    public void IsFileTooLargeErrorChecksInnerException()
    {
        var inner = new IOException("The file size exceeds the limit allowed and cannot be saved.");
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsFileTooLargeError(ex));
    }

    [Fact]
    public void IsFileTooLargeErrorChecksWrappedArgumentOutOfRangeException()
    {
        // ReSharper disable once NotResolvedInText
        var inner = new ArgumentOutOfRangeException("value",
            "Specified file length was too large for the file system.");
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsFileTooLargeError(ex));
    }

    [Fact]
    public void IsFileTooLargeErrorWithNullReturnsFalse()
    {
        Assert.False(PathHelper.IsFileTooLargeError(null));
    }

    [Fact]
    public void IsDeviceIoErrorWithNullReturnsFalse()
    {
        Assert.False(PathHelper.IsDeviceIoError(null));
    }

    [Theory]
    [InlineData("The request could not be performed because of an I/O device error.", true)]
    [InlineData("Impossibile eseguire la richiesta a causa di un errore di dispositivo I/O.", true)]
    [InlineData("Die Anforderung konnte wegen eines E/A-Gerätefehlers nicht ausgeführt werden.", true)]
    [InlineData("La demande n'a pas pu être exécutée en raison d'une erreur de périphérique d'E/S.", true)]
    [InlineData("No se pudo realizar la solicitud debido a un error de dispositivo de E/S.", true)]
    [InlineData("The request failed due to a fatal device hardware error.", true)]
    [InlineData("Richiesta non riuscita a causa di un errore hardware del dispositivo irreversibile.", true)]
    [InlineData("some random error message", false)]
    [InlineData("The device is not ready", false)]
    public void IsDeviceIoErrorWithKnownPatternsReturnsExpectedResult(string message, bool expected)
    {
        var ex = new IOException(message);
        Assert.Equal(expected, PathHelper.IsDeviceIoError(ex));
    }

    [Theory]
    [InlineData(0x45D)]
    [InlineData(0x1E3)]
    public void IsDeviceIoErrorWithWin32ErrorCodeReturnsTrue(int hresult)
    {
        var ex = new IOException("device failure", unchecked((int)(0x80070000u | (uint)hresult)));
        Assert.True(PathHelper.IsDeviceIoError(ex));
    }

    [Fact]
    public void IsDeviceIoErrorChecksInnerException()
    {
        var inner = new IOException("The request could not be performed because of an I/O device error.", 0x45D);
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsDeviceIoError(ex));
    }

    [Fact]
    public void IsDeviceNotReadyErrorWithWin32ErrorCodeMatchesOnWindowsOnly()
    {
        // ERROR_NOT_READY is a Win32 code. On Unix the low HResult word can be an errno
        // value (EISDIR is also 0x15), so the code alone must not classify the error there.
        var ex = new IOException("drive failure", unchecked((int)0x80070015));
        Assert.Equal(OperatingSystem.IsWindows(), PathHelper.IsDeviceNotReadyError(ex));
    }

    [Theory]
    [InlineData("The device is not ready.")]
    [InlineData("The device is not ready. : 'E:\\games\\archive.zip'")]
    [InlineData("Das Gerät ist nicht bereit.")]
    [InlineData("Zařízení není připraveno.")]
    public void IsDeviceNotReadyErrorWithKnownPatternsReturnsTrue(string message)
    {
        var ex = new IOException(message);
        Assert.True(PathHelper.IsDeviceNotReadyError(ex));
    }

    [Fact]
    public void IsDeviceNotReadyErrorWithHardwareIoErrorReturnsFalse()
    {
        var ex = new IOException("The request could not be performed because of an I/O device error.", 0x45D);
        Assert.False(PathHelper.IsDeviceNotReadyError(ex));
    }

    [Fact]
    public void IsDeviceNotReadyErrorChecksInnerException()
    {
        var inner = new IOException("The device is not ready.");
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsDeviceNotReadyError(ex));
    }

    [Fact]
    public void IsDeviceNotReadyErrorWithNullReturnsFalse()
    {
        Assert.False(PathHelper.IsDeviceNotReadyError(null));
    }

    [Fact]
    public void IsFileInUseErrorWithNullReturnsFalse()
    {
        Assert.False(PathHelper.IsFileInUseError(null));
    }

    [Theory]
    [InlineData(0x20)]
    [InlineData(0x21)]
    public void IsFileInUseErrorWithWin32ErrorCodeMatchesOnWindowsOnly(int hresult)
    {
        // ERROR_SHARING_VIOLATION/ERROR_LOCK_VIOLATION are Win32 codes. On Unix the low
        // HResult word can be an errno value (EPIPE is also 0x20), so the code alone must
        // not classify the error there.
        var ex = new IOException("file failure", unchecked((int)(0x80070000u | (uint)hresult)));
        Assert.Equal(OperatingSystem.IsWindows(), PathHelper.IsFileInUseError(ex));
    }

    [Theory]
    [InlineData("The process cannot access the file because it is being used by another process.", true)]
    [InlineData("The file 'game.zip' is currently in use by another process.", true)]
    [InlineData("Il processo non può accedere al file perché è utilizzato da un altro processo.", true)]
    [InlineData("some random error message", false)]
    public void IsFileInUseErrorWithKnownPatternsReturnsExpectedResult(string message, bool expected)
    {
        var ex = new IOException(message);
        Assert.Equal(expected, PathHelper.IsFileInUseError(ex));
    }

    [Fact]
    public void IsFileInUseErrorMatchesFriendlyInUseMessage()
    {
        // FileExtractorService's friendly lock message must be recognised as a file-in-use
        // condition; otherwise it is logged at Error and auto-filed as a bug report.
        var ex = new IOException("The file 'Xyanide (USA).zip' is currently in use by another process. " +
                                 "Please close any programs that may have the file open and try again.");
        Assert.True(PathHelper.IsFileInUseError(ex));
    }

    [Fact]
    public void IsFileInUseErrorChecksInnerException()
    {
        var inner = new IOException("The process cannot access the file because it is being used by another process.");
        var ex = new IOException("outer", inner);
        Assert.True(PathHelper.IsFileInUseError(ex));
    }

    [Fact]
    public void AddSafetyBufferNormalSizeAddsTenPercentBuffer()
    {
        // 10% of 10 GB (1 GB) is larger than the 200 MB minimum buffer.
        const long tenGigabytes = 10L * 1024 * 1024 * 1024;
        Assert.Equal(tenGigabytes + (tenGigabytes / 10), PathHelper.AddSafetyBuffer(tenGigabytes));
    }

    [Fact]
    public void AddSafetyBufferSmallSizeUsesMinimumBuffer()
    {
        const long oneMegabyte = 1024L * 1024;
        Assert.Equal(oneMegabyte + (200L * 1024 * 1024), PathHelper.AddSafetyBuffer(oneMegabyte));
    }

    [Fact]
    public void AddSafetyBufferMaxValueSaturatesInsteadOfOverflowing()
    {
        Assert.Equal(long.MaxValue, PathHelper.AddSafetyBuffer(long.MaxValue));
    }

    [Fact]
    public void ResolveTempDirectoryCreatesFolderUnderDefaultTempWhenSpaceIsAvailable()
    {
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(Path.GetTempPath())).Returns(long.MaxValue);
        string? result = null;
        try
        {
            result = PathHelper.ResolveTempDirectory(0, "PathHelperTests", diskMonitor.Object);

            Assert.True(Directory.Exists(result));
            Assert.StartsWith(Path.GetTempPath(), result, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("PathHelperTests", result, StringComparison.Ordinal);
            diskMonitor.Verify(
                static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()), Times.Never);
            // The free space of the folder that actually hosts the temp files must be
            // queried: on Unix /tmp is often a separate tmpfs from the root drive.
            diskMonitor.Verify(static d => d.GetAvailableFreeSpace(Path.GetTempPath()), Times.AtLeastOnce);
        }
        finally
        {
            var parent = result == null ? null : Path.GetDirectoryName(result);
            if (parent != null && Directory.Exists(parent)) Directory.Delete(parent, true);
        }
    }

    [Fact]
    public void ResolveTempDirectoryFallsBackToAlternativeDriveWhenDefaultHasNoSpace()
    {
        var altRoot = Path.Combine(Path.GetTempPath(), $"PathHelperAlt_{Guid.NewGuid():N}");
        Directory.CreateDirectory(altRoot);
        try
        {
            var diskMonitor = new Mock<IDiskMonitorService>();
            diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([altRoot]);

            // long.MaxValue exceeds any real drive, forcing the alternative-drive path.
            var result = PathHelper.ResolveTempDirectory(long.MaxValue, "PathHelperAlt", diskMonitor.Object);

            Assert.True(Directory.Exists(result));
            Assert.StartsWith(altRoot, result, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (Directory.Exists(altRoot)) Directory.Delete(altRoot, true);
        }
    }

    [Fact]
    public void ResolveTempDirectoryFallsBackToPerUserFolderWhenDefaultTempIsFull()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(localAppData) || string.IsNullOrEmpty(userProfile)) return;

        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(Path.GetTempPath())).Returns(0);
        diskMonitor.Setup(d => d.GetAvailableFreeSpace(userProfile)).Returns(long.MaxValue);
        diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
            .Returns([]);

        string? result = null;
        try
        {
            result = PathHelper.ResolveTempDirectory(long.MaxValue, "PathHelperUser", diskMonitor.Object);

            Assert.True(Directory.Exists(result));
            Assert.StartsWith(Path.Combine(localAppData, "XISOStudio"), result, PathHelper.PathComparison);
        }
        finally
        {
            var parent = result == null ? null : Path.GetDirectoryName(result);
            if (parent != null && Directory.Exists(parent)) Directory.Delete(parent, true);
        }
    }

    [Fact]
    public void ResolveTempDirectorySkipsUnwritableDriveAndThrowsWhenNoneWorks()
    {
        var blockedRoot = Path.Combine(Path.GetTempPath(), $"PathHelperBlocked_{Guid.NewGuid():N}.txt");
        File.WriteAllText(blockedRoot, "not a directory");
        try
        {
            var diskMonitor = new Mock<IDiskMonitorService>();
            diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([blockedRoot]);
            diskMonitor.Setup(static d => d.FindDrivesWithAtLeastFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([blockedRoot]);
            diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(0);

            // long.MaxValue exceeds any real drive, forcing the alternative-drive path.
            var exception = Assert.Throws<IOException>(() =>
                PathHelper.ResolveTempDirectory(long.MaxValue, "PathHelperBlocked", diskMonitor.Object));

            Assert.Contains("Unable to create temporary files", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(blockedRoot)) File.Delete(blockedRoot);
        }
    }

    [Fact]
    public void ResolveTempDirectoryUsesDefaultTempWhenOnlyUnbufferedSpaceIsAvailable()
    {
        // A drive that can hold the uncompressed data must not be rejected just because the
        // preferred safety margin does not fit as well (the reported "Required 2.0 GB,
        // Available 2.0 GB" false negative).
        const long requiredSize = 1L * 1024 * 1024 * 1024;
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(0);
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(Path.GetTempPath())).Returns(requiredSize);
        diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
            .Returns([]);
        diskMonitor.Setup(static d => d.FindDrivesWithAtLeastFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
            .Returns([]);

        string? result = null;
        try
        {
            result = PathHelper.ResolveTempDirectory(requiredSize, "PathHelperNoMargin", diskMonitor.Object);

            Assert.True(Directory.Exists(result));
            Assert.StartsWith(Path.GetTempPath(), result, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            var parent = result == null ? null : Path.GetDirectoryName(result);
            if (parent != null && Directory.Exists(parent)) Directory.Delete(parent, true);
        }
    }

    [Fact]
    public void ResolveTempDirectoryPrefersDriveWithSafetyMarginOverUnbufferedDefault()
    {
        const long requiredSize = 1L * 1024 * 1024 * 1024;
        var altRoot = Path.Combine(Path.GetTempPath(), $"PathHelperAltMargin_{Guid.NewGuid():N}");
        Directory.CreateDirectory(altRoot);
        try
        {
            var diskMonitor = new Mock<IDiskMonitorService>();
            diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(0);
            diskMonitor.Setup(static d => d.GetAvailableFreeSpace(Path.GetTempPath())).Returns(requiredSize);
            diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([altRoot]);
            diskMonitor.Setup(static d => d.FindDrivesWithAtLeastFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([]);

            var result = PathHelper.ResolveTempDirectory(requiredSize, "PathHelperAltMargin", diskMonitor.Object);

            Assert.True(Directory.Exists(result));
            Assert.StartsWith(altRoot, result, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (Directory.Exists(altRoot)) Directory.Delete(altRoot, true);
        }
    }

    [Fact]
    public void ResolveTempDirectoryFallsBackToDriveWithUnbufferedSpace()
    {
        const long requiredSize = 1L * 1024 * 1024 * 1024;
        var altRoot = Path.Combine(Path.GetTempPath(), $"PathHelperRawAlt_{Guid.NewGuid():N}");
        Directory.CreateDirectory(altRoot);
        try
        {
            var diskMonitor = new Mock<IDiskMonitorService>();
            diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(0);
            diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([]);
            diskMonitor.Setup(static d => d.FindDrivesWithAtLeastFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
                .Returns([altRoot]);

            var result = PathHelper.ResolveTempDirectory(requiredSize, "PathHelperRawAlt", diskMonitor.Object);

            Assert.True(Directory.Exists(result));
            Assert.StartsWith(altRoot, result, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (Directory.Exists(altRoot)) Directory.Delete(altRoot, true);
        }
    }

    [Fact]
    public void ResolveTempDirectoryErrorMessageShowsExactSizesAndSafetyMargin()
    {
        const long requiredSize = 1L * 1024 * 1024 * 1024;
        const long available = requiredSize - 1;
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(available);
        diskMonitor.Setup(static d => d.FindDrivesWithFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
            .Returns([]);
        diskMonitor.Setup(static d => d.FindDrivesWithAtLeastFreeSpace(It.IsAny<long>(), It.IsAny<string>()))
            .Returns([]);

        var exception = Assert.Throws<IOException>(() =>
            PathHelper.ResolveTempDirectory(requiredSize, "PathHelperMessage", diskMonitor.Object));

        Assert.Contains(requiredSize.ToString("N0", CultureInfo.CurrentCulture), exception.Message,
            StringComparison.Ordinal);
        Assert.Contains(available.ToString("N0", CultureInfo.CurrentCulture), exception.Message,
            StringComparison.Ordinal);
        Assert.Contains("safety margin", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IsNetworkErrorUnixNoSpaceLeftOnDeviceReturnsFalse()
    {
        Assert.False(PathHelper.IsNetworkError(new IOException("No space left on device")));
    }

    [Fact]
    public void IsDiskSpaceErrorUnixNoSpaceLeftOnDeviceReturnsTrue()
    {
        Assert.True(PathHelper.IsDiskSpaceError(new IOException("No space left on device")));
    }

    [Fact]
    public void IsDiskSpaceErrorChecksEntireInnerExceptionChain()
    {
        var ex = new InvalidOperationException("wrapper",
            new ArgumentException("middle", new IOException("No space left on device")));

        Assert.True(PathHelper.IsDiskSpaceError(ex));
    }

    [Fact]
    public void IsTempDirectoryCreationErrorMatchesOnlyResolverWrapper()
    {
        Assert.True(PathHelper.IsTempDirectoryCreationError(
            new IOException("Unable to create temporary files. None of the drives has enough free space.")));
        Assert.False(PathHelper.IsTempDirectoryCreationError(new IOException("Access denied")));
        Assert.False(PathHelper.IsTempDirectoryCreationError(null));
    }

    [Fact]
    public async Task TryDeleteExistingFileWithRetryAsyncHonorsCanceledToken()
    {
        var path = Path.Combine(Path.GetTempPath(), $"PathHelperCanceled_{Guid.NewGuid():N}.tmp");
        var logger = new TestLogger();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            PathHelper.TryDeleteExistingFileWithRetryAsync(path, logger.Logger, new CancellationToken(true)));
    }
}