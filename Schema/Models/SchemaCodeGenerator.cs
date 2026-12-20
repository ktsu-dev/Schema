// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Models;

using System.Collections.ObjectModel;
using ktsu.Schema.Models.Names;
using ktsu.Semantics.Paths;

/// <summary>
/// Represents a code generator in a schema.
/// </summary>
public class SchemaCodeGenerator : SchemaChild<CodeGeneratorName>
{
	/// <summary>
	/// Gets or sets the output path for generated code.
	/// </summary>
	public RelativeDirectoryPath OutputPath { get; set; } = new();

	/// <summary>
	/// Gets or sets the target language, naming which generator handles this configuration.
	/// </summary>
	/// <remarks>
	/// Matched case-insensitively against <see cref="Generation.ISchemaCodeGenerator.Language"/>.
	/// Empty means unconfigured, which <see cref="Schema.Validate"/> reports.
	/// </remarks>
	public LanguageName Language { get; set; } = new();

	/// <summary>
	/// Gets or sets the namespace generated code is emitted into.
	/// </summary>
	/// <remarks>
	/// Optional. A generator that has no namespace emits into the global one, which is legal but
	/// rarely what is wanted, so <see cref="Schema.Validate"/> reports it as a warning.
	/// </remarks>
	public CodeNamespace Namespace { get; set; } = new();

	/// <summary>
	/// Gets or sets the data source this generator also emits an editor for.
	/// </summary>
	/// <remarks>
	/// Optional. Empty means the generator emits the schema's types and nothing else. When set,
	/// it names one of the schema's <see cref="Schema.DataSources"/>, and a generator that
	/// supports it also emits a class that loads, validates, edits and saves that data source's
	/// records. A name that matches no data source is reported by <see cref="Schema.Validate"/>.
	/// </remarks>
	public DataSourceName DataSource { get; set; } = new();

	/// <summary>
	/// Resolves <see cref="OutputPath"/> against the directory the schema was loaded from.
	/// </summary>
	/// <param name="resolved">The absolute output directory, when one could be produced.</param>
	/// <returns>True if the path was resolved; false if the schema has no anchor or no output path is set.</returns>
	public bool TryResolveOutputPath(out AbsoluteDirectoryPath resolved)
	{
		resolved = new();
		return ParentSchema?.TryResolvePath(OutputPath, out resolved) ?? false;
	}

	/// <summary>
	/// Tries to remove this code generator from its parent schema.
	/// </summary>
	/// <returns>True if the code generator was removed; otherwise, false.</returns>
	public override bool TryRemove() => ParentSchema?.TryRemoveCodeGenerator(this) ?? false;

	/// <summary>
	/// Reports code generators that write to one output directory under names that give them one
	/// manifest file there.
	/// </summary>
	/// <remarks>
	/// Each run deletes every file its manifest lists that the run did not write, which is safe only
	/// while each generator has a manifest of its own. <c>Out/Gen</c> and <c>Out_Gen</c> share one on
	/// every system, and <c>Client</c> and <c>client</c> share one on Windows and macOS, so each run
	/// would delete the other's output while both report success. A name repeated exactly is left
	/// to the schema's duplicate-name check.
	/// </remarks>
	internal static void ReportSharedManifests(Collection<SchemaValidationIssue> issues, IEnumerable<SchemaCodeGenerator> generators)
	{
		IEnumerable<IGrouping<(string Directory, string Manifest), SchemaCodeGenerator>> groups = generators
			.GroupBy(
				generator => (OutputDirectoryKey(generator), Generation.GeneratedFileManifest.CollisionKeyFor(generator.Name)),
				ManifestLocationComparer.Instance);

		foreach (IGrouping<(string Directory, string Manifest), SchemaCodeGenerator> group in groups)
		{
			List<string> spellings = [.. group.Select(generator => generator.Name.ToString()).Distinct(StringComparer.Ordinal)];
			if (spellings.Count < 2)
			{
				continue;
			}

			string quoted = string.Join(", ", spellings.Select(name => $"'{name}'"));
			SchemaCodeGenerator later = group.Last(generator => generator.Name.ToString() != spellings[0]);
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = later.Name,
				Message = $"Code generators {quoted} write to the same output directory under names that share one manifest file on some file systems, so each run would delete the other's generated files.",
				Element = later,
			});
		}
	}

	/// <summary>
	/// Gets where a code generator writes: its resolved directory when the schema has a location,
	/// otherwise its output path as written.
	/// </summary>
	private static string OutputDirectoryKey(SchemaCodeGenerator generator)
	{
		string directory = generator.TryResolveOutputPath(out AbsoluteDirectoryPath resolved)
			? resolved.ToString()
			: generator.OutputPath.ToString();
		return directory.Replace('\\', '/').TrimEnd('/');
	}

	/// <summary>
	/// Compares output directories and manifest keys ignoring case, as Windows and macOS do.
	/// </summary>
	private sealed class ManifestLocationComparer : IEqualityComparer<(string Directory, string Manifest)>
	{
		internal static readonly ManifestLocationComparer Instance = new();

		public bool Equals((string Directory, string Manifest) x, (string Directory, string Manifest) y) =>
			StringComparer.OrdinalIgnoreCase.Equals(x.Directory, y.Directory) &&
			StringComparer.OrdinalIgnoreCase.Equals(x.Manifest, y.Manifest);

		public int GetHashCode((string Directory, string Manifest) obj) =>
			HashCode.Combine(
				StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Directory),
				StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Manifest));
	}
}
