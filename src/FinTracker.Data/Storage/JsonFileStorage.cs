using System.Text.Json;

namespace FinTracker.Data.Storage;

public sealed class JsonFileStorage
{
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DataSnapshot _data = new();
    private bool _loaded;

    public JsonFileStorage(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Путь к файлу не может быть пустым.", nameof(filePath));
        _path = filePath;
    }

    public string FilePath => _path;

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        if (_loaded) return;
        await _gate.WaitAsync(ct);
        try
        {
            if (_loaded) return;

            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            if (File.Exists(_path))
            {
                try
                {
                    await using var fs = File.OpenRead(_path);
                    var loaded = await JsonSerializer.DeserializeAsync<DataSnapshot>(fs, JsonOptionsProvider.Options, ct);
                    _data = loaded ?? new DataSnapshot();
                }
                catch (Exception ex) when (ex is JsonException or InvalidDataException)
                {
                    var backup = _path + ".bak";
                    if (File.Exists(backup))
                    {
                        await using var fs = File.OpenRead(backup);
                        var loaded = await JsonSerializer.DeserializeAsync<DataSnapshot>(fs, JsonOptionsProvider.Options, ct);
                        _data = loaded ?? new DataSnapshot();
                    }
                    else
                    {
                        _data = new DataSnapshot();
                    }
                }
            }
            _loaded = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<T> ReadAsync<T>(Func<DataSnapshot, T> reader, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reader);
        await EnsureLoadedAsync(ct);
        await _gate.WaitAsync(ct);
        try
        {
            return reader(_data);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task MutateAsync(Action<DataSnapshot> mutator, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(mutator);
        await EnsureLoadedAsync(ct);
        await _gate.WaitAsync(ct);
        try
        {
            mutator(_data);
            await PersistUnsafeAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task PersistUnsafeAsync(CancellationToken ct)
    {
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var temp = _path + ".tmp";
        var backup = _path + ".bak";

        await using (var fs = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(fs, _data, JsonOptionsProvider.Options, ct);
        }

        if (File.Exists(_path))
        {
            File.Replace(temp, _path, backup, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(temp, _path);
        }
    }
}
