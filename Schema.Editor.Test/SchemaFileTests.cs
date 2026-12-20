// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Editor.Test;

using System;
using System.IO;

using ktsu.Schema.Models;
using ktsu.Schema.Models.Names;
using ktsu.Semantics.Paths;
using ktsu.Semantics.Strings;

/// <summary>
/// Reading and writing the document on disk, and what each failure is reported as.
/// </summary>
/// <remarks>
/// The reason a load failed is not decoration: a file written by a newer build of the library is
/// not a broken file, and the editor titles its message differently for each. Nothing here needs a
/// frame - this is the one part of the editor that was always plain logic.
/// </remarks>
[TestClass]
public sealed class SchemaFileTests
{
	private AbsoluteDirectoryPath scratchDirectory = null!;

	[TestInitialize]
	public void CreateScratchDirectory()
	{
		scratchDirectory = Path.GetTempPath().As<AbsoluteDirectoryPath>() / $"schema-file-tests-{Guid.NewGuid():N}".As<DirectoryName>();
		Directory.CreateDirectory(scratchDirectory);
	}

	[TestCleanup]
	public void DeleteScratchDirectory()
	{
		try
		{
			Directory.Delete(scratchDirectory, recursive: true);
		}
		catch (IOException)
		{
			// A leftover temporary directory is not worth failing a passing test over.
		}
	}

	private AbsoluteFilePath ScratchFile(string name) => scratchDirectory / name.As<FileName>();

	[TestMethod]
	public void ASchemaRoundTripsThroughAFile()
	{
		Schema source = new();
		source.AddClass("User".As<ClassName>());
		AbsoluteFilePath path = ScratchFile("round-trip.schema.json");

		Assert.IsTrue(SchemaFile.TrySave(source, path));
		Assert.IsTrue(SchemaFile.TryLoad(path, out Schema? loaded));

		Assert.IsNotNull(loaded);
		Assert.IsNotNull(loaded.GetClass("User".As<ClassName>()));
	}

	/// <summary>
	/// Saving creates the directories the path names, so a schema can be saved into a folder that
	/// does not exist yet.
	/// </summary>
	[TestMethod]
	public void SavingCreatesTheDirectoryTheFileGoesIn()
	{
		AbsoluteFilePath path = scratchDirectory / "nested".As<DirectoryName>() / "made.schema.json".As<FileName>();

		Assert.IsTrue(SchemaFile.TrySave(new Schema(), path));
		Assert.IsTrue(File.Exists(path));
	}

	/// <summary>
	/// A write that fails partway leaves the previous save as it was. Writing straight over the target
	/// truncated it first, so a full disk or a dropped share destroyed the only saved copy.
	/// </summary>
	[TestMethod]
	public void AFailedWriteLeavesThePreviousSaveIntact()
	{
		AbsoluteFilePath path = ScratchFile("kept.schema.json");
		Schema original = new();
		original.AddClass("User".As<ClassName>());
		Assert.IsTrue(SchemaFile.TrySave(original, path));
		byte[] before = File.ReadAllBytes(path);

		Schema edited = new();
		edited.AddClass("Order".As<ClassName>());
		bool saved = SchemaFile.TrySave(edited, path, static (target, content) =>
		{
			File.WriteAllText(target, content[..(content.Length / 2)]);
			throw new IOException("The disk is full.");
		});

		Assert.IsFalse(saved);
		Assert.AreSequenceEqual(before, File.ReadAllBytes(path));
	}

	/// <summary>
	/// The temporary file a failed save wrote into is removed, so failures do not litter the folder
	/// the schema lives in.
	/// </summary>
	[TestMethod]
	public void AFailedWriteLeavesNoTemporaryFileBehind()
	{
		AbsoluteFilePath path = ScratchFile("tidy.schema.json");

		bool saved = SchemaFile.TrySave(new Schema(), path, static (target, content) =>
		{
			File.WriteAllText(target, content);
			throw new IOException("The share went away.");
		});

		Assert.IsFalse(saved);
		Assert.HasCount(0, Directory.GetFiles(scratchDirectory));
	}

	/// <summary>
	/// A file the user may not write - read-only, or in a directory they do not own - is refused
	/// with <see cref="UnauthorizedAccessException"/>, which is not an <see cref="IOException"/>.
	/// It used to escape the save and close the editor with the work unsaved.
	/// </summary>
	[TestMethod]
	public void AWriteTheUserMayNotMakeFailsAndSaysWhy()
	{
		AbsoluteFilePath path = ScratchFile("locked.schema.json");

		bool saved = SchemaFile.TrySave(new Schema(), path, static (_, _) =>
			throw new UnauthorizedAccessException("Access to the path is denied."), out string? failure);

		Assert.IsFalse(saved);
		Assert.AreEqual("Access to the path is denied.", failure);
		Assert.HasCount(0, Directory.GetFiles(scratchDirectory));
	}

	/// <summary>
	/// A schema holding a number JSON cannot hold makes the serializer throw
	/// <see cref="ArgumentException"/>. It used to escape the save, skipping the save-failed popup.
	/// </summary>
	[TestMethod]
	public void ANonFiniteNumberFailsTheSaveAndSaysWhy()
	{
		AbsoluteFilePath path = ScratchFile("infinite.schema.json");
		Schema schema = new();
		SchemaMember speed = schema.AddClass("Body".As<ClassName>())!.AddMember("Speed".As<MemberName>())!;
		speed.SetType(new Models.Types.Double());
		speed.DefaultValue = new Models.Metadata.NumberDefault { Value = double.PositiveInfinity };

		bool saved = SchemaFile.TrySave(schema, path, out string? failure);

		Assert.IsFalse(saved);
		Assert.IsFalse(string.IsNullOrEmpty(failure));
		Assert.IsFalse(File.Exists(path));
		Assert.HasCount(0, Directory.GetFiles(scratchDirectory));
	}

	/// <summary>
	/// A save that succeeds reports no reason, so a caller can show one whenever there is one.
	/// </summary>
	[TestMethod]
	public void ASuccessfulSaveReportsNoFailure()
	{
		Assert.IsTrue(SchemaFile.TrySave(new Schema(), ScratchFile("fine.schema.json"), out string? failure));
		Assert.IsNull(failure);
	}

	/// <summary>
	/// Saving over an existing file replaces its content and leaves only that file in the folder.
	/// </summary>
	[TestMethod]
	public void SavingOverAnExistingFileReplacesIt()
	{
		AbsoluteFilePath path = ScratchFile("replaced.schema.json");
		Schema first = new();
		first.AddClass("User".As<ClassName>());
		Schema second = new();
		second.AddClass("Order".As<ClassName>());

		Assert.IsTrue(SchemaFile.TrySave(first, path));
		Assert.IsTrue(SchemaFile.TrySave(second, path));
		Assert.IsTrue(SchemaFile.TryLoad(path, out Schema? loaded));

		Assert.IsNotNull(loaded);
		Assert.IsNotNull(loaded.GetClass("Order".As<ClassName>()));
		Assert.IsNull(loaded.GetClass("User".As<ClassName>()));
		Assert.HasCount(1, Directory.GetFiles(scratchDirectory));
	}

	/// <summary>
	/// Saving through a symbolic link writes the file the link names and leaves the link a link. The
	/// atomic rename used to replace the link itself with a plain file, so a schema shared between
	/// projects through a link silently stopped being shared.
	/// </summary>
	[TestMethod]
	public void SavingThroughASymbolicLinkUpdatesTheFileItNames()
	{
		AbsoluteFilePath target = ScratchFile("shared.schema.json");
		AbsoluteFilePath link = ScratchFile("link.schema.json");
		Assert.IsTrue(SchemaFile.TrySave(new Schema(), target));

		try
		{
			File.CreateSymbolicLink(link, target);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Assert.Inconclusive($"Symbolic links cannot be made here: {exception.Message}");
		}

		Schema edited = new();
		edited.AddClass("Order".As<ClassName>());
		Assert.IsTrue(SchemaFile.TrySave(edited, link));

		Assert.IsNotNull(new FileInfo(link).LinkTarget, "The link was replaced by a plain file.");
		Assert.IsTrue(SchemaFile.TryLoad(target, out Schema? loaded));
		Assert.IsNotNull(loaded);
		Assert.IsNotNull(loaded.GetClass("Order".As<ClassName>()));
		Assert.HasCount(2, Directory.GetFileSystemEntries(scratchDirectory));
	}

	/// <summary>
	/// Saving over a file keeps its permission bits. The rename used to give the saved file the
	/// process's default mode, so a group-writable schema became writable by its owner alone.
	/// </summary>
	[TestMethod]
	public void SavingOverAFileKeepsItsPermissions()
	{
		if (OperatingSystem.IsWindows())
		{
			Assert.Inconclusive("Unix file modes do not apply on Windows.");
			return;
		}

		AbsoluteFilePath path = ScratchFile("shared-mode.schema.json");
		Assert.IsTrue(SchemaFile.TrySave(new Schema(), path));
		const UnixFileMode Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead;
		File.SetUnixFileMode(path, Mode);

		Assert.IsTrue(SchemaFile.TrySave(new Schema(), path));

		Assert.AreEqual(Mode, File.GetUnixFileMode(path));
	}

	[TestMethod]
	public void SavingWithNoPathFails() =>
		Assert.IsFalse(SchemaFile.TrySave(new Schema(), new AbsoluteFilePath()));

	/// <summary>
	/// A path whose parent is an existing file rather than a directory cannot be created, which is
	/// the failure the editor turns into its "failed to save" message.
	/// </summary>
	[TestMethod]
	public void SavingWhereADirectoryCannotBeMadeFails()
	{
		const string blockerName = "blocker";
		File.WriteAllText(ScratchFile(blockerName), "not a directory");
		AbsoluteFilePath path = scratchDirectory / blockerName.As<DirectoryName>() / "nested.schema.json".As<FileName>();

		Assert.IsFalse(SchemaFile.TrySave(new Schema(), path));
	}

	[TestMethod]
	public void LoadingWithNoPathSaysSo()
	{
		SchemaLoadResult result = SchemaFile.Load(new AbsoluteFilePath());

		Assert.IsFalse(result.IsSuccess);
		Assert.IsNull(result.Schema);
	}

	[TestMethod]
	public void LoadingAFileThatIsNotThereSaysSo()
	{
		SchemaLoadResult result = SchemaFile.Load(ScratchFile("absent.schema.json"));

		Assert.IsFalse(result.IsSuccess);
		Assert.IsTrue(result.Message.Contains("does not exist", StringComparison.Ordinal), $"The reason was '{result.Message}'.");
	}

	[TestMethod]
	public void LoadingSomethingThatIsNotASchemaSaysSo()
	{
		AbsoluteFilePath path = ScratchFile("nonsense.schema.json");
		File.WriteAllText(path, "{ this is not json");

		SchemaLoadResult result = SchemaFile.Load(path);

		Assert.IsFalse(result.IsSuccess);
		Assert.AreEqual(SchemaLoadStatus.InvalidJson, result.Status);
	}

	/// <summary>
	/// The failing load must not be reported through the out parameter as a schema, or the editor
	/// would replace the open document with nothing.
	/// </summary>
	[TestMethod]
	public void TryLoadReportsFailureWithoutASchema()
	{
		Assert.IsFalse(SchemaFile.TryLoad(ScratchFile("absent.schema.json"), out Schema? schema));
		Assert.IsNull(schema);
	}
}
