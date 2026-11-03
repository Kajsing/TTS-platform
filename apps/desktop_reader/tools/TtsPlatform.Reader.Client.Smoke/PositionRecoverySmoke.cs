using System.Collections.Concurrent;
using System.Text.Json;
using TtsPlatform.Reader.Application;
using TtsPlatform.Reader.Client;

internal static class PositionRecoverySmoke
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static async Task<int> RunAsync(string baseUrl, ITokenProvider tokenProvider)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var token = new FixedToken(await tokenProvider.GetTokenAsync(timeout.Token));
        using var observerHttp = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(5) };
        var observer = new ReaderServiceClient(observerHttp, baseUrl, token);
        var recovered = await RunScenarioAsync(baseUrl, token, observer, foreignWriter: false, timeout.Token);
        var conflict = await RunScenarioAsync(baseUrl, token, observer, foreignWriter: true, timeout.Token);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            committed_response_cancellation = true,
            exact_position_readback = true,
            resumed_real_stream = true,
            fully_played_cursor_preserved = true,
            foreign_writer_preserved = true,
            genuine_service_cas_conflict = true,
            successful_pause_readbacks = recovered.Readbacks,
            successful_pause_put_versions = recovered.ExpectedVersions,
            foreign_pause_readbacks = conflict.Readbacks,
            foreign_pause_put_versions = conflict.ExpectedVersions,
            resumed_pcm_bytes = recovered.ResumedPcmBytes,
        }));
        return 0;
    }

    private static async Task<ScenarioResult> RunScenarioAsync(
        string baseUrl, ITokenProvider token, ReaderServiceClient observer, bool foreignWriter, CancellationToken cancellationToken)
    {
        var document = await observer.CreateDocumentAsync(new CreateDocumentRequest(
            foreignWriter ? "Foreign position fixture" : "Lost acknowledgement fixture", "plain_text",
            "First fully played paragraph.\n\nSecond paragraph remains for resume.", AllowDuplicate: true), cancellationToken);
        var blocks = (await observer.GetBlocksAsync(document.Id, cancellationToken: cancellationToken)).Blocks;
        Require(blocks.Count == 2, "two source paragraphs");
        var handler = new LostAcknowledgementHandler();
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        var client = new ReaderServiceClient(http, baseUrl, token);
        var audio = new SilentAudioOutput();
        var diagnostics = new Diagnostics();
        await using var playback = new ReaderPlaybackCoordinator(client,
            new ReaderStreamClient(baseUrl, token), audio, diagnostics);
        var states = new ConcurrentQueue<PlaybackStateChanged>();
        playback.StateChanged += (_, state) => states.Enqueue(state);
        await playback.PlayAsync(document, cancellationToken: cancellationToken);
        var committed = await handler.Committed.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        Require(committed.Request.ExpectedRowVersion == 0 && committed.Position.RowVersion == 1 &&
            !committed.Request.Completed && committed.Request.Cursor == playback.LastFullyPlayedCursor &&
            committed.Request.Cursor.BlockId == blocks[0].Id && committed.Request.Cursor.BlockOrdinal == 0 &&
            committed.Request.Cursor.CharacterOffset is > 0 && committed.Request.Cursor.CharacterOffset <= blocks[0].Text.Length,
            "only the fully consumed first paragraph was committed");
        ReaderPosition? foreign = null;
        if (foreignWriter)
        {
            var cursor = new ReaderCursor(document.Id, blocks[1].Id, 1, 0, document.ContentRevision);
            foreign = await observer.SavePositionAsync(document.Id,
                new SavePositionRequest(cursor, ExpectedRowVersion: 1), cancellationToken);
            Require(foreign.RowVersion == 2, "independent writer committed a different position");
            try
            {
                await observer.SavePositionAsync(document.Id, committed.Request, cancellationToken);
                throw new InvalidOperationException("Stale real HTTP position CAS unexpectedly succeeded.");
            }
            catch (ReaderApiException error) when (error.StatusCode == 409 && error.ErrorType == "reader_revision_conflict") { }
        }

        await playback.PauseAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        Require(playback.State == ReaderPlaybackState.Paused && handler.LostReplies == 1 &&
            handler.ReadbacksAfterLoss == 1 && playback.LastFullyPlayedCursor == committed.Request.Cursor,
            "pause performs one bounded readback without advancing heard progress");
        var versions = handler.ExpectedVersions.ToArray();
        var position = await observer.GetPositionAsync(document.Id, cancellationToken);
        if (foreignWriter)
        {
            Require(versions.SequenceEqual(new int?[] { 0 }) && position == foreign &&
                diagnostics.Events.Any(item => item.Name == "position_write_conflict" && item.StatusCode == 409 &&
                    item.ExpectedRowVersion == 0 && item.ActualRowVersion == 2),
                "a foreign position remains untouched and is not adopted for a retry");
            return new ScenarioResult(handler.ReadbacksAfterLoss, versions, 0);
        }

        Require(versions.SequenceEqual(new int?[] { 0, 1 }) && position is { RowVersion: 2, Completed: false } &&
            position.Cursor == committed.Request.Cursor && !states.Any(item => item.State == ReaderPlaybackState.Faulted) &&
            states.Last().Message is null && diagnostics.Events.Count(item => item.Name == "position_write_confirmed" &&
                item.ExpectedRowVersion == 0 && item.ActualRowVersion == 1) == 1,
            "exact commit acknowledgement precedes normal CAS flush, with no blind write retry");
        var consumedBeforeResume = audio.ConsumedBytes;
        var terminal = new TaskCompletionSource<PlaybackStateChanged>(TaskCreationOptions.RunContinuationsAsynchronously);
        playback.StateChanged += (_, state) =>
        {
            if (state.State is ReaderPlaybackState.Completed or ReaderPlaybackState.Faulted) terminal.TrySetResult(state);
        };
        await playback.PlayAsync(document, cancellationToken: cancellationToken);
        var complete = await terminal.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        Require(complete.State == ReaderPlaybackState.Completed && complete.Cursor?.BlockId == blocks[1].Id &&
            complete.Cursor.CharacterOffset == blocks[1].Text.Length && audio.ConsumedBytes > consumedBeforeResume &&
            handler.ExpectedVersions.SequenceEqual(new int?[] { 0, 1, 2 }) && handler.Conflicts == 0,
            "subsequent real WebSocket playback completes with strict CAS and no 409");
        return new ScenarioResult(handler.ReadbacksAfterLoss, versions, audio.ConsumedBytes - consumedBeforeResume);
    }

    private static void Require(bool condition, string stage)
    {
        if (!condition) throw new InvalidOperationException($"Position recovery acceptance failed: {stage}.");
    }

    private sealed record ScenarioResult(int Readbacks, int?[] ExpectedVersions, long ResumedPcmBytes);
    private sealed record CommittedWrite(SavePositionRequest Request, ReaderPosition Position);

    private sealed class FixedToken(string? value) : ITokenProvider
    {
        public ValueTask<string?> GetTokenAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(value);
    }

    private sealed class Diagnostics : IPlaybackPerformanceSink
    {
        public ConcurrentQueue<PlaybackPerformanceEvent> Events { get; } = new();
        public void Record(PlaybackPerformanceEvent performanceEvent) => Events.Enqueue(performanceEvent);
    }

    private sealed class LostAcknowledgementHandler : DelegatingHandler
    {
        private int _positionWrites, _lostReplies, _readbacksAfterLoss, _conflicts;
        public int LostReplies => Volatile.Read(ref _lostReplies);
        public int ReadbacksAfterLoss => Volatile.Read(ref _readbacksAfterLoss);
        public int Conflicts => Volatile.Read(ref _conflicts);
        public ConcurrentQueue<int?> ExpectedVersions { get; } = new();
        public TaskCompletionSource<CommittedWrite> Committed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public LostAcknowledgementHandler() : base(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) { }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var positionRoute = request.RequestUri!.AbsolutePath.EndsWith("/position", StringComparison.Ordinal);
            if (positionRoute && request.Method == HttpMethod.Get && LostReplies > 0)
                Interlocked.Increment(ref _readbacksAfterLoss);
            SavePositionRequest? attempted = null;
            if (positionRoute && request.Method == HttpMethod.Put)
            {
                attempted = JsonSerializer.Deserialize<SavePositionRequest>(
                    await request.Content!.ReadAsStringAsync(cancellationToken), JsonOptions)!;
                attempted = attempted with
                {
                    Cursor = attempted.Cursor with
                    { DocumentId = Uri.UnescapeDataString(request.RequestUri.AbsolutePath.Split('/')[4]) }
                };
                ExpectedVersions.Enqueue(attempted.ExpectedRowVersion);
            }
            var response = await base.SendAsync(request, cancellationToken);
            if (positionRoute && (int)response.StatusCode == 409) Interlocked.Increment(ref _conflicts);
            if (attempted is not null && Interlocked.Increment(ref _positionWrites) == 1 && response.IsSuccessStatusCode)
            {
                var saved = JsonSerializer.Deserialize<ReaderPosition>(
                    await response.Content.ReadAsStringAsync(cancellationToken), JsonOptions)!;
                Committed.TrySetResult(new(attempted, saved));
                try { await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken); }
                catch (OperationCanceledException)
                {
                    Interlocked.Increment(ref _lostReplies);
                    response.Dispose();
                    throw;
                }
            }
            return response;
        }
    }

    // Consumes submitted PCM deterministically, never opens a Windows audio device.
    // The first packet waits beyond the coordinator's one-second save interval.
    private sealed class SilentAudioOutput : IAudioOutput
    {
        private readonly object _gate = new();
        private long _generation = 1, _submitted, _played, _consumed;
        private int _delayed;
        public long ConsumedBytes => Interlocked.Read(ref _consumed);
        public AudioPlaybackCheckpoint SubmittedCheckpoint { get { lock (_gate) return new(_generation, _submitted); } }
        public AudioPlaybackCheckpoint PlayedCheckpoint { get { lock (_gate) return new(_generation, _played); } }
        public async Task PlayAsync(ReadOnlyMemory<byte> pcmBytes, PcmAudioFormat format, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _delayed, 1) == 0) await Task.Delay(1100, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate) { _submitted += pcmBytes.Length; _played = _submitted; }
            Interlocked.Add(ref _consumed, pcmBytes.Length);
        }
        public Task DrainAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate) _played = _submitted;
            return Task.CompletedTask;
        }
        public Task StopAsync(CancellationToken cancellationToken = default)
        {
            lock (_gate) { _generation++; _submitted = 0; _played = 0; }
            return Task.CompletedTask;
        }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
