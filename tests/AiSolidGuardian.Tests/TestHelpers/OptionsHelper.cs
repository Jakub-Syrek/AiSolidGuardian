using AiSolidGuardian.Models;
using Microsoft.Extensions.Options;

namespace AiSolidGuardian.Tests.TestHelpers;

/// <summary>Wraps <see cref="GuardianOptions"/> in <see cref="IOptions{T}"/> for tests.</summary>
internal static class OptionsHelper
{
    /// <summary>Wraps the supplied options.</summary>
    public static IOptions<GuardianOptions> Wrap(GuardianOptions options) =>
        Options.Create(options);
}
