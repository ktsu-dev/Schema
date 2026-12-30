## v1.40.7 (patch)

Changes since v1.40.6:

- [patch] Let a bound class have a member named Json, and reject one named \<Class\>Record (Claude)

## v1.40.7-pre.1 (prerelease)

Changes since v1.40.6:

- Bump Polyfill from 12.0.0 to 12.2.0 (dependabot[bot])

## v1.40.6 (patch)

Changes since v1.40.5:

- Merge main into claude/schema-366-clamp-type-default (Claude)
- Merge main into claude/schema-378-semantic-default-ranges (Claude)
- [patch] Check a default against semantic ranges in a method of its own (Claude)
- [patch] Move ktsu.Coder to 3.20.4 to drop the vulnerable YamlDotNet 18.1.1 (Claude)
- [patch] Move ktsu.Coder to 3.20.4 to drop the vulnerable YamlDotNet 18.1.1 (Claude)
- [patch] Start a ranged member with no default inside its range when migrating (Claude)
- [patch] Hold a default to the ranges of the semantic types that bound it (Claude)

## v1.40.5 (patch)

Changes since v1.40.4:

- Merge remote-tracking branch 'refs/remotes/origin/main' into claude/schema-356-rename-data-source-generators ([@matt-edmondson](https://github.com/matt-edmondson))
- Repoint code generators when their data source is renamed [patch] (Claude)

## v1.40.4 (patch)

Changes since v1.40.3:

- Repoint a map's keyType when its enum is renamed [patch] (Claude)

## v1.40.4-pre.2 (prerelease)

Changes since v1.40.4-pre.1:

- Bump the ktsu group with 20 updates (dependabot[bot])

## v1.40.4-pre.1 (prerelease)

Changes since v1.40.3:

- Bump the ktsu group with 30 updates (dependabot[bot])

## v1.40.3 (patch)

Changes since v1.40.2:

- Refuse NaN and infinite defaults, bounds and steps [patch] (Claude)
- Refuse code generators that would share a manifest file [patch] (Claude)

## v1.40.3-pre.1 (prerelease)

Changes since v1.40.2:

- Bump the ktsu group with 14 updates (dependabot[bot])

## v1.40.2 (patch)

Changes since v1.40.1:

- Merge main into dependabot/nuget/microsoft-053dada6ab (matt-edmondson)

## v1.40.1 (patch)

Changes since v1.40.0:

- Pin System.Text.Json to 10.0.16 and enable transitive pinning (#402) (matt-edmondson)

## v1.40.1-pre.4 (prerelease)

Changes since v1.40.1-pre.3:

- Bump TestableIO.System.IO.Abstractions.TestingHelpers from 23.1.0 to 23.1.1 (dependabot[bot])
- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.40.1-pre.3 (prerelease)

Changes since v1.40.1-pre.2:

- Bump TestableIO.System.IO.Abstractions.TestingHelpers from 23.0.1 to 23.1.0 (dependabot[bot])
- Bump Polyfill from 11.4.5 to 12.0.0 (dependabot[bot])

## v1.40.1-pre.2 (prerelease)

Changes since v1.40.1-pre.1:

- Bump TestableIO.System.IO.Abstractions.TestingHelpers from 23.0.0 to 23.0.1 (dependabot[bot])

## v1.40.1-pre.1 (prerelease)

Changes since v1.40.0:

- Bump Microsoft.CodeAnalysis.CSharp from 5.9.0 to 5.12.0 (dependabot[bot])
- Bump the ktsu group with 20 updates (dependabot[bot])

## v1.40.0 (minor)

Changes since v1.39.0:

- Match a migrated property to its member's exact name before ignoring case [patch] (#385) (matt-edmondson)
- Keep a format 0 member description whatever order the file writes it in [patch] (#386) (matt-edmondson)
- Test that a description ending in a backslash keeps the declaration after it (#390) (matt-edmondson)
- Report an enum value named value__ as reserved [patch] (#391) (matt-edmondson)
- Report a code generator namespace its language cannot write [minor] (#392) (matt-edmondson)

## v1.39.1-pre.2 (prerelease)

Changes since v1.39.1-pre.1:

- Bump MSTest.Sdk from 4.5.2 to 4.5.3 (dependabot[bot])
- Bump the ktsu group with 5 updates (dependabot[bot])

## v1.39.1-pre.1 (prerelease)

Changes since v1.39.0:

- Bump TestableIO.System.IO.Abstractions.TestingHelpers from 22.3.0 to 23.0.0 (dependabot[bot])
- Bump MSTest.Sdk from 4.5.1 to 4.5.2 (dependabot[bot])
- Bump the microsoft group with 2 updates (dependabot[bot])
- Bump the ktsu group with 26 updates (dependabot[bot])

## v1.39.0 (minor)

Changes since v1.38.0:

- Give up a string that parses to a non-finite number when migrating it to a number [patch] (#367) (matt-edmondson)
- Bound a value migrated into a semantic type by that type's ranges [patch] (#368) (matt-edmondson)
- Write a map as std::map in C++, keyed as the C# Dictionary is (#369) (matt-edmondson)
- Accept float.MaxValue as SetFloat writes it, 3.4028235E+38 [patch] (#372) (matt-edmondson)
- Bound a vector component of a semantic type by that type's ranges [patch] (#373) (matt-edmondson)
- Hold data to member and semantic-type ranges (#359) (matt-edmondson)
- Refuse Float and Double data values that overflow to infinity (#360) (matt-edmondson)
- Add a SessionStart hook for Claude Code cloud sessions (#325) (matt-edmondson)
- Refuse a second schema file and a value on --no-data (#358) (matt-edmondson)
- Move the file-system and generator-registry checks out of Schema to fix CA1506 [patch] (#353) (matt-edmondson)
- Refuse NaN and infinities in the data-record number setters [patch] (#352) (matt-edmondson)
- Give each escape test row its own generator language (Claude)
- Make generator registration safe to call from several threads (Claude)
- Move the semantic type panel into its own class (Claude)
- Run the generator registry tests one at a time (Claude)
- Test integrality with double.IsInteger (Claude)
- Accept --no-data on validate again (Claude)
- Accept --no-data on validate again (Claude)
- Accept --no-data on validate again (Claude)
- Accept --no-data on validate again (Claude)
- Accept --no-data on validate again (Claude)
- Keep the whole-number conversion exact and in range (Claude)
- Accept --no-data on validate again (Claude)
- Merge the fix for main's failing data-file test (#330) (Claude)
- Merge the fix for main's failing data-file test (#330) (Claude)
- [minor] Record rename history, diff schema versions and migrate bound data (Claude)
- Let validate accept --no-data again (Claude)
- Merge the #222 branch, now up to date with main, into the #284 branch (Claude)
- Merge main into the #222 branch (Claude)
- Merge main into the #288 branch (Claude)
- Merge main into the #258 branch (Claude)
- Merge main into the #294 branch (Claude)
- Merge main into the #250 branch (Claude)
- Spell generated type references from global:: and refuse members named after their type (Claude)
- Let validate read its own --no-data option (Claude)
- Keep symbolic links and permissions when the editor saves [patch] (Claude)
- Emit a data file path with forward slashes on every host (Claude)
- Filter the record array explicitly in SchemaDataEditor.Records (Claude)
- Generate data editors for code generators bound to a data source (Claude)
- Cover the semantic type tree, the diagnostics jump and the rename guards (Claude)
- Fix grammar in the winget roadmap note (Claude)
- Use Path.Join when resolving manifest paths (Claude)
- Use Path.Join for test paths built from relative segments (Claude)
- Ask double.IsInteger rather than comparing a default to its floor (Claude)
- Compare rebased paths in the path type's own spelling (#283) (Claude)
- Propose a design for references between schema files (Claude)
- Say why the editor has no winget manifest yet (Claude)
- Refuse paths rooted on any system, not only the host's (#299) (Claude)
- Check semantic, quantity, optional and vector values in data sources (Claude)
- Offer C++ generation in the editor (Claude)
- Check numeric defaults against the type each component holds (Claude)
- Refuse schema names that collide once spelled in C++ (Claude)
- Refuse names that collide as generated file names (Claude)
- Check data source files in kschema validate (Claude)
- Refuse non-identifier names and generated paths outside the output directory (Claude)
- Generate from a schema whose only errors are about its data sources (Claude)
- Report a failed write from GenerateToDisk instead of throwing (Claude)
- Edit semantic types in the editor, and rename them and interfaces with their references (Claude)
- Account for the property a member matched, not the member's name (Claude)
- Refuse a name shared by a class, enum, interface or semantic type (Claude)
- Cascade class and enum renames through wrappers and function signatures (Claude)
- Repoint the error type and enum-value defaults on rename (Claude)
- Remove stale generated files when an element is renamed or deleted (Claude)
- Report a save the user may not write instead of crashing (Claude)
- Release the close latch when a save from the guard is abandoned (Claude)
- Restore a deleted enum value at its old position on undo (Claude)
- Make chosen and pasted paths relative to the schema instead of throwing (Claude)
- Rewrite relative paths when Save As moves the schema (Claude)
- Give a map its own key type (Claude)
- Refuse CLR types that would share a schema name (Claude)
- Refuse enums with more than 256 values (Claude)
- Refuse Long defaults a double cannot hold exactly (Claude)
- Report an absolute path in a schema as an invalid file instead of crashing (Claude)
- Merge remote-tracking branch 'origin/main' into claude/project-thread-80kn55 (Claude)
- Write integer defaults as integers in generated C++ (Claude)
- Import only real members and every inherited function from CLR types (Claude)
- Refuse unknown command line options and take --cpp-options=\<file\> (Claude)
- Write each line of a description as its own comment line (Claude)
- Start a generated C# quantity member at its declared default (Claude)
- Accept comments and trailing commas in schema files (Claude)
- Show user text in tooltips without printf formatting (Claude)
- Write negative Int and Long defaults with the invariant minus sign (Claude)
- Refuse a class that holds itself by value (Claude)
- Read a null property as omitted, and refuse a null list element by its path (Claude)
- Read a type whose discriminator is not first, and refuse one with none (Claude)
- Refuse a null in the C++ options file instead of throwing (Claude)
- Refuse schema documents with root properties the model does not read (Claude)
- Save schemas through a temporary file so a failed write keeps the last save (Claude)
- Move the editor onto ktsu.UndoRedo 3 so the ImGui 3.75 packages build (Claude)
- Regenerate API compatibility suppressions so packing succeeds again (Claude)
- Merge remote-tracking branch 'origin/main' into dependabot/nuget/Polyfill-11.4.5 (matt-edmondson)

## v1.38.1 (patch)

Changes since v1.38.0:

- Regenerate API compatibility suppressions so packing succeeds again (Claude)
- Merge remote-tracking branch 'origin/main' into dependabot/nuget/Polyfill-11.4.5 (matt-edmondson)

## v1.38.1-pre.1 (prerelease)

Changes since v1.38.0:

- Bump Polyfill from 11.4.3 to 11.4.4 (dependabot[bot])
- Bump the ktsu group with 16 updates (dependabot[bot])

## v1.38.0 (minor)

Changes since v1.37.0:

- Fix the editor's unit minus and warning colour, and tighten the gallery (Claude)

## v1.37.0 (minor)

Changes since v1.36.0:

- Use Path.Join for the gallery's output paths (Claude)
- Add a headless gallery of the Schema editor (Claude)
- Stop pressing OK after picking a unit in the semantics tests (Claude)
- Stop pressing OK after picking a unit in the semantics tests (Claude)
- Fail generate when --generator has no name, and accept --generator=Name [patch] (Claude)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (Claude)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (Claude)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Merge main into dependabot/nuget/ktsu-d4dd856f99 (Claude)
- Merge main into dependabot/nuget/ktsu-cc4bb25e5b (Claude)
- Use collection expressions where IDE0305 asks for them (Claude)
- Merge remote-tracking branch 'origin/main' into dependabot/nuget/MSTest.Sdk-4.4.1 (Claude)
- Replace ktsu.Keybinding.Core with its successor ktsu.Keybinding (Claude)
- Replace ktsu.Keybinding.Core with its successor ktsu.Keybinding (Claude)
- Move CI onto the shared ci-shared.yml pipeline (Claude)
- Merge remote-tracking branch 'origin/main' into fix/217-quote-control-characters (Claude)
- Give semantic, vector and colour members their default in generated C# [patch] (Claude)
- Escape control characters in generated C# string literals [patch] (Claude)
- Reject Long defaults outside the 64-bit range [patch] (Claude)
- Dispatch editor shortcuts through ktsu.Keybinding.Core [patch] (Claude)
- Keep taking the anchor from the string, not AbsoluteDirectoryPath [patch] (Claude)
- Resolve a schema's relative paths through Semantics.Paths [patch] (Claude)
- Gate Dependabot auto-merge on CI actually being green (Claude)
- Include the error enum in a header that names it [patch] (Claude)

## v1.36.12 (patch)

Changes since v1.36.11:

- Fail generate when --generator has no name, and accept --generator=Name [patch] (Claude)

## v1.36.12-pre.1 (prerelease)

Changes since v1.36.11:

- Bump MSTest.Sdk from 4.4.1 to 4.5.1 (dependabot[bot])

## v1.36.11 (patch)

Changes since v1.36.10:

- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (Claude)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (Claude)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Update the quantity vocabulary count to 220 for ktsu.Semantics.Quantities (matt-edmondson)
- Merge main into dependabot/nuget/ktsu-d4dd856f99 (Claude)
- Merge main into dependabot/nuget/ktsu-cc4bb25e5b (Claude)
- Use collection expressions where IDE0305 asks for them (Claude)
- Merge remote-tracking branch 'origin/main' into dependabot/nuget/MSTest.Sdk-4.4.1 (Claude)
- Replace ktsu.Keybinding.Core with its successor ktsu.Keybinding (Claude)
- Replace ktsu.Keybinding.Core with its successor ktsu.Keybinding (Claude)

## v1.36.11-pre.1 (prerelease)

Changes since v1.36.10:

- Bump TestableIO.System.IO.Abstractions.TestingHelpers from 22.2.0 to 22.3.0 (dependabot[bot])
- Bump Polyfill from 11.4.0 to 11.4.1 (dependabot[bot])

## v1.36.10 (patch)

Changes since v1.36.9:

- Move CI onto the shared ci-shared.yml pipeline (Claude)

## v1.36.9 (patch)

Changes since v1.36.8:

- Merge remote-tracking branch 'origin/main' into fix/217-quote-control-characters (Claude)
- Escape control characters in generated C# string literals [patch] (Claude)

## v1.36.8 (patch)

Changes since v1.36.7:

- Give semantic, vector and colour members their default in generated C# [patch] (Claude)
- Reject Long defaults outside the 64-bit range [patch] (Claude)

## v1.36.7 (patch)

Changes since v1.36.6:

- Dispatch editor shortcuts through ktsu.Keybinding.Core [patch] (Claude)

## v1.36.6 (patch)

Changes since v1.36.5:

- Keep taking the anchor from the string, not AbsoluteDirectoryPath [patch] (Claude)
- Resolve a schema's relative paths through Semantics.Paths [patch] (Claude)

## v1.36.5 (patch)

Changes since v1.36.4:

- Bump Polyfill from 11.3.0 to 11.4.0 (dependabot[bot])
- Bump the ktsu group with 28 updates (dependabot[bot])

## v1.36.4 (patch)

Changes since v1.36.3:

- Bump the ktsu group with 16 updates (dependabot[bot])

## v1.36.3 (patch)

Changes since v1.36.2:

- Bump the ktsu group with 31 updates (dependabot[bot])

## v1.36.2 (patch)

Changes since v1.36.1:

- Gate Dependabot auto-merge on CI actually being green (Claude)

## v1.36.1 (patch)

Changes since v1.36.0:

- Include the error enum in a header that names it [patch] (Claude)

## v1.36.0 (minor)

Changes since v1.35.0:

- test: split the vector case into a row per absent type (Claude)
- Refuse Void anywhere but a return type or a Result's value [minor] (Claude)
- Stop an unresolved refinement being reported as a cycle [minor] (Claude)

## v1.35.0 (minor)

Changes since v1.34.0:

- Bound the recent-files menu, and stop a test resolving a path two ways (Claude)
- Pin every arity a quantity's representation can have (Claude)
- Say what a vector quantity's bytes are [patch] (Claude)
- fix: port the \<compare\> generator fix from #191 (Claude)
- ci: move the UI suite under tests/ so the exclude actually matches it (Claude)
- test: keep the editor's frameless tests off the Linux-only rule (Claude)
- ci: name the editor UI suite Schema.Editor.UITests (Claude)
- Include \<compare\> in a generated semantic type [patch] (Claude)
- Construct a quantity default the way the vocabulary accepts it [patch] (Claude)
- Take the two SonarCloud findings (Claude)
- ci: adopt the consolidated .NET workflow [patch] (Claude)

## v1.34.2 (patch)

Changes since v1.34.1:

- Pin every arity a quantity's representation can have (Claude)
- Say what a vector quantity's bytes are [patch] (Claude)

## v1.34.1 (patch)

Changes since v1.34.0:

- fix: port the \<compare\> generator fix from #191 (Claude)
- ci: move the UI suite under tests/ so the exclude actually matches it (Claude)
- test: keep the editor's frameless tests off the Linux-only rule (Claude)
- ci: name the editor UI suite Schema.Editor.UITests (Claude)
- Include \<compare\> in a generated semantic type [patch] (Claude)
- Construct a quantity default the way the vocabulary accepts it [patch] (Claude)
- Take the two SonarCloud findings (Claude)
- ci: adopt the consolidated .NET workflow [patch] (Claude)

## v1.34.0 (minor)

Changes since v1.33.0:

- Guard the dimension property explicitly (Claude)
- Say the modernised sample's measurements as quantities (Claude)
- Name the quantity, not the unit [minor] (Claude)

## v1.33.0 (minor)

Changes since v1.32.0:

- Quote and escape C++ string defaults ([@Copilot](https://github.com/Copilot))
- Initial plan ([@Copilot](https://github.com/Copilot))

## v1.32.0 (minor)

Changes since v1.31.0:

- Say the same definitions in the vocabulary the schema has now [minor] (Claude)
- Migrate 26 schemas to the current format and keep them as a breadth suite [minor] (Claude)
- Make a promising class the same bytes in C# as in C++ [patch] (Claude)

## v1.31.1 (patch)

Changes since v1.31.0:

- Make a promising class the same bytes in C# as in C++ [patch] (Claude)

## v1.31.0 (minor)

Changes since v1.30.0:

- Ship the command line as a `dotnet tool`, and let a target configure it [minor] (Claude)
- Take ktsu.Semantics 5.0.1, and assert a radian is an angle [minor] (Claude)
- Move the ktsu.Semantics pins to 4.3.1 [patch] (Claude)

## v1.30.1 (patch)

Changes since v1.30.0:

- Move the ktsu.Semantics pins to 4.3.1 [patch] (Claude)

## v1.30.0 (minor)

Changes since v1.29.0:

- Keep each adder's two forms together (Claude)
- Clear the two findings the last push left (Claude)

## v1.29.1 (patch)

Changes since v1.29.0:

- Clear the two findings the last push left (Claude)

## v1.29.0 (minor)

Changes since v1.28.0:

- Clear the five SonarCloud findings from the last change (Claude)
- Emit interfaces, and spell the four types in a signature [minor] (Claude)

## v1.28.0 (minor)

Changes since v1.27.0:

- Spell the three types the C# generator could not [minor] (Claude)

## v1.27.0 (minor)

Changes since v1.26.0:

- Keep the travels-as-bytes promise in C# rather than recording it [minor] (Claude)

## v1.26.0 (minor)

Changes since v1.25.0:

- Reference System.Text.Json where the reflection vocabulary reads it (matt-edmondson)
- Project the enum-typed members rather than testing each one (matt-edmondson)
- Generate the reflection table beside the C++ headers [minor] (matt-edmondson)

## v1.25.0 (minor)

Changes since v1.24.0:

- Judge a member's metadata by what its type is represented as [minor] (Claude)
- Flag three recorded rationales that decisions have since overtaken [patch] (Claude)
- Rename SchemaTool to Schema.Tool and SchemaEditor to Schema.Editor [patch] (Claude)

## v1.24.1 (patch)

Changes since v1.24.0:

- Rename SchemaTool to Schema.Tool and SchemaEditor to Schema.Editor [patch] (Claude)

## v1.24.0 (minor)

Changes since v1.23.0:

- Say which non-finite value this is with a switch rather than a nest (Claude)
- Stop a schema naming something the target language already has (Claude)
- Write a default so that reading it back gives what was written (Claude)
- Give the C++ generator its own listing on NuGet (matt-edmondson)

## v1.23.0 (minor)

Changes since v1.22.0:

- [minor] The fifth convention: whether a call changes what it is called on (Claude)

## v1.22.0 (minor)

Changes since v1.21.0:

- Name the three words the shim is built from (Claude)
- The bridge: a schema becomes C++ (Claude)

## v1.21.0 (minor)

Changes since v1.20.0:

- [minor] Two things a schema could not say about the code it describes (Claude)
- Assert there is exactly one, rather than counting to one (Claude)

## v1.20.1 (patch)

Changes since v1.20.0:

- Assert there is exactly one, rather than counting to one (Claude)

## v1.20.0 (minor)

Changes since v1.19.0:

- Assert the issue list is empty, and say what is in it when it is not (Claude)
- Let a generator that cannot ship here register itself (Claude)

## v1.19.0 (minor)

Changes since v1.18.0:

- Filter the property list rather than the loop body (Claude)
- [minor] Say what a vector is a vector of (Claude)

## v1.18.0 (minor)

Changes since v1.17.0:

- Say what the assertions are actually asserting (Claude)
- A type can be a distinct name for something already representable (Claude)
- [minor] A schema can declare behaviour, not just data (Claude)

## v1.17.0 (minor)

Changes since v1.16.0:

- Compare the number field as the text it is bound to (Claude)
- Ask whether a number is whole without comparing two doubles (Claude)
- Carry a member's metadata through generated C# and back (Claude)
- Let the editor set a member's unit, range, default and encoding (Claude)
- Give a member a unit, a range, a default, and how to send it (Claude)
- Take the assertions SonarCloud's analyzer asked for (Claude)

## v1.16.1 (patch)

Changes since v1.16.0:

- Take the assertions SonarCloud's analyzer asked for (Claude)

## v1.16.0 (minor)

Changes since v1.15.0:

- Compare the data source path as a path, not as a string (Claude)
- Cover the editor's menus, panels and diagnostics list (Claude)
- Move to the renamed ktsu.ImGui.NodeEditor package (Claude)

## v1.15.2 (patch)

Changes since v1.15.1:

- Move to the renamed ktsu.ImGui.NodeEditor package (Claude)

## v1.15.1 (patch)

Changes since v1.15.0:

- Bump the ktsu group with 15 updates (dependabot[bot])

## v1.15.0 (minor)

Changes since v1.14.0:

- [patch] Take ImGuiApp 3.16.8 (matt-edmondson)
- [minor] Rework the editor's menu bar, tree panel and class graph (matt-edmondson)

## v1.14.0 (minor)

Changes since v1.13.0:

- Restore a data source or code generator where it was (#141) (Claude)

## v1.13.0 (minor)

Changes since v1.12.0:

- Cover the theme choice and the error colour, and drop an untestable fallback (Claude)
- Theme the editor with ktsu.ThemeProvider, and stop clipping tree labels (Claude)

## v1.12.0 (minor)

Changes since v1.11.0:

- Drive the editor's trees, panels and graph from tests (#128) (Claude)

## v1.11.0 (minor)

Changes since v1.10.0:

- Split the entry point from the host configuration it builds (Claude)
- Compose the test scratch paths with the typed path API (Claude)
- Make the test scratch paths provably leaf-relative (Claude)
- Add a headless test harness for SchemaEditor, and cover its logic (#128) (Claude)
- Fix the build: drop SchemaEditor's unused Microsoft.CodeAnalysis.CSharp reference (Claude)
- Flatten the nested ternary SonarCloud flagged in UpdateWindowTitle (Claude)
- Keep the window title current, and ask before the window closes (#116) (Claude)

## v1.10.0 (minor)

Changes since v1.9.0:

- Make the models implement the Schema.Contracts abstraction (Claude)

## v1.9.0 (minor)

Changes since v1.8.0:

- Clear the two analyzer findings the CLI move introduced (Claude)
- Move the CLI's commands into the library and test them (Claude)
- Filter explicitly in SchemaDataValidator's property loops (Claude)
- Rewrite the roadmap against what is actually true (Claude)
- Code generation: a generator architecture and a C# generator (Claude)
- Data sources: resolve their paths, and validate the data they bind (Claude)
- Add a .schema.json format version and document the format (Claude)
- Scope Sonar coverage measurement to the library (Claude)
- Make the editor able to edit: rename, reorder, describe, diagnose (Claude)
- Add model operations for rename, reorder and descriptions (Claude)

## v1.8.0 (minor)

Changes since v1.7.0:

- Mirror equality's hook shape in GetHashCode (Claude)
- Make Open Externally cross-platform and extend validation coverage (Claude)
- Fix build blocker, type equality, and vector/color modelling (Claude)
- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)
- chore: store icon.png in LFS as .gitattributes declares (matt-edmondson)
- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)
- Fix build errors from ktsu.Sdk 2.26/2.27 analyzers (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .runsettings (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync .gitattributes (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .github\workflows\dependabot-merge.yml (KtsuTools)
- Remove stale files (matt-edmondson)

## v1.7.10 (patch)

Changes since v1.7.9:

- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)

## v1.7.9 (patch)

Changes since v1.7.8:

- Bump the ktsu group with 5 updates (dependabot[bot])

## v1.7.8 (patch)

No significant changes detected since v1.7.7.

## v1.7.7 (patch)

Changes since v1.7.6:

- Bump the ktsu group with 23 updates (dependabot[bot])

## v1.7.6 (patch)

Changes since v1.7.5:

- Bump the ktsu group with 25 updates (dependabot[bot])

## v1.7.5 (patch)

Changes since v1.7.4:

- chore: store icon.png in LFS as .gitattributes declares (matt-edmondson)
- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)

## v1.7.4 (patch)

Changes since v1.7.3:

- Bump the ktsu group with 13 updates (dependabot[bot])

## v1.7.3 (patch)

Changes since v1.7.2:

- Fix build errors from ktsu.Sdk 2.26/2.27 analyzers (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .runsettings (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync .gitattributes (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .github\workflows\dependabot-merge.yml (KtsuTools)

## v1.7.2 (patch)

Changes since v1.7.1:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.7.1 (patch)

Changes since v1.7.0:

- Remove stale files (matt-edmondson)

## v1.7.0 (minor)

Changes since v1.6.0:

- Fix empty member type picker by offering all available types (Claude)
- Update package refs: remove dev deps, add Hexa.NET.ImGui (matt-edmondson)
- Move the views tab bar into the right divider zone (Claude)
- Fix editor content rendering over the tab bar (Claude)

## v1.6.2 (patch)

Changes since v1.6.1:

- Update package refs: remove dev deps, add Hexa.NET.ImGui (matt-edmondson)

## v1.6.1 (patch)

Changes since v1.6.0:

- Move the views tab bar into the right divider zone (Claude)
- Fix editor content rendering over the tab bar (Claude)

## v1.6.0 (minor)

Changes since v1.5.0:

- Update package versions and refactor type references in schema models (matt-edmondson)
- Add class graph view to SchemaEditor using NodeGraph and ImGuiNodeEditor (Claude)

## v1.5.0 (minor)

Changes since v1.4.0:

- Merge remote-tracking branch 'origin/main' into feature/ktsu-ecosystem-integration (Claude)
- Fix analyzer errors in collection test data classes (Claude)
- Refresh documentation to match the current v1.4 API (Claude)
- Add schema validation API and fix lossy reflection type mappings (Claude)
- Fold owner decisions into roadmap (Claude)
- Add project roadmap based on codebase analysis (Claude)
- Add TAGS.md with NuGet package tags (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Remove legacy build scripts (matt-edmondson)
- [minor] Add keyboard shortcuts for common editor operations (matt-edmondson)
- [minor] Integrate ktsu.UndoRedo for undoable schema mutations (matt-edmondson)
- [minor] Replace manual debounce with ktsu.IntervalAction (matt-edmondson)
- [minor] Add ktsu ecosystem package references (matt-edmondson)

## v1.4.1 (patch)

Changes since v1.4.0:

- Fix analyzer errors in collection test data classes (Claude)
- Refresh documentation to match the current v1.4 API (Claude)
- Add schema validation API and fix lossy reflection type mappings (Claude)
- Fold owner decisions into roadmap (Claude)
- Add project roadmap based on codebase analysis (Claude)
- Add TAGS.md with NuGet package tags (matt-edmondson)

## v1.4.0 (minor)

Changes since v1.3.0:

- Refactor Schema Library Documentation and Examples (matt-edmondson)
- [minor] Add CodeGenerator tree, DataSource property panel, and use SchemaSerializer in editor (matt-edmondson)
- [minor] Add SchemaSerializer, JSON serialization support, and comprehensive test suite (matt-edmondson)
- [minor] Complete DataSource and CodeGenerator models, fix Reassociate (matt-edmondson)
- Update README.md with comprehensive project details and usage examples (matt-edmondson)
- compatibility suppressions (matt-edmondson)
- Remove .github\workflows\project.yml (matt-edmondson)
- Update package versions, refactor classes, and add file persistence functionality (matt-edmondson)
- migrate to dotnet 10 (matt-edmondson)
- Add CLAUDE.md for project guidance and documentation (matt-edmondson)
- Update package references and restructure project files for improved organization and clarity (matt-edmondson)
- Update package versions in Directory.Packages.props, including ktsu.StrongPaths to 1.3.2 and MSTest packages to 3.9.3, while adding XML declaration for improved compatibility. (matt-edmondson)
- Refactor schema management by introducing a new Schema class and related models, replacing the previous SchemaProvider and related interfaces. This update enhances type safety and aligns with the latest design principles, removing obsolete classes and improving the overall structure of the schema definitions. (matt-edmondson)
- Add schema contract interfaces for schema definitions, including ISchema, ISchemaChild, ISchemaClass, ISchemaEnum, and related name interfaces. This introduces a structured approach to schema management without serialization concerns. (matt-edmondson)
- Update tests to use new SchemaProvider API - remove dependency on obsolete Schema class (matt-edmondson)
- Complete Schema refactoring to DI SchemaProvider - remove serialization and filesystem concerns (matt-edmondson)
- Replace StrongStrings and StrongPaths with ktsu.Semantics across the codebase, updating relevant class constraints and references to use ISemanticString. This change enhances type safety and aligns with the latest library standards. (matt-edmondson)
- Add .cursorignore for SpecStory backup files, update Directory.Packages.props with new package versions, enhance derived-cursor-rules.mdc with project documentation and debugging guidelines, and refactor SchemaEditor for updated ImGuiApp API usage. (matt-edmondson)
- Update project SDK from ktsu.Sdk.App to ktsu.Sdk.ImGuiApp in SchemaEditor.csproj (matt-edmondson)
- Add .cursorindexingignore to exclude SpecStory auto-save files, update .editorconfig for conditional expression preferences, and modify .gitignore for SpecStory project files. Introduce Directory.Packages.props for centralized package version management and global.json for SDK versioning. Update .runsettings for coverage configuration and enhance documentation structure with new markdown files. (matt-edmondson)
- Update package references and add XML declaration in project files (matt-edmondson)
- Remove Directory.Build.props and Directory.Build.targets files; add copyright notices to schema files; refactor variable declarations for consistency. (matt-edmondson)
- Update project SDK references and README formatting (matt-edmondson)
- Update packages (matt-edmondson)

## v1.3.4 (patch)

Changes since v1.3.3:

- compatibility suppressions (matt-edmondson)

## v1.3.4-pre.7 (prerelease)

Changes since v1.3.4-pre.6:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])

## v1.3.4-pre.6 (prerelease)

Changes since v1.3.4-pre.5:

- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.3.4-pre.5 (prerelease)

Changes since v1.3.4-pre.4:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.3.4-pre.4 (prerelease)

Changes since v1.3.4-pre.3:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.3.4-pre.3 (prerelease)

Changes since v1.3.4-pre.2:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])
- Sync COPYRIGHT.md (ktsu[bot])

## v1.3.4-pre.2 (prerelease)

Changes since v1.3.4-pre.1:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])

## v1.3.4-pre.1 (prerelease)

Changes since v1.3.3:

- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync global.json (ktsu[bot])
- Sync COPYRIGHT.md (ktsu[bot])

## v1.3.3 (patch)

Changes since v1.3.2:

- Remove .github\workflows\project.yml (matt-edmondson)

## v1.3.2 (patch)

Changes since v1.3.1:

- Update package versions, refactor classes, and add file persistence functionality (matt-edmondson)
- migrate to dotnet 10 (matt-edmondson)
- Add CLAUDE.md for project guidance and documentation (matt-edmondson)
- Update package references and restructure project files for improved organization and clarity (matt-edmondson)
- Update package versions in Directory.Packages.props, including ktsu.StrongPaths to 1.3.2 and MSTest packages to 3.9.3, while adding XML declaration for improved compatibility. (matt-edmondson)
- Refactor schema management by introducing a new Schema class and related models, replacing the previous SchemaProvider and related interfaces. This update enhances type safety and aligns with the latest design principles, removing obsolete classes and improving the overall structure of the schema definitions. (matt-edmondson)
- Add schema contract interfaces for schema definitions, including ISchema, ISchemaChild, ISchemaClass, ISchemaEnum, and related name interfaces. This introduces a structured approach to schema management without serialization concerns. (matt-edmondson)
- Update tests to use new SchemaProvider API - remove dependency on obsolete Schema class (matt-edmondson)
- Complete Schema refactoring to DI SchemaProvider - remove serialization and filesystem concerns (matt-edmondson)
- Replace StrongStrings and StrongPaths with ktsu.Semantics across the codebase, updating relevant class constraints and references to use ISemanticString. This change enhances type safety and aligns with the latest library standards. (matt-edmondson)
- Add .cursorignore for SpecStory backup files, update Directory.Packages.props with new package versions, enhance derived-cursor-rules.mdc with project documentation and debugging guidelines, and refactor SchemaEditor for updated ImGuiApp API usage. (matt-edmondson)
- Update project SDK from ktsu.Sdk.App to ktsu.Sdk.ImGuiApp in SchemaEditor.csproj (matt-edmondson)
- Add .cursorindexingignore to exclude SpecStory auto-save files, update .editorconfig for conditional expression preferences, and modify .gitignore for SpecStory project files. Introduce Directory.Packages.props for centralized package version management and global.json for SDK versioning. Update .runsettings for coverage configuration and enhance documentation structure with new markdown files. (matt-edmondson)
- Update package references and add XML declaration in project files (matt-edmondson)
- Remove Directory.Build.props and Directory.Build.targets files; add copyright notices to schema files; refactor variable declarations for consistency. (matt-edmondson)
- Update project SDK references and README formatting (matt-edmondson)

## v1.3.2-pre.2 (prerelease)

Changes since v1.3.2-pre.1:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .editorconfig (ktsu[bot])
- Sync .runsettings (ktsu[bot])

## v1.3.2-pre.1 (prerelease)

Changes since v1.3.1:

- Sync .editorconfig (ktsu[bot])

## v1.3.1 (patch)

Changes since v1.3.0:

- Update packages (matt-edmondson)

## v1.3.0 (minor)

Changes since v1.2.0:

- Add LICENSE template (matt-edmondson)
- Update packages (matt-edmondson)

## v1.2.1 (patch)

Changes since v1.2.0:

- Update packages (matt-edmondson)

## v1.2.1-pre.2 (prerelease)

Changes since v1.2.1-pre.1:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.2.1-pre.1 (prerelease)

Changes since v1.2.0:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])
- Sync .editorconfig (ktsu[bot])
- Sync .gitignore (ktsu[bot])
- Sync Directory.Build.targets (ktsu[bot])

## v1.2.0 (minor)

Changes since v1.1.0:

- Use the .As() extension method on strong strings instead of casting (matt-edmondson)

## v1.1.0 (minor)

Changes since v1.0.0:

- Add schema editor prototype (matt-edmondson)
- Dont serialize the readonly collection wrappers (matt-edmondson)

## v1.0.0 (major)

- csharp_style_var_when_type_is_apparent = true:error (matt-edmondson)
- Change .editorconfig end_of_line from lf to crlf (matt-edmondson)
- Delete Schema/SchemaLib.csproj (matt-edmondson)
- epic strict editorconfig (matt-edmondson)
- Code style (matt-edmondson)
- Whitespace (matt-edmondson)
- Whitespace (matt-edmondson)
- Refactor Schema class access modifiers and add extensions (matt-edmondson)
- Whitespace (matt-edmondson)
- Initial commit (matt-edmondson)

## v1.0.0-pre.15 (prerelease)

Changes since v1.0.0-pre.14:

- Bump the ktsu group with 2 updates (dependabot[bot])

## v1.0.0-pre.14 (prerelease)

Changes since v1.0.0-pre.13:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.0.0-pre.13 (prerelease)

Changes since v1.0.0-pre.12:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.0-pre.12 (prerelease)

Changes since v1.0.0-pre.11:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.0.0-pre.11 (prerelease)

Changes since v1.0.0-pre.10:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.0-pre.10 (prerelease)

Changes since v1.0.0-pre.9:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.0-pre.9 (prerelease)

No significant changes detected since v1.0.0-pre.8.

## v1.0.0-pre.8 (prerelease)

No significant changes detected since v1.0.0-pre.7.

## v1.0.0-pre.7 (prerelease)

Changes since v1.0.0-pre.6:

- Bump MSTest from 3.7.2 to 3.7.3 (dependabot[bot])

## v1.0.0-pre.6 (prerelease)

No significant changes detected since v1.0.0-pre.5.

## v1.0.0-pre.5 (prerelease)

No significant changes detected since v1.0.0-pre.4.

## v1.0.0-pre.4 (prerelease)

Changes since v1.0.0-pre.3:

- Bump MSTest from 3.7.1 to 3.7.2 (dependabot[bot])

## v1.0.0-pre.3 (prerelease)

Changes since v1.0.0-pre.2:

- Bump coverlet.collector from 6.0.3 to 6.0.4 (dependabot[bot])

## v1.0.0-pre.2 (prerelease)

No significant changes detected since v1.0.0-pre.1.

## v1.0.0-pre.1 (prerelease)

No significant changes detected since v0.0.1-pre.1.

## v0.0.1-pre.1 (prerelease)

- Change .editorconfig end_of_line from lf to crlf (matt-edmondson)
- Delete Schema/SchemaLib.csproj (matt-edmondson)
- epic strict editorconfig (matt-edmondson)
- Code style (matt-edmondson)
- Whitespace (matt-edmondson)
- Whitespace (matt-edmondson)
- Refactor Schema class access modifiers and add extensions (matt-edmondson)
- Whitespace (matt-edmondson)
- Initial commit (matt-edmondson)

