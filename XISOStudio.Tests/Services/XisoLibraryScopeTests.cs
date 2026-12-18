using XISOSharp;
using XISOStudio.Services;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests process-wide XISOSharp settings scoping in <c>XisoLibraryScope</c>.</summary>
public sealed class XisoLibraryScopeTests
{
    [Fact]
    public void EnterDisablesMediaEnableAndRestoresPreviousSettings()
    {
        var previousMediaEnable = Logger.MediaEnable;
        var previousRemoveSystemUpdate = Logger.RemoveSystemUpdate;
        var previousForwardInfo = Logger.ForwardInfo;
        var previousForwardError = Logger.ForwardError;

        try
        {
            Logger.MediaEnable = true;
            Logger.RemoveSystemUpdate = true;
            Action<string> marker = static _ => { };
            Logger.ForwardInfo = marker;

            using (XisoLibraryScope.Enter(new TestLogger().Logger, removeSystemUpdate: false))
            {
                Assert.False(Logger.MediaEnable);
                Assert.False(Logger.RemoveSystemUpdate);
                Assert.NotSame(marker, Logger.ForwardInfo);

                using (XisoLibraryScope.Enter(removeSystemUpdate: true))
                {
                    Assert.False(Logger.MediaEnable);
                    Assert.True(Logger.RemoveSystemUpdate);
                }

                Assert.False(Logger.MediaEnable);
                Assert.False(Logger.RemoveSystemUpdate);
            }

            Assert.True(Logger.MediaEnable);
            Assert.True(Logger.RemoveSystemUpdate);
            Assert.Same(marker, Logger.ForwardInfo);
        }
        finally
        {
            Logger.MediaEnable = previousMediaEnable;
            Logger.RemoveSystemUpdate = previousRemoveSystemUpdate;
            Logger.ForwardInfo = previousForwardInfo;
            Logger.ForwardError = previousForwardError;
        }
    }

    [Fact]
    public void EnterAppliesRequestedMediaEnableAndRestoresOuterValue()
    {
        var previousMediaEnable = Logger.MediaEnable;
        var previousRemoveSystemUpdate = Logger.RemoveSystemUpdate;

        try
        {
            Logger.MediaEnable = false;
            Logger.RemoveSystemUpdate = false;

            using (XisoLibraryScope.Enter(mediaEnable: true))
            {
                Assert.True(Logger.MediaEnable);

                using (XisoLibraryScope.Enter(removeSystemUpdate: true, mediaEnable: false))
                {
                    Assert.False(Logger.MediaEnable);
                    Assert.True(Logger.RemoveSystemUpdate);
                }

                Assert.True(Logger.MediaEnable);
                Assert.False(Logger.RemoveSystemUpdate);
            }

            Assert.False(Logger.MediaEnable);
        }
        finally
        {
            Logger.MediaEnable = previousMediaEnable;
            Logger.RemoveSystemUpdate = previousRemoveSystemUpdate;
        }
    }

    [Fact]
    public async Task NestedScopeAcrossAwaitDoesNotDeadlock()
    {
        var previousMediaEnable = Logger.MediaEnable;
        try
        {
            Logger.MediaEnable = true;
            using var outer = XisoLibraryScope.Enter();
            await Task.Yield();
            using (XisoLibraryScope.Enter(removeSystemUpdate: true))
            {
                Assert.False(Logger.MediaEnable);
                Assert.True(Logger.RemoveSystemUpdate);
            }

            using var nested = XisoLibraryScope.Enter();
            Assert.False(Logger.MediaEnable);
        }
        finally
        {
            Logger.MediaEnable = previousMediaEnable;
        }
    }
}
