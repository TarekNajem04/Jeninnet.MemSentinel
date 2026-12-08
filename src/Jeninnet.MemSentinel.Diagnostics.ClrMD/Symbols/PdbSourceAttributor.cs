//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Collections.Immutable;
using System.Reflection.PortableExecutable;

namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Symbols;

/// <summary>
/// Resolves portable-PDB source locations for managed method tokens.
/// </summary>
/// <remarks>
/// All work is on-demand and cached; nothing here runs on a hot path. Every public method returns
/// <see langword="null"/> instead of throwing: missing PDBs, mismatched PDBs, Windows (non-portable)
/// PDBs, embedded PDBs (no adjacent file), and unreadable files all degrade to unattributed output.
/// Do not call this per event or per allocation; call it once per retention path after analysis.
/// </remarks>
public static class PdbSourceAttributor {
    private const int MAX_CACHED_ASSEMBLIES = 32;
    private const long MAX_PDB_BYTES = 32L * 1024L * 1024L;
    private const long MAX_ASSEMBLY_BYTES = 256L * 1024L * 1024L;
    private const int METHOD_DEF_TOKEN_PREFIX = 0x06000000;
    private const int TYPE_DEF_TOKEN_PREFIX = 0x02000000;
    private const int TOKEN_ROW_ID_MASK = 0x00FFFFFF;

#if NET9_0_OR_GREATER
    private static readonly Lock _gate = new();
#else
    private static readonly object _gate = new();
#endif
    private static readonly Dictionary<string, CachedPdb> _cache = [with(StringComparer.Ordinal)];

    /// <summary>
    /// Tries to resolve the source location of a method token in the given assembly.
    /// </summary>
    /// <param name="assemblyPath">The full path of the managed assembly.</param>
    /// <param name="methodToken">The MethodDef metadata token (0x06xxxxxx).</param>
    /// <returns>The source location (first visible sequence point), or <see langword="null"/> when the PDB is absent or unreadable.</returns>
    public static SourceLocation? TryGetMethodSourceLocation(string assemblyPath, int methodToken) {
        var image = GetPdbImage(assemblyPath);
        if(image is null) {
            return null;
        }

        return TryGetMethodSource(image.Value, methodToken);
    }

    /// <summary>
    /// Tries to resolve the first attributable method from a metadata-ordered token sequence.
    /// </summary>
    /// <param name="assemblyPath">The full path of the managed assembly.</param>
    /// <param name="methodTokens">MethodDef tokens in metadata order (for example, <c>ClrType.Methods</c>).</param>
    /// <returns>
    /// The first method with sequence points, or <see langword="null"/> when nothing resolves.
    /// Type-level callers must document the result as approximate: it points into the type's file,
    /// not at the exact referencing line.
    /// </returns>
    public static SourceLocation? TryGetFirstMethodSourceLocation(string assemblyPath, IEnumerable<int> methodTokens) {
        if(methodTokens is null) {
            return null;
        }

        var image = GetPdbImage(assemblyPath);
        if(image is null) {
            return null;
        }

        try {
            // One provider for the whole token sequence: reopening it per token would also
            // recopy the cached image for every method.
            using var provider = MetadataReaderProvider.FromPortablePdbImage(image.Value);
            var reader = provider.GetMetadataReader();
            foreach(var token in methodTokens) {
                var location = TryGetMethodSource(reader, token);
                if(location is not null) {
                    return location;
                }
            }

            return null;
        }
#pragma warning disable CA1031 // Attribution is best-effort: any PDB failure degrades to null.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }

    /// <summary>
    /// Tries to resolve the source location of a type via its first attributed method.
    /// </summary>
    /// <param name="assemblyPath">The full path of the managed assembly.</param>
    /// <param name="typeToken">The TypeDef metadata token (0x02xxxxxx).</param>
    /// <returns>
    /// The first method with sequence points in metadata order, or <see langword="null"/> when
    /// nothing resolves. The result is approximate: it points into the type's file, not at the
    /// exact referencing line.
    /// </returns>
    /// <remarks>
    /// Type methods are read from the assembly metadata itself (<c>TypeDef.GetMethods</c>), never
    /// from a heap enumeration, so the result is deterministic for a given assembly and PDB pair.
    /// </remarks>
    public static SourceLocation? TryGetTypeSourceLocation(string assemblyPath, int typeToken) {
        if((typeToken & unchecked((int)0xFF000000)) != TYPE_DEF_TOKEN_PREFIX) {
            return null;
        }

        var rowId = typeToken & TOKEN_ROW_ID_MASK;
        if(rowId == 0) {
            return null;
        }

        var pdbImage = GetPdbImage(assemblyPath);
        if(pdbImage is null) {
            return null;
        }

        try {
            var info = new FileInfo(assemblyPath);
            if(!info.Exists || info.Length <= 0 || info.Length > MAX_ASSEMBLY_BYTES) {
                return null;
            }

            // PEReader reads CLI metadata from the PE image on demand; the stream must stay
            // open while the reader is used, so everything happens inside this block.
            using var stream = File.OpenRead(assemblyPath);
            using var peReader = new PEReader(stream);
            if(!peReader.HasMetadata) {
                return null;
            }

            var reader = peReader.GetMetadataReader();
            if(rowId > reader.TypeDefinitions.Count) {
                return null;
            }

            using var provider = MetadataReaderProvider.FromPortablePdbImage(pdbImage.Value);
            var pdbReader = provider.GetMetadataReader();
            var typeDefinition = reader.GetTypeDefinition(MetadataTokens.TypeDefinitionHandle(rowId));
            foreach(var methodHandle in typeDefinition.GetMethods()) {
                var location = TryGetMethodSource(pdbReader, MetadataTokens.GetToken(methodHandle));
                if(location is not null) {
                    return location;
                }
            }

            return null;
        }
#pragma warning disable CA1031 // Attribution is best-effort: any metadata failure degrades to null.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }

    private static SourceLocation? TryGetMethodSource(ImmutableArray<byte> pdbImage, int methodToken) {
        try {
            using var provider = MetadataReaderProvider.FromPortablePdbImage(pdbImage);
            return TryGetMethodSource(provider.GetMetadataReader(), methodToken);
        }
#pragma warning disable CA1031 // Attribution is best-effort: any PDB failure degrades to null.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }

    private static SourceLocation? TryGetMethodSource(MetadataReader reader, int methodToken) {
        try {
            if((methodToken & unchecked((int)0xFF000000)) != METHOD_DEF_TOKEN_PREFIX) {
                return null;
            }

            var rowId = methodToken & TOKEN_ROW_ID_MASK;
            if(rowId == 0) {
                return null;
            }

            // A PDB reader reports no MethodDefinition rows, so the row range cannot be checked up
            // front: an out-of-range handle throws below and degrades to null through the catch.
            var debugInfo = reader.GetMethodDebugInformation(MetadataTokens.MethodDefinitionHandle(rowId));
            if(debugInfo.Document.IsNil) {
                return null;
            }

            foreach(var sequencePoint in debugInfo.GetSequencePoints()) {
                if(sequencePoint.IsHidden || sequencePoint.StartLine <= 0) {
                    continue;
                }

                var document = reader.GetDocument(sequencePoint.Document);
                var filePath = reader.GetString(document.Name);
                if(string.IsNullOrWhiteSpace(filePath)) {
                    continue;
                }

                return new SourceLocation(filePath, sequencePoint.StartLine);
            }

            return null;
        }
#pragma warning disable CA1031 // Attribution is best-effort: any PDB failure degrades to null.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }

    private static ImmutableArray<byte>? GetPdbImage(string assemblyPath) {
        try {
            if(string.IsNullOrWhiteSpace(assemblyPath)) {
                return null;
            }

            var pdbPath = Path.ChangeExtension(assemblyPath, ".pdb");
            if(string.IsNullOrWhiteSpace(pdbPath)) {
                return null;
            }

            lock(_gate) {
                if(_cache.TryGetValue(assemblyPath, out var cached) && IsFresh(pdbPath, cached)) {
                    return cached.Image.IsDefaultOrEmpty ? null : cached.Image;
                }
            }

            var fresh = ReadPdbImage(pdbPath);

            lock(_gate) {
                if(_cache.Count >= MAX_CACHED_ASSEMBLIES) {
                    _cache.Clear();
                }

                _cache[assemblyPath] = fresh;
                return fresh.Image.IsDefaultOrEmpty ? null : fresh.Image;
            }
        }
#pragma warning disable CA1031 // Cache and file probing must never throw: PDB absence is a normal outcome.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }

    private static bool IsFresh(string pdbPath, CachedPdb cached) {
        var info = new FileInfo(pdbPath);
        return info.Exists && info.Length == cached.Length && info.LastWriteTimeUtc == cached.LastWriteUtc;
    }

    private static CachedPdb ReadPdbImage(string pdbPath) {
        var info = new FileInfo(pdbPath);
        if(!info.Exists || info.Length <= 0 || info.Length > MAX_PDB_BYTES) {
            return new CachedPdb([], info.Exists ? info.Length : 0, info.Exists ? info.LastWriteTimeUtc : DateTime.MinValue);
        }

        // Stored once as an immutable array: MetadataReaderProvider consumes it without copying.
        var image = File.ReadAllBytes(pdbPath).ToImmutableArray();
        return new CachedPdb(image, info.Length, info.LastWriteTimeUtc);
    }

    private sealed class CachedPdb(ImmutableArray<byte> image, long length, DateTime lastWriteUtc) {
        public ImmutableArray<byte> Image { get; } = image;
        public long Length { get; } = length;
        public DateTime LastWriteUtc { get; } = lastWriteUtc;
    }
}
