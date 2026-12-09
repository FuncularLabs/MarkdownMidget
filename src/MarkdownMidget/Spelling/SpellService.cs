using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace MarkdownMidget.Spelling;

/// <summary>
/// The app's own spell-check engine: the Windows Spell Checking API
/// (<c>ISpellChecker</c>) for the actual checking, with a dictionary that is
/// PRIVATE to Markdown Midget. We deliberately never call
/// <c>ISpellChecker::Add</c> — that writes into the user's OS-wide custom
/// dictionary — and instead filter results against our own word list, stored at
/// %LocalAppData%\MarkdownMidget\dictionary.txt. "Ignore All" words live only for
/// the session, and the document's own words to ignore only while it is open.
///
/// All COM access is serialized onto worker threads via a semaphore; the checker
/// is created lazily on first use. Results come back as [start, length) ranges
/// into the text that was checked.
/// </summary>
internal sealed class SpellService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ISpellChecker? _checker;
    private bool _unavailable; // COM creation failed once — don't retry every call

    // _dictionary/_ignored are mutated from the UI thread (context-menu actions)
    // while CheckCore reads them on a worker mid-check — every touch takes _sync.
    private readonly object _sync = new();
    private readonly HashSet<string> _dictionary = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _ignored = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _document = new(StringComparer.OrdinalIgnoreCase);

    private readonly string _dictionaryPath;

    private static string DefaultDictionaryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MarkdownMidget", "dictionary.txt");

    public SpellService() : this(DefaultDictionaryPath) { }

    /// <summary>Test seam: same behaviour against a caller-chosen file, so the
    /// cross-process merge-on-write semantics are testable against a temp path
    /// instead of the user's real dictionary.</summary>
    internal SpellService(string dictionaryPath)
    {
        _dictionaryPath = dictionaryPath;
        try
        {
            if (File.Exists(_dictionaryPath))
                foreach (var w in File.ReadAllLines(_dictionaryPath))
                    if (!string.IsNullOrWhiteSpace(w)) _dictionary.Add(w.Trim());
        }
        catch { /* no dictionary is fine */ }
    }

    /// <summary>Misspelled ranges in <paramref name="text"/>, private-dictionary and
    /// ignore-list already filtered out. Empty when the engine is unavailable.</summary>
    public async Task<List<(int Start, int Length)>> CheckAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new();
        await _gate.WaitAsync();
        try
        {
            return await Task.Run(() => CheckCore(text));
        }
        finally { _gate.Release(); }
    }

    /// <summary>Up to <paramref name="max"/> suggestions for a word (may be empty).</summary>
    public async Task<List<string>> SuggestAsync(string word, int max = 5)
    {
        if (string.IsNullOrWhiteSpace(word)) return new();
        await _gate.WaitAsync();
        try
        {
            return await Task.Run(() => SuggestCore(word, max));
        }
        finally { _gate.Release(); }
    }

    /// <summary>Add to the app-private dictionary (persisted). Never touches the OS dictionary.</summary>
    public void AddToDictionary(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        lock (_sync)
        {
            if (!_dictionary.Add(word.Trim())) return;
        }
        PersistMerged();
    }

    /// <summary>
    /// Add many words at once — the CUSTOM.DIC import path. One lock, one file
    /// write, unlike N calls to <see cref="AddToDictionary"/>, which would rewrite
    /// the dictionary file once per word.
    ///
    /// Import ONLY: this adds to the app-private dictionary and nothing is ever
    /// written back to the source the words came from (see CustomDicImport).
    /// </summary>
    /// <returns>Counts, and whether the dictionary file was actually saved —
    /// false means the words work this session but will not survive it, and the
    /// UI must say so rather than reporting a success that didn't persist.</returns>
    public (int Added, int AlreadyKnown, bool Persisted) ImportWords(IEnumerable<string> words)
    {
        int added = 0, known = 0;
        lock (_sync)
        {
            foreach (var raw in words)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                if (_dictionary.Add(raw.Trim())) added++; else known++;
            }
        }
        var persisted = added == 0 || PersistMerged();
        return (added, known, persisted);
    }

    /// <summary>
    /// Write the dictionary MERGED with whatever is on disk right now — never a
    /// blind snapshot of this process's memory.
    ///
    /// The app is multi-process: every window loads dictionary.txt once at startup
    /// and holds its own copy. A blind snapshot-write meant that window B, adding
    /// one word an hour after window A imported five hundred, would publish B's
    /// stale view and silently erase A's entire import from disk. Re-reading and
    /// unioning inside the write closes that hole for every sequential pair of
    /// writes; two writes in the same instant can still race (there is no
    /// cross-process lock), but each writer now preserves everything the last
    /// completed write contained, so the damage window collapses from "always"
    /// to "simultaneous". Words found on disk are also folded into memory, so
    /// this window learns its siblings' vocabulary at the same moment.
    ///
    /// Written via temp-file + atomic rename (the settings.json pattern) so a
    /// reader never sees a half-written dictionary.
    /// </summary>
    private bool PersistMerged()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_dictionaryPath)!);
            string[] snapshot;
            lock (_sync)
            {
                try
                {
                    if (File.Exists(_dictionaryPath))
                        foreach (var w in File.ReadAllLines(_dictionaryPath))
                            if (!string.IsNullOrWhiteSpace(w)) _dictionary.Add(w.Trim());
                }
                catch { /* unreadable file: write what we have rather than lose it */ }
                snapshot = _dictionary.OrderBy(w => w, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            var tmp = _dictionaryPath + "." + Environment.ProcessId + ".tmp";
            try
            {
                File.WriteAllLines(tmp, snapshot);
                File.Move(tmp, _dictionaryPath, overwrite: true);
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* leave it */ } }
            return true;
        }
        catch { return false; }   // in-memory state still works this session
    }

    /// <summary>Ignore a word for the rest of this session.</summary>
    public void IgnoreAll(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        lock (_sync) _ignored.Add(word.Trim());
    }

    /// <summary>The words the open document's own comments list (<see cref="IgnoreComments"/>), read afresh before each check.</summary>
    public void SetDocumentWords(IEnumerable<string> words)
    {
        var set = new HashSet<string>(words, StringComparer.OrdinalIgnoreCase);
        lock (_sync) _document = set;
    }

    public bool IsKnown(string word)
    {
        lock (_sync) return _dictionary.Contains(word) || _ignored.Contains(word) || _document.Contains(word);
    }

    // ---- engine core (worker thread; serialized by _gate) ----

    private List<(int, int)> CheckCore(string text) =>
        GetChecker() is { } checker ? CheckInChunks(text, chunk => CheckChunk(checker, chunk)) : new();

    /// <summary>Check time grows faster than text, so check each chunk alone and offset its ranges back. A repeated word across two chunks goes unflagged.</summary>
    internal static List<(int Start, int Length)> CheckInChunks(string text, Func<string, List<(int, int)>> check, int size = 16_000) =>
        Chunks(text, size).SelectMany(c => check(text.Substring(c.Start, c.Length)).Select(h => (c.Start + h.Item1, h.Item2))).ToList();

    /// <summary>Pieces of at most <paramref name="size"/> chars, each ending just after a line break, at a blank
    /// line in its second half when there is one. A longer line stays whole.</summary>
    internal static IEnumerable<(int Start, int Length)> Chunks(string text, int size = 16_000)
    {
        for (int start = 0, end; start < text.Length; start = end)
        {
            int last = start + size - 1, cut = -1;
            if (last < text.Length - 1)
            {
                cut = Math.Max(text.LastIndexOf("\n\n", last, size / 2, StringComparison.Ordinal),
                               text.LastIndexOf("\n\r\n", last, size / 2, StringComparison.Ordinal));
                if (cut < 0) cut = text.LastIndexOf('\n', last, size);
                if (cut < 0) cut = text.IndexOf('\n', last + 1);
            }
            end = cut < 0 ? text.Length : cut + 1;
            yield return (start, end - start);
        }
    }

    private List<(int, int)> CheckChunk(ISpellChecker checker, string text)
    {
        var results = new List<(int, int)>();
        try
        {
            var errors = checker.Check(text);
            while (true)
            {
                ISpellingError? err = null;
                try { errors.Next(out err); } catch { break; }
                if (err is null) break;
                var start = (int)err.StartIndex;
                var len = (int)err.Length;
                Marshal.ReleaseComObject(err);
                if (start < 0 || len <= 0 || start + len > text.Length) continue;
                var word = text.Substring(start, len);
                if (IsKnown(word)) continue;               // the private dictionary IS the filter
                results.Add((start, len));
            }
            Marshal.ReleaseComObject(errors);
        }
        catch { /* a single bad call returns what we have */ }
        return results;
    }

    private List<string> SuggestCore(string word, int max)
    {
        var checker = GetChecker();
        var list = new List<string>();
        if (checker is null) return list;
        try
        {
            var e = checker.Suggest(word);
            var buf = new string[1];
            while (list.Count < max && e.Next(1, buf, IntPtr.Zero) == 0 && buf[0] is not null)
                list.Add(buf[0]);
            Marshal.ReleaseComObject(e);
        }
        catch { /* suggestions are best-effort */ }
        return list;
    }

    private ISpellChecker? GetChecker()
    {
        if (_checker is not null) return _checker;
        if (_unavailable) return null;
        try
        {
            var type = Type.GetTypeFromCLSID(new Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC"))!;
            var factory = (ISpellCheckerFactory)Activator.CreateInstance(type)!;
            factory.IsSupported("en-US", out var supported);
            if (supported == 0) { _unavailable = true; return null; }
            _checker = factory.CreateSpellChecker("en-US");
            return _checker;
        }
        catch
        {
            _unavailable = true;   // e.g. Windows spell checking disabled by policy
            return null;
        }
    }
}

// ===== Minimal COM interop for the Windows Spell Checking API (spellcheck.h) =====
// Vtable order must match the header exactly. Verified against .NET 10 in the
// de-risk spike (interop, ranges, suggestions, and perf: 50k chars ≈ 100ms,
// one paragraph ≈ 1ms).

[ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISpellCheckerFactory
{
    [return: MarshalAs(UnmanagedType.Interface)] object get_SupportedLanguages();
    void IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag, out int value);
    [return: MarshalAs(UnmanagedType.Interface)] ISpellChecker CreateSpellChecker(
        [MarshalAs(UnmanagedType.LPWStr)] string languageTag);
}

[ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISpellChecker
{
    string LanguageTag { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
    [return: MarshalAs(UnmanagedType.Interface)] IEnumSpellingError Check(
        [MarshalAs(UnmanagedType.LPWStr)] string text);
    [return: MarshalAs(UnmanagedType.Interface)] IEnumString Suggest(
        [MarshalAs(UnmanagedType.LPWStr)] string word);
    void Add([MarshalAs(UnmanagedType.LPWStr)] string word);   // NEVER CALLED — writes the OS dictionary
    void Ignore([MarshalAs(UnmanagedType.LPWStr)] string word);
    void AutoCorrect([MarshalAs(UnmanagedType.LPWStr)] string from,
                     [MarshalAs(UnmanagedType.LPWStr)] string to);
    void GetOptionValue([MarshalAs(UnmanagedType.LPWStr)] string optionId, out byte value);
    [return: MarshalAs(UnmanagedType.Interface)] object get_OptionIds();
    string Id { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
    string LocalizedName { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
}

[ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEnumSpellingError
{
    void Next([MarshalAs(UnmanagedType.Interface)] out ISpellingError? value);
}

[ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISpellingError
{
    uint StartIndex { get; }
    uint Length { get; }
    uint CorrectiveAction { get; }
    string Replacement { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
}

[ComImport, Guid("00000101-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEnumString
{
    [PreserveSig] int Next(int celt,
        [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr), Out] string[] rgelt,
        IntPtr pceltFetched);
    [PreserveSig] int Skip(int celt);
    void Reset();
    void Clone(out IEnumString ppenum);
}
