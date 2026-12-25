// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Style", "IDE0028:Simplify collection initialization", Justification = "By the same premise of not using var when the type cannot be infered in this case this warning is disabled", Scope = "member", Target = "~M:AmbientZero.Tests.Unit.Services.VersioningServiceTests.GetVersions_ShouldReturnNull_WhenNoVersionsExist")]
[assembly: SuppressMessage("Style", "IDE0028:Simplify collection initialization", Justification = "By the same premise of not using var when the type cannot be infered in this case this warning is disabled", Scope = "member", Target = "~M:AmbientZero.Tests.Unit.Services.VersioningServiceTests.GetVersions_ShouldMapVersions")]
