// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Tests;

using ktsu.Schema.Generation;
using ktsu.Schema.Models;
using ktsu.Schema.Models.Names;
using ktsu.Semantics.Paths;
using ktsu.Semantics.Strings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Code generators whose names give them one manifest file in a shared output directory, so each
/// run would delete the other's output (#405).
/// </summary>
[TestClass]
public sealed class CodeGeneratorManifestCollisionTests
{
	private static bool IsManifestCollision(SchemaValidationIssue issue) =>
		issue.Severity == SchemaValidationSeverity.Error && issue.Message.Contains("share one manifest file", StringComparison.Ordinal);

	private static SchemaCodeGenerator AddGenerator(Schema schema, string name, string outputPath)
	{
		SchemaCodeGenerator generator = schema.AddCodeGenerator(name.As<CodeGeneratorName>())!;
		generator.Language = LanguageName.CSharp;
		generator.Namespace = "Generated".As<CodeNamespace>();
		generator.OutputPath = outputPath.As<RelativeDirectoryPath>();
		return generator;
	}

	[TestMethod]
	[DataRow("Out_Gen", "Out/Gen")]
	[DataRow("Game_Client", "Game:Client")]
	[DataRow("Client", "client")]
	public void GeneratorsSharingAManifestInOneDirectoryAreAnError(string first, string second)
	{
		Schema schema = new();
		schema.AddClass("User".As<ClassName>());
		AddGenerator(schema, first, "out");
		SchemaCodeGenerator later = AddGenerator(schema, second, "out");

		SchemaValidationIssue issue = schema.Validate().Single(IsManifestCollision);

		Assert.Contains($"'{first}'", issue.Message);
		Assert.Contains($"'{second}'", issue.Message);
		Assert.AreSame(later, issue.Element);
	}

	[TestMethod]
	public void GeneratorsSharingAManifestNameInDifferentDirectoriesAreAllowed()
	{
		Schema schema = new();
		schema.AddClass("User".As<ClassName>());
		AddGenerator(schema, "Client", "client-out");
		AddGenerator(schema, "client", "server-out");

		Assert.IsFalse(schema.Validate().Any(IsManifestCollision));
	}

	[TestMethod]
	public void GeneratorsWithTheirOwnManifestsInOneDirectoryAreAllowed()
	{
		Schema schema = new();
		schema.AddClass("User".As<ClassName>());
		AddGenerator(schema, "Client", "out");
		AddGenerator(schema, "Server", "out");

		Assert.IsFalse(schema.Validate().Any(IsManifestCollision));
	}

	/// <summary>
	/// Neither generator runs, so neither deletes the other's files, where before each run removed
	/// the other's output while both reported success.
	/// </summary>
	[TestMethod]
	public void GeneratingTwiceWithCollidingGeneratorsDeletesNothing()
	{
		string directory = Path.Combine(Path.GetTempPath(), $"schema-gen-{Guid.NewGuid():N}");
		Directory.CreateDirectory(directory);
		try
		{
			Schema schema = new();
			schema.AddClass("User".As<ClassName>());
			schema.SetSourceFile(Path.Combine(directory, "test.schema.json").As<AbsoluteFilePath>());
			SchemaCodeGenerator first = AddGenerator(schema, "Out_Gen", "out");
			SchemaCodeGenerator second = AddGenerator(schema, "Out/Gen", "out");
			string output = Path.Combine(directory, "out");
			Directory.CreateDirectory(output);
			string handWritten = Path.Combine(output, "User.cs");
			File.WriteAllText(handWritten, "// kept");

			for (int run = 0; run < 2; run++)
			{
				Assert.AreEqual(SchemaGenerationStatus.SchemaInvalid, SchemaGenerator.GenerateToDisk(schema, first).Status);
				Assert.AreEqual(SchemaGenerationStatus.SchemaInvalid, SchemaGenerator.GenerateToDisk(schema, second).Status);
			}

			Assert.AreEqual("// kept", File.ReadAllText(handWritten));
		}
		finally
		{
			Directory.Delete(directory, recursive: true);
		}
	}
}
