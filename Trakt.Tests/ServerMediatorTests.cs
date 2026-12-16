using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Trakt.Tests;

/// <summary>
/// How <see cref="ServerMediator"/> treats playback events it cannot scrobble.
/// A YouTube (remote) trailer is played from a made-up item with no library Id, so the server raises its
/// start, progress (every 500 ms from the web client) and stop events with <c>Item == null</c>. That is
/// normal, not an error: logging it at Error flooded the server log with thousands of lines per trailer.
/// </summary>
public sealed class ServerMediatorTests : IDisposable
{
    private const string MediatorCategory = "Trakt.ServerMediator";

    private readonly Mock<ISessionManager> _sessionManager = new();
    private readonly RecordingLoggerFactory _loggerFactory = new();
    private readonly ServerMediator _mediator;

    public ServerMediatorTests()
    {
        _mediator = new ServerMediator(
            _sessionManager.Object,
            Mock.Of<IUserDataManager>(),
            Mock.Of<ILibraryManager>(),
            _loggerFactory,
            Mock.Of<IHttpClientFactory>(),
            Mock.Of<IServerApplicationHost>(),
            Mock.Of<IUserManager>());
        _mediator.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _mediator.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        _mediator.Dispose();
        _loggerFactory.Dispose();
    }

    public static TheoryData<string> PlaybackEvents => new() { "start", "progress", "stopped" };

    [Theory]
    [MemberData(nameof(PlaybackEvents))]
    public void TrailerPlaybackEvent_IsNotLoggedAsWarningOrError(string playbackEvent)
    {
        RaisePlaybackEvent(playbackEvent, users: [TestUser()], item: null);

        var mediatorEntries = _loggerFactory.Entries.Where(e => e.Category == MediatorCategory).ToList();
        Assert.NotEmpty(mediatorEntries); // the handler ran and said something
        Assert.DoesNotContain(mediatorEntries, e => e.Level >= LogLevel.Warning);
    }

    [Theory]
    [MemberData(nameof(PlaybackEvents))]
    public void PlaybackEventWithoutUsers_IsStillLoggedAsError(string playbackEvent)
    {
        RaisePlaybackEvent(playbackEvent, users: [], item: new Movie { Name = "A library movie" });

        Assert.Contains(
            _loggerFactory.Entries,
            e => e.Category == MediatorCategory && e.Level == LogLevel.Error);
    }

    private static User TestUser() => new("trailer-watcher", "auth-provider", "reset-provider");

    private void RaisePlaybackEvent(string playbackEvent, List<User> users, Movie item)
    {
        switch (playbackEvent)
        {
            case "start":
                _sessionManager.Raise(m => m.PlaybackStart += null, new PlaybackProgressEventArgs { Users = users, Item = item });
                break;
            case "progress":
                _sessionManager.Raise(m => m.PlaybackProgress += null, new PlaybackProgressEventArgs { Users = users, Item = item });
                break;
            case "stopped":
                _sessionManager.Raise(m => m.PlaybackStopped += null, new PlaybackStopEventArgs { Users = users, Item = item });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(playbackEvent), playbackEvent, null);
        }
    }

    private sealed record LogEntry(string Category, LogLevel Level, string Message);

    /// <summary>Keeps every log entry, at every level, for the test to inspect.</summary>
    private sealed class RecordingLoggerFactory : ILoggerFactory
    {
        public List<LogEntry> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(categoryName, Entries);

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger(string category, List<LogEntry> entries) : ILogger
    {
        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            lock (entries)
            {
                entries.Add(new LogEntry(category, logLevel, formatter(state, exception)));
            }
        }
    }
}
